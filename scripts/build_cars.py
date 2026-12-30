"""把两个 Sketchfab 模型（CC BY 4.0）转成游戏用的格式：
车包 Generic passenger car pack / Comrade1280 → pack_*.bytes；轿车 Generic Sedan Car / Márcio Meireles → sedan3.bytes
格式同 gull_r：四个轮心、组数、每组（零件号、材质名、顶点、三角）。"""
import json, os, struct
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

# ── 车包 ──
g = G(R + '/data/CarPack/'); root = g.g['nodes'].index(next(n for n in g.g['nodes'] if n.get('name') == 'RootNode')); kids = g.g['nodes'][root]['children']; S = 0.94 / 1000
mats = g.g['materials']; img = lambda m: g.g['images'][g.g['textures'][mats[m]['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]['uri']
bodies = [k for k in kids if 'body' in g.g['nodes'][k]['name'].lower()]; wheels = [k for k in kids if 'wheel' in g.g['nodes'][k]['name'].lower()]; done = set()
for b in bodies:
    n = g.g['nodes'][b]; B = n['matrix']; name = n['name'].split()[0].lower(); side = name == 'coupe'
    def f(p, w, B=B, side=side):
        d = [p[k] - B[12+k] * w for k in range(3)]; x, y, z = (sum(B[c*4+k] * d[k] for k in range(3)) for c in range(3)); k = S if w else 1; return (-y*k, z*k, x*k) if side else (-x*k, z*k, -y*k)
    out = {}
    for nm, M, q in g.prims(b, I4):
        m = mats[q['material']]['name']; g.add(out, (0, 'Body' if m.startswith('Body') else 'Optics' if m.startswith('Optics') else 'Glass'), M, q, f)
        if m.startswith('Body'): Image.open(g.d + img(q['material'])).convert('RGB').resize((1024, 1024), Image.LANCZOS).save(O + f'pack_{name}_body.png')
    near = sorted(wheels, key=lambda k: (g.g['nodes'][k]['matrix'][12]-B[12])**2 + (g.g['nodes'][k]['matrix'][14]-B[14])**2)[:4]; done |= set(near); at = {k: f(g.g['nodes'][k]['matrix'][12:15], 1) for k in near}; hub = order(at.values())
    for k in near:
        for nm, M, q in g.prims(k, I4):
            if not mats[q['material']]['name'].startswith('Whee'): continue
            g.add(out, (hub.index(at[k]) + 1, 'Wheel'), M, q, f, at[k]); Image.open(g.d + img(q['material'])).convert('RGB').resize((512, 512), Image.LANCZOS).save(O + f'pack_{name}_wheel.png')
    save('pack_' + name, hub, out)
Image.open(g.d + 'textures/Optics_baseColor.jpeg').convert('RGB').resize((1024, 1024)).save(O + 'pack_optics.png'); print('没用上的轮子', len(wheels) - len(done))

# ── 轿车 ──
g = G(R + '/data/Sedan/'); mats = g.g['materials']; out = {}; hub = None; items = list(g.prims(g.g['scenes'][0]['nodes'][0], I4)); par = {c: i for i, n in enumerate(g.g['nodes']) for c in n.get('children', [])}; names = []
def owner(i):
    while g.g['nodes'][i].get('name', '').startswith('Object_'): i = par[i]
    return g.g['nodes'][i]['name']
mesh2 = {id(q): owner(i) for i, n in enumerate(g.g['nodes']) if 'mesh' in n for q in g.g['meshes'][n['mesh']]['primitives']}
f = lambda p, w: (-p[0], p[1], p[2]); wh = []
for nm, M, q in items:
    o = mesh2[id(q)].lower(); names.append(o + ':' + mats[q['material']]['name']); 
    if any(k in o for k in ('engine', 'escape-pipes', 'frame-front')): continue
    if o.startswith('generic-'): wh.append((M, q)); continue
    g.add(out, (-1 if o.startswith('door-front') and '-l' in o[10:] or o.startswith(('side-mirror-l', 'side-mirror-trim-l')) else 0, mats[q['material']]['name']), M, q, f)   # -1 是驾驶座的门
def mid(M, q): a = g.g['accessors'][q['attributes']['POSITION']]; return f([sum(M[c*4+r] * (a['min'][c] + a['max'][c]) / 2 for c in range(3)) + M[12+r] for r in range(3)], 1)
cs = {}
for M, q in wh: c = mid(M, q); cs.setdefault((c[2] > 0, c[0] > 0), []).append((c, M, q))
hub = [cs[k][0][0] for k in ((True, False), (True, True), (False, False), (False, True))]
for i, k in enumerate(((True, False), (True, True), (False, False), (False, True))):
    for c, M, q in cs[k]: g.add(out, (i + 1, mats[q['material']]['name']), M, q, f, hub[i])
save('sedan3', hub, out); print(' '.join(n for n in names[40:]))
for t, z in (('interior_baseColor', 1024), ('tire-low_baseColor', 512), ('honeycomb-grill-pattern_baseColor', 512), ('honeycomb-grill-pattern-small_baseColor', 512), ('Car_Paint_-_All_Colors_baseColor', 512)): Image.open(g.d + 'textures/' + t + '.png').convert('RGBA').resize((z, z), Image.LANCZOS).save(O + 'sedan_' + t.split('_')[0] + '.png')
Image.open(g.d + 'textures/tire-low_normal.png').convert('RGB').resize((1024, 1024)).save(O + 'sedan_tire_N.png')
