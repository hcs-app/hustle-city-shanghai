"""把 Khronos 的 Car Concept（CC BY 4.0）转成 Unity 能直接读的 Assets/Resources/Car/gull_r.bytes。
去掉带 Khronos 标志的徽标、车牌和贴图。按 零件 × 材质 合并：零件 0 车身，1-4 车轮（以轮心为原点）。"""
import json, os, struct, shutil
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); D = R + '/data/CarConcept/'; O = R + '/Assets/Resources/Car/'
g = json.load(open(D + 'CarConcept.gltf')); buf = open(D + 'CarConcept.data.bin', 'rb').read(); A = g['accessors']; V = g['bufferViews']
def read(i):
    a = A[i]; v = V[a['bufferView']]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; f, s = ('f', 4) if a['componentType'] == 5126 else ('H', 2)
    st = v.get('byteStride') or n * s; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); q = struct.Struct('<%d%s' % (n, f)); return [q.unpack_from(buf, o + k * st) for k in range(a['count'])]
def mul(a, b): return [sum(a[k * 4 + r] * b[c * 4 + k] for k in range(4)) for c in range(4) for r in range(4)]   # 列主序
def local(n):
    if 'matrix' in n: return n['matrix']
    x, y, z, w = n.get('rotation', [0, 0, 0, 1]); t = n.get('translation', [0, 0, 0]); s = n.get('scale', [1, 1, 1])
    m = [1-2*(y*y+z*z), 2*(x*y+z*w), 2*(x*z-y*w), 0, 2*(x*y-z*w), 1-2*(x*x+z*z), 2*(y*z+x*w), 0, 2*(x*z+y*w), 2*(y*z-x*w), 1-2*(x*x+y*y), 0]
    return [m[c * 4 + r] * (s[c] if r < 3 else 1) for c in range(3) for r in range(4)] + t + [1]
W = ['WheelFrontL', 'WheelFrontR', 'WheelRearL', 'WheelRearR']; center = {}; G = {}; names = [m.get('name', 'Black') for m in g['materials']]
def walk(i, M, part):
    n = g['nodes'][i]; name = n.get('name', ''); L0 = local(n); M = mul(M, [1,0,0,0, 0,1,0,0, 0,0,1,0] + list(L0[12:]) if name in W else L0)  # 轮子原本打了方向，这里摆正
    if name in W: part = W.index(name) + 1; center[part] = (-M[12], M[13], M[14])
    if name == 'BodyDoorLColor1': part = -1   # 驾驶座的门
    if 'mesh' in n and name not in ('InteriorSteeringEmblem', 'License Plate'):
        for q in g['meshes'][n['mesh']]['primitives']:
            at = q['attributes']; P = read(at['POSITION']); N = read(at['NORMAL']); T = read(at['TEXCOORD_0']) if 'TEXCOORD_0' in at else [(0, 0)] * len(P); I = [k[0] for k in read(q['indices'])]
            pad = 'BrakePad' in name; p2 = 0 if pad and part > 0 else part; key = (p2, q['material']); vs, tr = G.setdefault(key, ([], [])); b = len(vs); c = center.get(p2, (0, 0, 0))
            for p, m, t in zip(P, N, T):
                x, y, z = (M[r] * p[0] + M[4 + r] * p[1] + M[8 + r] * p[2] + M[12 + r] for r in range(3)); a, d, e = (M[r] * m[0] + M[4 + r] * m[1] + M[8 + r] * m[2] for r in range(3)); L = (a * a + d * d + e * e) ** .5 or 1
                vs.append((-x - c[0], y - c[1], z - c[2], -a / L, d / L, e / L, t[0], 1 - t[1]))
            for k in range(0, len(I), 3): tr += [b + I[k], b + I[k + 2], b + I[k + 1]]
    for k in n.get('children', []): walk(k, M, part)
for r in g['scenes'][0]['nodes']: walk(r, [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1], 0)
with open(O + 'gull_r.bytes', 'wb') as f:
    f.write(struct.pack('<12f', *[v for k in (1, 2, 3, 4) for v in center[k]])); f.write(struct.pack('<i', len(G)))
    for (p, m), (vs, tr) in sorted(G.items()):
        s = names[m].encode(); f.write(struct.pack('<iB', p, len(s)) + s + struct.pack('<ii', len(vs), len(tr))); [f.write(struct.pack('<8f', *v)) for v in vs]; f.write(struct.pack('<%di' % len(tr), *tr))
for t in ('Hex_N', 'Powdercoat_N', 'Tireside_C', 'Tireside_N', 'Tiretread_N', 'Mechanical_N', 'Dash_E', 'Dot_N'): shutil.copy(D + t + '.png', O)
al = [v for (p, m), (vs, tr) in G.items() if p == 0 for v in vs]; print('组', len(G), '三角', sum(len(t) for _, t in G.values()) // 3, '范围', [round(min(v[k] for v in al), 2) for k in range(3)], [round(max(v[k] for v in al), 2) for k in range(3)], '轮心', {k: [round(x, 2) for x in v] for k, v in center.items()}, round(os.path.getsize(O + 'gull_r.bytes') / 1e6, 1), 'MB')
