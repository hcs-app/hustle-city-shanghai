"""把《上海天际线》的全市地图数据打成一个二进制文件 Assets/Resources/shanghai.bytes，给 Atlas.cs 读。
坐标和 block.json 一样：原点 = 原数据 (930, -620)，X 向东、Z 向北，单位米。地图 © OpenStreetMap contributors (ODbL)"""
import array, json, os, struct
P = os.path.expanduser('~/wawa/mayor/public/'); O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'shanghai.bytes')
CX, CZ = 930, -620; out = bytearray()
def ints(a): out.extend(array.array('i', [int(round(v)) for v in a]).tobytes())
b = array.array('h'); b.frombytes(open(P + 'buildings.bin', 'rb').read()); out += struct.pack('<i', len(b) // 6) + b.tobytes()
R = json.load(open(P + 'roads.json')); N = R['nodes']; out += struct.pack('<i', len(N) // 2); ints(v - CX if i % 2 == 0 else CZ - v for i, v in enumerate(N))
out += struct.pack('<i', len(R['edges']))
for e in R['edges']:
    m = e[6:]; out += struct.pack('<iiBBBBi', e[0], e[1], e[2], e[3], 1 if e[4] else 0, e[5], len(m) // 2); ints(v - CX if i % 2 == 0 else CZ - v for i, v in enumerate(m))
C = json.load(open(P + 'city.json'))
for key in ('water', 'park'):
    out += struct.pack('<i', len(C[key]))
    for q in C[key]:
        # 有岛的水面：把内圈接到外圈上，来回两条重合的边会互相抵消
        rings = [[(r[i] * 5 - CX, CZ - r[i+1] * 5) for i in range(0, len(r) - 1, 2)] for r in q]; p = list(rings[0])
        for r in rings[1:]: p += [rings[0][0]] + r + [r[0]]
        out += struct.pack('<i', len(p)); ints(v for a in p for v in a)
open(O, 'wb').write(out); print('全市数据', round(len(out) / 1e6, 1), 'MB')
