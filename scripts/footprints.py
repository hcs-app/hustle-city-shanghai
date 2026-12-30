"""不装任何包读 3D-GloBFP 的楼（.shp + .dbf）：轮廓和估算高度。
数据：Che 等 2024，3D-GloBFP，https://doi.org/10.5194/essd-16-5357-2024，https://zenodo.org/records/15487006（CC BY 4.0）"""
import glob, os, struct
def read(folder, x0, y0, x1, y1):
    """逐个给出 (外圈经纬度, 高度米)；只要和经纬度范围相交的"""
    for p in sorted(glob.glob(os.path.join(folder, '*', '*.shp'))):
        d = open(p[:-3] + 'dbf', 'rb').read(); s = open(p, 'rb').read(); head, size = struct.unpack('<HH', d[8:12]); at = 1; col = None
        for i in range(32, head - 1, 32):
            if d[i:i+11].split(b'\0')[0] == b'Height': col = (at, d[i+16])
            at += d[i+16]
        o, i = 100, 0
        while o < len(s):
            L = struct.unpack('>i', s[o+4:o+8])[0] * 2
            if struct.unpack('<i', s[o+8:o+12])[0] == 5:
                b = struct.unpack('<4d', s[o+12:o+44])
                if b[0] < x1 and b[2] > x0 and b[1] < y1 and b[3] > y0:
                    parts, n = struct.unpack('<2i', s[o+44:o+52]); q = o + 52; e = struct.unpack('<i', s[q+4:q+8])[0] if parts > 1 else n
                    v = struct.unpack(f'<{2*e}d', s[q+4*parts:q+4*parts+16*e]); k = head + i * size + col[0]
                    try: h = float(d[k:k+col[1]])
                    except ValueError: h = 0
                    yield list(zip(v[::2], v[1::2])), h
            o += 8 + L; i += 1
