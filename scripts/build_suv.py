"""MMC Generic Small SUV Car / MMC Works（CC BY 4.0，Sketchfab）→ suv5.bytes。只去掉看不见的引擎和悬挂，外形保持原样。"""
import json, os, re, struct
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); O = R + '/Assets/Resources/Car/'
def mul(a, b): return [sum(a[k * 4 + r] * b[c * 4 + k] for k in range(4)) for c in range(4) for r in range(4)]
I4 = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
class G:
    def __init__(s, d): s.d = d; s.g = json.load(open(d + 'scene.gltf')); s.buf = open(d + 'scene.bin', 'rb').read()
    def read(s, i):
        a = s.g['accessors'][i]; v = s.g['bufferViews'][a['bufferView']]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; f, z = {5126: ('f', 4), 5125: ('I', 4), 5123: ('H', 2)}[a['componentType']]
        st = v.get('byteStride') or n * z; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); q = struct.Struct('<%d%s' % (n, f)); return [q.unpack_from(s.buf, o + k * st) for k in range(a['count'])]
    def local(s, n):
        if 'matrix' in n: return n['matrix']
        t = n.get('translation', [0,0,0]); assert 'rotation' not in n and 'scale' not in n; return I4[:12] + t + [1]
    def prims(s, i, M):
        n = s.g['nodes'][i]; M = mul(M, s.local(n))
        for q in s.g['meshes'][n['mesh']]['primitives'] if 'mesh' in n else []: yield n.get('name', ''), M, q
        for c in n.get('children', []): yield from s.prims(c, M)
    def add(s, out, key, M, q, f, c=(0,0,0)):
        """f：把模型坐标换成游戏坐标（位置和方向都用它，镜像一次，所以三角反向）"""
        at = q['attributes']; P = s.read(at['POSITION']); N = s.read(at['NORMAL']); T = s.read(at['TEXCOORD_0']) if 'TEXCOORD_0' in at else [(0, 0)] * len(P); I = [k[0] for k in s.read(q['indices'])]; vs, tr = out.setdefault(key, ([], [])); b = len(vs)
        for p, m, t in zip(P, N, T):
            w = f([M[r] * p[0] + M[4+r] * p[1] + M[8+r] * p[2] + M[12+r] for r in range(3)], 1); d = f([M[r] * m[0] + M[4+r] * m[1] + M[8+r] * m[2] for r in range(3)], 0); L = sum(x * x for x in d) ** .5 or 1; vs.append((w[0]-c[0], w[1]-c[1], w[2]-c[2], d[0]/L, d[1]/L, d[2]/L, t[0], 1 - t[1]))
        for k in range(0, len(I), 3): tr += [b + I[k], b + I[k+2], b + I[k+1]]
def save(name, hub, out):
    with open(O + name + '.bytes', 'wb') as f:
        f.write(struct.pack('<12f', *[v for h in hub for v in h])); f.write(struct.pack('<i', len(out)))
        for (p, m), (vs, tr) in sorted(out.items()): s = m.encode(); f.write(struct.pack('<iB', p, len(s)) + s + struct.pack('<ii', len(vs), len(tr))); [f.write(struct.pack('<8f', *v)) for v in vs]; f.write(struct.pack('<%di' % len(tr), *tr))
    al = [v for vs, _ in out.values() for v in vs]; body = [v for (p, _), (vs, _) in out.items() if p == 0 for v in vs]; print(name, '三角', sum(len(t) for _, t in out.values()) // 3, '范围', [round(min(v[k] for v in body), 2) for k in range(3)], [round(max(v[k] for v in body), 2) for k in range(3)], '轮', [[round(x, 2) for x in h] for h in hub], sorted({m for _, m in out}))
def order(h): return sorted(h, key=lambda c: (-(c[2] > 0), c[0]))   # 左前 右前 左后 右后


g = G(R + '/data/Suv/'); mats = g.g['materials']; par = {c: i for i, n in enumerate(g.g['nodes']) for c in n.get('children', [])}; S = 1.06; f = lambda p, w: (-p[0] * S, (p[1] + 0.805) * S, p[2] * S) if w else (-p[0], p[1], p[2])
def owner(i):
    while g.g['nodes'][i].get('name', '').startswith('Object_'): i = par[i]
    return g.g['nodes'][i]['name']
own = {id(q): owner(i) for i, n in enumerate(g.g['nodes']) if 'mesh' in n for q in g.g['meshes'][n['mesh']]['primitives']}
items = [(own[id(q)], M, q) for _, M, q in g.prims(g.g['scenes'][0]['nodes'][0], I4)]
def box(M, q):
    P = [f([sum(M[c*4+r] * p[c] for c in range(3)) + M[12+r] for r in range(3)], 1) for p in g.read(q['attributes']['POSITION'])]; return [min(p[k] for p in P) for k in range(3)], [max(p[k] for p in P) for k in range(3)]
W = {'fl': None, 'fr': None, 'rl': None, 'rr': None}
for o, M, q in items:
    for k in W:
        if o.startswith('tire-low-' + k): a, b = box(M, q); W[k] = tuple((x + y) / 2 for x, y in zip(a, b))
hub = order(W.values()); out = {}
SKIP = ('engine', 'spring', 'suspension', 'exhaust', 'pedals')
for o, M, q in items:
    m = mats[q['material']]['name']
    if o.startswith(SKIP): print('去掉', o, box(M, q)); continue
    k = next((k for k in W if any(o.startswith(p + k) for p in ('tire-low-', 'wheel-', 'brake-disc-'))), None)
    if k: g.add(out, (hub.index(W[k]) + 1, m), M, q, f, W[k])
    else: g.add(out, (-1 if re.match(r'(door|door-panel|glass-door)-front-left|mirror-left', o) else 0, m), M, q, f)   # -1 是驾驶座的门
    if o.startswith(('seat-front', 'steering', 'headlight-frame', 'taillight-trunk-back', 'bumper-front_', 'bumper-rear', 'hood_', 'glass-wind')): print(o, [[round(x, 2) for x in e] for e in box(M, q)])
save('suv5', hub, out)
# 远处用的：只留外面看得见的，挤在一起的顶点并掉
far = {}; whole = {}
for (p, m), (vs, tr) in out.items(): a, b = whole.setdefault((max(p, 0), m), ([], [])); n0 = len(a); a += vs; b += [n0 + x for x in tr]
for (p, m), (vs, tr) in whole.items():
    if m in ('interior', 'mechanics-chassis', 'mirror'): continue
    z = 0.05 if p == 0 else 0.07; at = {}; mp = []; nv = []
    for v in vs:
        d = v[3:6]; a = max(range(3), key=lambda k: abs(d[k])); k = (round(v[0]/z), round(v[1]/z), round(v[2]/z), a, d[a] > 0)
        if k not in at: at[k] = len(nv); nv.append(v)
        mp.append(at[k])
    nt = []; seen = set()
    for i in range(0, len(tr), 3):
        t = [mp[x] for x in tr[i:i+3]]
        if len(set(t)) == 3 and tuple(sorted(t)) not in seen: seen.add(tuple(sorted(t))); nt += t
    far[(p, m)] = (nv, nt)
save('suv5_far', hub, far)
for t, z in (('interior_baseColor.jpeg', 1024), ('body_baseColor.png', 1024), ('wheels-brakes_baseColor.png', 512), ('tire-low_baseColor.png', 512), ('mechanics-chassis_baseColor.png', 512)): Image.open(g.d + 'textures/' + t).convert('RGB').resize((z, z), Image.LANCZOS).save(O + 'suv_' + t.split('_')[0] + '.png')
im = Image.open(O + 'suv_body.png'); px = im.load()   # 原来的米色换成好认的颜色，换漆时才不会连黑车顶一起染
for y in range(im.height):
    for x in range(im.width):
        r, gg, b = px[x, y]
        if r > 85 and r - b > 9: px[x, y] = tuple(min(255, int(c * r / 148)) for c in (160, 143, 40))
im.save(O + 'suv_body.png'); im = Image.open(g.d + 'textures/body_baseColor.png').convert('RGB').resize((256, 256), Image.NEAREST); print(im.getcolors(65536) and sorted(im.getcolors(65536), reverse=True)[:8])
