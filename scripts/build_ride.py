"""公交和电瓶车的模型 → real_bus / real_bike（近处精细、远处粗略各一份）。需要 numpy、pillow，先跑 real_tex.py。用法 build_ride.py 临时目录 输出目录"""
import json, os, re, struct, sys, numpy as np
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__)); R = H + '/../data/Real/'; T, O = sys.argv[1], sys.argv[2]
def lin(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def pieces(v, I):
    _, inv = np.unique(np.round(v, 4), axis=0, return_inverse=True); T = inv.reshape(-1)[I]; p = np.arange(T.max() + 1)
    while True:
        q = p.copy(); lo = q[T].min(1)
        for k in range(3): np.minimum.at(q, T[:, k], lo)
        q = q[q]
        if (q == p).all(): return p[T[:, 0]]
        p = q
def load(d):
    g = json.load(open(R + d + '/scene.gltf')); buf = open(R + d + '/scene.bin', 'rb').read(); A, N = g['accessors'], g['nodes']; out = []; B = np.diag([-1., 1, 1])
    def rd(i): a = A[i]; v = g['bufferViews'][a['bufferView']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]; z = np.dtype(t).itemsize; return np.ndarray((a['count'], k), t, buf, v.get('byteOffset', 0) + a.get('byteOffset', 0), (v.get('byteStride') or k * z, z)).copy()
    def loc(n):
        if 'matrix' in n: return np.array(n['matrix'], float).reshape(4, 4).T
        M = np.eye(4); x, y, z, w = n.get('rotation', [0, 0, 0, 1]); M[:3, :3] = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]; M[:3, :3] = M[:3, :3] * np.array(n.get('scale', [1, 1, 1])); M[:3, 3] = n.get('translation', [0, 0, 0]); return M
    def go(i, P):
        W = P @ loc(N[i])
        if 'mesh' in N[i]:
            for p in g['meshes'][N[i]['mesh']]['primitives']:
                a = p['attributes']; v = (rd(a['POSITION']) @ W[:3, :3].T + W[:3, 3]) @ B; n = rd(a['NORMAL']) @ np.linalg.inv(W[:3, :3]) @ B; n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; u = rd(a['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in a else np.zeros((len(v), 2)); I = rd(p['indices']).reshape(-1, 3).astype(int)
                c = np.cross(v[I[:, 1]] - v[I[:, 0]], v[I[:, 2]] - v[I[:, 0]]); bad = (c * n[I].sum(1)).sum(1) < 0; I[bad] = I[bad][:, [0, 2, 1]]; out.append([p['material'], v, n, u, I])
        for c in N[i].get('children', []): go(c, W)
    for r in g['scenes'][0]['nodes']: go(r, np.eye(4))
    lo = np.min([p[1].min(0) for p in out], 0); return g, out, lo
def image(g, d, m):
    t = g['materials'][m].get('pbrMetallicRoughness', {}).get('baseColorTexture')
    if t is None: return None
    r = open(f"{T}/{d}/{os.path.basename(g['images'][g['textures'][t['index']]['source']]['uri'])}.raw", 'rb').read(); w, h = struct.unpack('<ii', r[:8]); return np.frombuffer(r, 'u1', offset=8).reshape(h, w, 4)
def pick(im, u): h, w = im.shape[:2]; return im[np.floor(u[:, 1] % 1 * h).astype(int) % h, np.floor(u[:, 0] % 1 * w).astype(int) % w] / 255.0
class Bin:
    def __init__(s): s.g = {}
    def add(s, k, key, v, n, u, I, col, gloss, metal, glow, z, at):
        """按 z 米一格合并顶点；at 是这一组的原点"""
        if not len(I): return
        q = np.unique(I); mp = np.zeros(len(v), int); mp[q] = np.arange(len(q)); J = mp[I]; V = v[q] - at; f = lambda a: np.full(len(q), a) if np.isscalar(a) else a[q]
        X = np.concatenate([V, n[q], col[q] if ':' not in key else np.ones((len(q), 3)), u[q][:, :1], 1 - u[q][:, 1:], f(gloss)[:, None], f(metal)[:, None], f(glow)[:, None], np.zeros((len(q), 1))], 1)
        ax = np.abs(X[:, 3:6]).argmax(1); sg = X[np.arange(len(X)), 3 + ax] > 0; K = np.concatenate([np.round(V / z), (ax * 2 + sg)[:, None], np.round(X[:, 9:11] * (24 if ':' in key else 0)), np.round(X[:, 6:9] * 6)], 1).astype(np.int64)
        _, first, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); J = inv.reshape(-1)[J]; J = J[(J[:, 0] != J[:, 1]) & (J[:, 1] != J[:, 2]) & (J[:, 0] != J[:, 2])]
        if not len(J): return
        J = J[np.unique(np.sort(J, 1), axis=0, return_index=True)[1]]; vs, ts = s.g.setdefault((k, key), ([], [])); b = sum(len(t) for t in vs); vs.append(X[first]); ts.append(J + b)
    def save(s, name, hub, rad, high):
        tot = 0
        with open(f'{O}/{name}.bytes', 'wb') as fo:
            fo.write(struct.pack('<14f', *np.asarray(hub).reshape(-1), rad, high)); fo.write(struct.pack('<i', len(s.g)))
            for (k, key), (vs, ts) in sorted(s.g.items()): X = np.concatenate(vs).astype('<f4'); J = np.concatenate(ts).astype('<i4'); tot += len(J); e = key.encode(); fo.write(struct.pack('<iB', k, len(e)) + e + struct.pack('<ii', len(X), len(J) * 3)); fo.write(X.tobytes()); fo.write(J.tobytes())
        print(name, '三角', tot, {f'{k}/{key}': sum(len(t) for t in ts) for (k, key), (vs, ts) in sorted(s.g.items())}, os.path.getsize(f'{O}/{name}.bytes') // 1000, 'KB')
def outward(v, n, I, axis):
    """薄板只有一面：把朝里的翻到朝外"""
    t = v[I]; c = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); m = t.mean(1); bad = (c * (m - axis(m))).sum(1) < 0; v = t.reshape(-1, 3); n = n[I].reshape(-1, 3).copy(); n[np.repeat(bad, 3)] *= -1; J = np.arange(len(v)).reshape(-1, 3); J[bad] = J[bad][:, [0, 2, 1]]; return v, n, J

def bus():
    d = 'solaris'; g, P, lo = load(d); MT = g['materials']; hi = np.max([p[1].max(0) for p in P], 0); mid = (lo + hi) / 2
    white = np.concatenate([p[1][np.unique(p[4])] for p in P if p[0] == 65]); mid[0] = (white[:, 0].min() + white[:, 0].max()) / 2; mid[1] = lo[1]; rad = 0.51
    hub = np.array([[-1.04, rad, 3.128], [1.04, rad, 3.128], [-0.968, rad, -2.813], [0.968, rad, -2.813]]); near, far = Bin(), Bin(); cells = {}; W = 8; S = 256; atlas = np.zeros((W * S, W * S, 4), 'u1')
    axis = lambda m: np.stack([m[:, 0] * 0, np.clip(m[:, 1], 1.0, 2.2), np.clip(m[:, 2], -5.4, 4.9)], 1)
    for m, v, n, u, I in P:
        if m in (58, 59, 70, 73): continue   # 模型自带的司机，换成游戏里的人
        v = v - mid; mt = MT[m]; pb = mt.get('pbrMetallicRoughness', {}); f = np.array(pb.get('baseColorFactor', [1, 1, 1, 1]), float); im = image(g, d, m); glass = mt.get('alphaMode') == 'BLEND' and im is None; q = np.unique(I); decal = False
        if im is not None:
            uq = u[q]; decal = not glass and im.shape[0] > 128 and uq.min() > -0.02 and uq.max() < 1.02
            if decal and m not in cells and len(cells) >= W * W: decal = False
            px = pick(im, u); col = lin(px[:, :3]) * f[:3]
            if decal:
                if m not in cells: c = cells[m] = len(cells); atlas[c // W * S:c // W * S + S, c % W * S:c % W * S + S] = np.array(Image.fromarray(im).resize((S, S), Image.LANCZOS))
                c = cells[m]; ua = (np.clip(u, 0.004, 0.996) + [c % W, c // W]) / W
        else: col = np.repeat(f[None, :3], len(v), 0)
        L = pieces(v, I); ids, inv = np.unique(L, return_inverse=True); t = v[I]; a = np.full((len(ids), 3), 9e9); b = -a
        np.minimum.at(a, inv, t.min(1)); np.maximum.at(b, inv, t.max(1)); at = np.zeros(len(ids), int)
        for k, h in enumerate(hub):
            r = np.maximum(np.abs(a[:, 1:] - h[1:]), np.abs(b[:, 1:] - h[1:])); at[(r.max(1) < rad + 0.03) & ((a[:, 0] + b[:, 0]) / 2 * np.sign(h[0]) > 0.62)] = k + 1
        at = at[inv]; c = t.mean(1); inn = (np.abs(c[:, 0]) < 1.17) & (c[:, 1] > 0.36) & (c[:, 1] < 2.78) & (c[:, 2] > -6.05) & (c[:, 2] < 5.45) & (at == 0)
        al = f[3]; al = {82: 0.5, 85: 0.22, 83: 0.6, 56: 0.3, 57: 0.2}.get(m, al); paint = m == 35; gl = 0.62 if m in (11, 12, 13, 14) else 0.3; me = 0.5 if re.match('Metal|Steel|Alum', mt['name']) else 0.0
        if im is None or not decal: ua = u
        glow = np.zeros(len(v)); red = (col[:, 0] > 0.35) & (col[:, 1] < 0.08); rear = (v[:, 2] < -6.05) & (np.abs(v[:, 0]) > 0.7); glow[red & rear] = 2.2; lamp = (v[:, 2] > 5.5) & (np.abs(v[:, 0]) > 0.75) & (v[:, 1] > 0.45) & (v[:, 1] < 0.95) & (col.min(1) > 0.5); glow[lamp] = 4
        for k in np.unique(at):
            o = hub[k - 1] if k else np.zeros(3); s = at == k; key = 'paint' if paint else 'glass%.2f' % al if glass else 'tex:real_bus_atlas' if decal else 'solid'
            for part in (0, 1):
                J = I[s & (inn == bool(part))]
                if not len(J): continue
                z = 0.03 if part and not glass else 0.012 if k else 0.008
                if paint: V, N, J2 = outward(v, n, J, axis); near.add(int(k), key, V, N, V[:, :2] * 0, J2, col[J].reshape(-1, 3), 0.8, 0.0, 0.0, z, o)
                else: near.add(int(k), key, v, n, ua, J, col, gl * (0.6 if part else 1), me, glow * (0 if part else 1), z, o)
            J = I[s & (~inn | glass)]
            if glass and al < 0.29 and m not in (56, 57, 85): continue
            if not len(J): continue
            V, N, J2 = outward(v, n, J, axis) if not k else (v[J].reshape(-1, 3), n[J].reshape(-1, 3), np.arange(len(J) * 3).reshape(-1, 3)); cc = col[J].reshape(-1, 3)
            far.add(int(k), 'paint' if paint else 'solid', V, N, V[:, :2] * 0, J2, cc * 0 + 0.004 if glass else cc, 0.95 if glass else gl, me, glow[J].reshape(-1), 0.085, o)
    print('贴纸', len(cells)); Image.fromarray(atlas).convert('RGB').save(f'{O}/real_bus_atlas.png'); high = max(p[1][:, 1].max() for p in P) - lo[1]; near.save('real_bus', hub, rad, high); far.save('real_bus_far', hub, rad, high)

def bike():
    """at：0 车身 1 车把和前叉（原点在转向轴上） 2 前轮 3 后轮"""
    d = 'ola'; g, P, lo = load(d); rad = 0.21; fw, bw, piv = np.array([0, .21, .74]), np.array([0, .21, -.66]), np.array([0, .69, .49]); near, far = Bin(), Bin(); name = {1: 'real_bike_second', 2: 'real_bike_base', 0: 'real_bike_wheel'}
    for m, v, n, u, I in P:
        im = image(g, d, m); Image.fromarray(im).convert('RGB').save(f'{O}/{name[m]}.png'); px = pick(im, u); col = lin(px[:, :3]); L = pieces(v, I); ids, inv = np.unique(L, return_inverse=True); t = v[I]; a = np.full((len(ids), 3), 9e9); b = -a; np.minimum.at(a, inv, t.min(1)); np.maximum.at(b, inv, t.max(1)); c = (a + b) / 2; e = b - a; at = np.zeros(len(ids), int)
        if m == 0: at[:] = np.where(c[:, 2] > 0, 2, 3)
        else: at[(c[:, 1] > 0.98) & (c[:, 2] > 0.2) | (c[:, 2] > 0.5) & (c[:, 1] < 0.45) & (np.abs(c[:, 0]) < 0.12) | (np.abs(c - piv).max(1) < 0.03)] = 1; at[(e[:, 1] < 0.18) & (np.abs(c - fw)[:, 1:].max(1) < 0.02)] = 2
        at = at[inv]; tc = pick(im, u[I].mean(1))[:, :3]; red = np.zeros(len(I), bool)
        if m == 2: vr = px[I][:, :, :3]; red = ((vr[:, :, 0] > 0.45) & (vr[:, :, 1] < 0.3)).any(1) | (tc[:, 0] > 0.45) & (tc[:, 1] < 0.3)
        big = (e.max(1) > 0.20)[inv]   # 粗略版给路边成排停着的用，小零件不要
        glow = np.zeros(len(v)); glow[(m == 2) & (v[:, 2] > 0.44) & (v[:, 1] > 1.0) & (np.abs(v[:, 0]) < 0.1) & (px[:, :3].min(1) > 0.4)] = 4; glow[(v[:, 2] < -0.7) & (px[:, 0] > 0.6) & (px[:, 1] < 0.25) & (m == 1)] = 2.4
        for k in range(4):
            o = [np.zeros(3), piv, fw, bw][k]
            for r in (0, 1):
                J = I[(at == k) & (red == bool(r))]
                if not len(J): continue
                lit = glow[J].max() > 0; key = 'paint' if r else 'solid' if lit and m == 2 else 'tex:' + name[m]; near.add(k, key, v, n, u, J, col, 0.8 if r else 0.35, 0.0, glow, 0.0015, o); far.add(k, 'paint' if r else 'solid', v, n, u, I[(at == k) & (red == bool(r)) & big], col, 0.8 if r else 0.3, 0.0, glow, 0.11 if k > 1 else 0.10, o)
        for k in range(4): print('  材', m, '组', k, int((at == k).sum()), end='')
    print(); hub = [piv, fw, bw, np.zeros(3)]; near.save('real_bike', hub, rad, 1.31); far.save('real_bike_far', hub, rad, 1.31)
bus(); bike()
