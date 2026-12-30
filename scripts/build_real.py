"""第二步：真车模型 → Assets/Resources/Car/real_*.bytes（只在本地用，.gitignore 已排除）。
自动摆正、按真车长度缩放、分出轮子、车漆、玻璃，其余零件的颜色和光泽写进顶点里。需要 numpy。用法 build_real.py 临时目录 [车名]"""
import json, os, re, struct, sys, shutil
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); R = H + '/../data/Real/'; O = os.environ.get('CAROUT', H + '/../Assets/Resources/Car') + '/'; T = sys.argv[1]
LAMP = r'Brake_Lights?_On|Turn|Indicator|Reverse|Fog.*On|Blink'   # 刹车、转向时才亮的灯，平时不画
CARS = {  # 车长、车头方向、车漆材质、整件去掉的、按材质认的轮子
    'su7': (4.997, (0, 0, 1), {4}, None, ()), 'yu7': (4.999, (0, 0, 1), {5}, None, ()), 'et7': (5.101, (0, 0, 1), {1}, None, ()),
    'es7': (4.912, (0, 0, 1), {12}, r'INCH|Shadow|Untitled|Mesh_86|Hook', ()), 'm9': (5.230, (-1, 0, 0), {1, 4}, None, ()), 'ep9': (4.888, (0, 0, 1), {13}, None, (5, 16, 17, 18)),
    'm3': (4.694, (0, 0, -1), {8}, None, (52, 53, 54, 55, 56, 57)), 'my': (4.79, (0, 0, -1), {1, 3}, LAMP, (22, 23)), 'ms': (4.979, (0, 0, 1), {19}, None, (0, 1, 2, 3, 4, 5)),
    'mx': (5.057, (0, 0, -1), {1, 4, 16}, LAMP, (64, 65)), 'ct': (5.683, (0, 0, -1), {3, 5}, LAMP, (0, 1)), 'rs': (4.62, (0, 0, 1), {6}, None, (0, 4, 5)),
    'z009': (5.209, (0, 0, -1), {3}, None, (32, 33, 34, 35)), 'dolphin': (4.15, (0, 0, 1), {9}, None, (2, 3, 10, 15, 27, 30)), 'mini': (2.92, (0, 0, 1), {0}, r'SM_Root', (7, 12, 13)), 'rs6': (4.995, (0, 0, 1), {21}, r'Engine_Geo', ()),
    'ghost': (5.399, (0, 0, 1), {17}, r'rrghost_(wheel_c\.004|engine|engbay|exhaust|tubs|ransmission|intercooler|upperarm|lowerarm|transfercase|tierod|swaybar|subframe|strut|steeringbox|spring|shock|driveshaft|diff)', (64,)), 'tur': (4.535, (0, 0, 1), {14}, None, (0, 2, 3, 4, 5, 7, 8)), 'gt3': (4.572, (0, 0, 1), {23}, None, (21,)),
    'f8': (4.611, (0, 0, 1), {16}, None, (14,)), 'sf90': (4.848, (0, 0, 1), {21}, None, (25,)), 'rev': (4.947, (-1, 0, 0), {20}, None, (13, 14, 17, 18, 19)), 'bent': (4.850, (0, 0, 1), {6}, r'Engine_Geo', (0,)), 'g63': (4.873, (0, 0, 1), {23}, r'Engine_Geo', (3,))}
LUX = ('ghost', 'tur', 'gt3', 'f8', 'sf90', 'rev', 'bent', 'g63')
SEE = {('ghost', 21): 0.45, ('ghost', 52): 0.18, ('ghost', 42): 0.5, ('rev', 31): 0.45, ('rev', 30): 0.25}   # 玻璃的透明度，原文件标得太黑或者没标
SKIN = {('ghost', 29): (0.50, 0.38, 0.26), ('ghost', 30): (0.58, 0.47, 0.34), ('ghost', 61): (0.10, 0.07, 0.05), ('ghost', 62): (0.16, 0.12, 0.09), ('ghost', 69): (0.05, 0.05, 0.055)}   # 紫色内饰换成米色皮
# 驾驶座的门：有名字的按名字认；没名字的按形状认，先找连成一片、门那么大的车漆，再把落在门范围里的零件都算上
DOOR = {'m3': r'/door_lf_dummy', 'my': r'/Door_LF_Spatial', 'mx': r'/Door_LF_Locator', 'ct': r'/Door_LF_Spatial', 'ms': r'/door_dside_f', 'et7': r'/Door_LF(/|$)', 'es7': r'/ES7_Door_LF', 'm9': r'QianMen_L|qianmen_n', 'su7': None, 'yu7': None, 'rs': None, 'z009': r'/door_dside_f', 'dolphin': None, 'mini': None, 'rs6': None, 'ghost': r'/rrghost_door\w*F[LR]', 'tur': None, 'gt3': None, 'f8': None, 'sf90': None, 'rev': None, 'bent': None, 'g63': None}
TESLA = ('m3', 'my', 'ms', 'mx', 'ct', 'rs')
WHEEL = re.compile(r'SM_Hub|SM_Disk|polySurface|carTyre|carWheel(?!LogoBase_Scuff)|LONG_RANGE|^Wheel1|luntai|lungu_|^lodA_0\d|TireCombined|rrghost_wheel', re.I)
def lin(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def pieces(v, I):
    _, inv = np.unique(np.round(v, 4), axis=0, return_inverse=True); T = inv.reshape(-1)[I]; p = np.arange(T.max() + 1)
    while True:
        q = p.copy(); lo = q[T].min(1)
        for k in range(3): np.minimum.at(q, T[:, k], lo)
        q = q[q]
        if (q == p).all(): return p[T[:, 0]]
        p = q
def doors(d, P, path, PAINT, Ht):
    """每个零件的每个三角是不是驾驶座的门"""
    if d not in DOOR: return [np.zeros(len(p[5]), bool) for p in P]
    if DOOR[d]: return [(v[I][:, :, 0].max(1) < -0.3) if re.search(DOOR[d], a) else np.zeros(len(I), bool) for a, (_, m, v, n, u, I) in zip(path, P)]
    box = []; seed = []
    for _, m, v, n, u, I in P:
        L = pieces(v, I); b = {}
        for l in np.unique(L): t = v[I[L == l]].reshape(-1, 3); b[l] = (t.min(0), t.max(0))
        box.append((L, b))
        if m in PAINT: seed += [q for q in b.values() if q[1][0] < -0.5 and 1.0 < q[1][2] - q[0][2] < 1.6 and q[1][1] - q[0][1] > 0.5 and -0.6 < (q[0][2] + q[1][2]) / 2 < 1.0]
    if not seed: print('   没有单独的门'); return [np.zeros(len(p[5]), bool) for p in P]
    lo = np.min([q[0] for q in seed], 0); hi = np.max([q[1] for q in seed], 0); out = []
    for (L, b), (_, m, v, n, u, I), nm in zip(box, P, path):
        ok = [l for l, (a, c) in b.items() if c[0] < -0.52 and (a[0] + c[0]) / 2 < -0.64 and a[2] > lo[2] - 0.09 and c[2] < hi[2] + 0.06 and a[1] > lo[1] - 0.03 and c[1] < Ht - 0.02]; hit = np.isin(L, ok)
        if d == 'rs':   # 车窗略往里收；内饰板和对侧连成一体，按位置取
            if 'Glass' in nm: hit |= np.isin(L, [l for l, (a, c) in b.items() if c[0] < -0.5 and a[2] > lo[2] - 0.09 and c[2] < hi[2]])
            elif m not in PAINT: t = v[I]; hit |= (t[:, :, 0].max(1) < -0.6) & (t[:, :, 1].min(1) > lo[1] + 0.02) & (t[:, :, 1].max(1) < hi[1] + 0.02) & (t[:, :, 2].min(1) > lo[2] + 0.02) & (t[:, :, 2].max(1) < hi[2] - 0.1)
        out.append(hit)
    return out
def build(d):
    LEN, fr, PAINT, DROP, WM = CARS[d]; g = json.load(open(R + d + '/scene.gltf')); buf = open(R + d + '/scene.bin', 'rb').read(); A, N, MT = g['accessors'], g['nodes'], g['materials']; par = {c: i for i, n in enumerate(N) for c in n.get('children', [])}
    def rd(i):
        a = A[i]; v = g['bufferViews'][a['bufferView']]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]; z = np.dtype(t).itemsize; st = v.get('byteStride') or n * z; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); return np.ndarray((a['count'], n), t, buf, o, (st, z)).copy()
    def loc(n):
        if 'matrix' in n: return np.array(n['matrix'], float).reshape(4, 4).T
        M = np.eye(4); x, y, z, w = n.get('rotation', [0, 0, 0, 1]); M[:3, :3] = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]; M[:3, :3] = M[:3, :3] * np.array(n.get('scale', [1, 1, 1])); M[:3, 3] = n.get('translation', [0, 0, 0]); return M
    W = {}; st = [(i, np.eye(4)) for i in g['scenes'][0]['nodes']]
    while st: i, P = st.pop(); W[i] = P @ loc(N[i]); st += [(c, W[i]) for c in N[i].get('children', [])]
    fr = np.array(fr, float); left = np.cross([0, 1, 0], fr); B = np.stack([-left, [0, 1, 0], fr])   # 模型坐标 → 游戏坐标（镜像一次）
    if d == 'ghost': B[0] *= -1   # 右舵翻成左舵
    if d == 'gt3': MT.append(json.loads(json.dumps(MT[19])))   # 白色的地方当车漆，绿色拉花留着贴图
    for (q, m), c in SKIN.items():
        if q == d: MT[m]['pbrMetallicRoughness']['baseColorFactor'] = [*c, 1]
    tex = {}
    def image(m):
        t = MT[m].get('pbrMetallicRoughness', {}).get('baseColorTexture')
        if t is None: return None
        u = os.path.basename(g['images'][g['textures'][t['index']]['source']]['uri'])
        if u not in tex: r = open(f'{T}/{d}/{u}.raw', 'rb').read(); w, h = struct.unpack('<ii', r[:8]); tex[u] = np.frombuffer(r, 'u1', offset=8).reshape(h, w, 4)
        return u, tex[u]
    path = []; P = []   # 名字 材质 顶点 法线 贴图坐标 三角
    for i, n in enumerate(N):
        if 'mesh' not in n or i not in W: continue
        q = i
        while N[q].get('name', '').startswith('Object_') and q in par: q = par[q]
        nm = N[q].get('name', ''); z = i; up = [N[i].get('name', '')]
        while z in par: z = par[z]; up.append(N[z].get('name', ''))
        if DROP and re.search(DROP, nm): continue
        if any('alliper' in x for x in up): nm += '_aliper'
        for p in g['meshes'][n['mesh']]['primitives']:
            m = p['material']; M = W[i][:3, :3]; v = (rd(p['attributes']['POSITION']) @ M.T + W[i][:3, 3]) @ B.T; nn = rd(p['attributes']['NORMAL']) @ np.linalg.inv(M) @ B.T; nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9
            uv = rd(p['attributes']['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in p['attributes'] else np.zeros((len(v), 2)); I = rd(p['indices']).reshape(-1, 3).astype(int)
            if d == 'z009' and (v[:, 0].mean() < -1.4 or 'wheel' not in nm and re.search(r'\.001/', '/'.join(up[::-1]) + '/')): continue   # 文件里有两辆车，只要关着门的那辆
            c = np.cross(v[I[:, 1]] - v[I[:, 0]], v[I[:, 2]] - v[I[:, 0]]); path.append('/' + '/'.join(up[::-1])); bad = (c * nn[I].sum(1)).sum(1) < 0; I[bad] = I[bad][:, [0, 2, 1]]
            if d == 'gt3' and m == 19:
                im = image(m)[1]; h, w = im.shape[:2]; px = im[np.floor(uv[:, 1] % 1 * h).astype(int) % h, np.floor(uv[:, 0] % 1 * w).astype(int) % w, :3].astype(int); line = (np.ptp(px, axis=1) > 40)[I].any(1) | (px.max(1) < 120)[I].any(1)
                path.pop()
                for mm, J in ((23, I[~line]), (m, I[line])):
                    if len(J): P.append((nm, mm, v, nn, uv, J)); path.append('/' + '/'.join(up[::-1]))
                continue
            P.append((nm, m, v, nn, uv, I))
    lo = np.min([p[2].min(0) for p in P], 0); hi = np.max([p[2].max(0) for p in P], 0); S = LEN / (hi - lo)[2]; mid = (lo + hi) / 2; mid[1] = lo[1]
    P = [(a, m, (v - mid) * S, n, u, I) for a, m, v, n, u, I in P]; Ht = (hi - lo)[1] * S
    iswheel = lambda nm, m: m in WM or bool(WHEEL.search(nm)) and 'aliper' not in nm
    # 四个轮心：各角上轮子零件的范围
    pts = np.concatenate([v[np.unique(I)] for a, m, v, n, u, I in P if iswheel(a, m)]); hub = []
    for z in (1, -1):
        for x in (-1, 1): q = pts[(pts[:, 2] * z > 0) & (pts[:, 0] * x > 0)]; a, b = q.min(0), q.max(0); hub.append((a + b) / 2)
    hub = np.array(hub); rad = hub[:, 1].mean(); hub[:, 0] = [-abs(hub[:, 0]).mean(), abs(hub[:, 0]).mean()] * 2
    if d == 'rev':   # 轮圈和车身黑漆是同一种材质，按位置把落在轮子里的零件挑出来
        P2 = []; path2 = []
        for (a, m, v, n, u, I), q in zip(P, path):
            if iswheel(a, m) or not len(I): P2.append((a, m, v, n, u, I)); path2.append(q); continue
            L = pieces(v, I); ids, inv = np.unique(L, return_inverse=True); t = v[I]; mn = np.full((len(ids), 3), 9e9); mx = -mn; np.minimum.at(mn, inv, t.min(1)); np.maximum.at(mx, inv, t.max(1)); hit = np.zeros(len(ids), bool)
            for h in hub: hit |= (np.maximum(np.abs(mn - h), np.abs(mx - h))[:, 1:].max(1) < rad * 0.80) & (np.abs((mn + mx)[:, 1:] / 2 - h[1:]).max(1) < rad * 0.5) & (np.abs((mn + mx)[:, 0] / 2 - h[0]) < 0.16)
            hit = hit[inv]
            for w in (False, True):
                if (hit == w).any(): P2.append((a + ('_luntai' if w else ''), m, v, n, u, I[hit == w])); path2.append(q)
        P, path = P2, path2
    DR = doors(d, P, path, PAINT, Ht); print(d, '车门三角', sum(int(x.sum()) for x in DR))
    def cabin(c): lim = np.interp(c[:, 1], [0.95, Ht - 0.06], [0.80, 0.52]); return (abs(c[:, 0]) < lim) & (c[:, 1] > 0.30) & (c[:, 1] < Ht - 0.05) & (c[:, 2] < LEN * 0.20) & (c[:, 2] > -LEN * 0.40)
    cnt = {}
    for a, m, v, n, u, I in P:
        im = image(m)
        if im and im[1].shape[0] > 128 and MT[m].get('alphaMode') != 'BLEND' and m not in PAINT: cnt[m] = cnt.get(m, 0) + len(I)
    keep = {m for m in sorted(cnt, key=lambda k: -cnt[k])[:9] if cnt[m] > 150}
    out = [{}, {}]; used = {}
    for (a, m, v, n, u, I), dr in zip(P, DR):
        mt = MT[m]; pb = mt.get('pbrMetallicRoughness', {}); f = np.array(pb.get('baseColorFactor', [1, 1, 1, 1]), float); im = image(m); blend = mt.get('alphaMode') == 'BLEND'; al = f[3]; big = im and im[1].shape[0] > 128
        if blend and al < 0.02: continue
        if m in PAINT or d == 'rs6' and m == 20 or d == 'dolphin' and m == 16: blend = False
        if d in TESLA and blend and not (im and big):
            a0 = al * (float(np.median(im[1][..., 3])) / 255 if im else 1)
            if a0 > 0.95 and not re.match(r'glass', mt['name'], re.I): blend = False   # 标成透明、其实不透明的零件
        glass = blend and not (im and big) or d == 'ep9' and m in (1, 10) or d == 'es7' and m in (17, 18, 38, 40) or d == 'z009' and m == 29 or (d, m) in SEE; col = np.repeat(f[None, :3], len(v), 0)
        if im: h, w = im[1].shape[:2]; px = im[1][(np.floor((u[:, 1] % 1) * h)).astype(int) % h, (np.floor((u[:, 0] % 1) * w)).astype(int) % w] / 255.0; col = col * lin(px[:, :3]); al = al * float(np.median(px[:, 3])) if glass else al
        if m in PAINT and d == 'ct': f[:3] = 0.36   # 不锈钢车身
        if m in PAINT: col = np.repeat(f[None, :3], len(v), 0) if d == 'ct' else np.repeat(np.median(col, 0)[None], len(v), 0)   # 车漆的颗粒贴图只取一个均匀的颜色
        if d == 'ep9' and m in (1, 10): al = 0.55 if m == 1 else 0.10
        if d == 'es7' and glass and not blend: al = 0.35 if m == 17 else 0.55   # 原模型的车窗是实心黑，改成深色膜
        if d == 'z009' and m == 29: al = 0.5
        if (d, m) in SEE: al = SEE[d, m]
        if d in TESLA and re.match(r'glass', mt['name'], re.I) and mt.get('alphaMode') == 'BLEND': glass = blend = True
        if d in TESLA and glass:
            if 'Glass_Interior' in mt['name']: continue   # 玻璃内侧的重复一层
            if 'ight' not in mt['name']: al = min(al, 0.38)
            fc = v[I]; nf = np.cross(fc[:, 1] - fc[:, 0], fc[:, 2] - fc[:, 0]); out_ = fc.mean(1) - np.array([0, Ht * 0.55, -0.1]); flip = (nf * out_).sum(1) < 0   # 朝里的面翻到朝外，不然从外面看是个洞
            u = u[I].reshape(-1, 2); v = fc.reshape(-1, 3); n = n[I].reshape(-1, 3); col = col[I].reshape(-1, 3); I = np.arange(len(v)).reshape(-1, 3); n[np.repeat(flip, 3)] *= -1; I[flip] = I[flip][:, [0, 2, 1]]
        gl = 1 - pb.get('roughnessFactor', 1) if 'roughnessFactor' in pb or not im else 0.45; me = min(1, pb.get('metallicFactor', 1)) * 0.7
        if 'metallicRoughnessTexture' in pb: gl, me = 0.5, 0.25
        e = max(mt.get('emissiveFactor', [0])) if 'emissiveTexture' not in mt else 0
        light = ('ight' in mt['name'] or 'emiss' in mt['name']) and not glass; c = v[I].mean(1); inn = cabin(c); wheel = iswheel(a, m)
        if light and im: g0 = np.where(col.max(1) > 0.45, 2.2, 0.0)
        else: g0 = np.full(len(v), 3.0 if e > 0.3 else 0.0)
        if d in TESLA and not glass and (e > 0.3 or re.search(r'emissive|headlights_|rear_light|_front_light|breaklight|light_night', mt['name'])) and not re.search('LCD|Screen|Display|dicator', mt['name']):
            cz = v[:, 2] > 0; col = np.where(cz[:, None], [0.85, 0.92, 1.0], [1.0, 0.03, 0.02]); g0 = np.full(len(v), 3.0)
        at = np.where(c[:, 2] > 0, 0, 2) + np.where(c[:, 0] > 0, 1, 0) + 1 if wheel else np.where(dr, -1, 0)
        for k in np.unique(at):
            for near in (0, 1):
                sel = at == k
                if near == 1: sel &= ~inn | (glass | (m in PAINT))
                if blend and big and not glass:
                    if near == 1: continue
                    sel &= ~inn
                for part in (0, 1):   # 车厢里的零件压得多一点
                    s2 = sel & (inn == bool(part)); J = I[s2]
                    if not len(J): continue
                    key = 'paint' if m in PAINT else ('solid' if near else 'glass%.2f' % al) if glass else 'cut:' + im[0] if blend and big else 'tex:' + im[0] if m in keep and not near else 'solid'
                    if ':' in key: used[key.split(':')[1]] = 1
                    q = np.unique(J); mp = np.zeros(len(v), int); mp[q] = np.arange(len(q)); J = mp[J]; V = v[q] - (hub[k - 1] if k > 0 else 0); cc = np.full((len(q), 3), 0.004) if glass and near else col[q]; G = np.full(len(q), 0.95 if glass and near else min(gl, 0.42) if part and not glass else gl); X = np.concatenate([V, n[q], u[q][:, :1], 1 - u[q][:, 1:], cc if ':' not in key else np.ones((len(q), 3)), G[:, None], np.full((len(q), 1), 0 if glass else min(me, 0.1) if part else me), (g0[q] * (0 if part else 1))[:, None]], 1)
                    z = (0.075 if k <= 0 else 0.07) if near else (0.022 if d in TESLA else 0.018) if part else (0.011 if d in TESLA and m not in PAINT else 0.006); ax = np.abs(X[:, 3:6]).argmax(1); sg = X[np.arange(len(X)), 3 + ax] > 0
                    K = np.concatenate([np.round(V / z), (ax * 2 + sg)[:, None], np.round(X[:, 6:8] * (0 if near or ':' not in key else 24))], 1).astype(np.int64); _, first, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); J = inv.reshape(-1)[J]; J = J[(J[:, 0] != J[:, 1]) & (J[:, 1] != J[:, 2]) & (J[:, 0] != J[:, 2])]
                    if not len(J): continue
                    J = J[np.unique(np.sort(J, 1), axis=0, return_index=True)[1]]; vs, ts = out[near].setdefault((0 if near and k < 0 else int(k), key), ([], [])); base = sum(len(t) for t in vs); vs.append(X[first]); ts.append(J + base)
    for near, name in ((0, f'real_{d}'), (1, f'real_{d}_far')):
        with open(O + name + '.bytes', 'wb') as fo:
            fo.write(struct.pack('<14f', *hub.reshape(-1), rad, Ht)); fo.write(struct.pack('<i', len(out[near]))); tot = 0
            for (k, key), (vs, ts) in sorted(out[near].items()):
                s = (re.sub(r'(\w+:)(.*)', lambda q: q[1] + f'real_{d}_' + os.path.splitext(q[2])[0], key)).encode(); X = np.concatenate(vs); X = np.concatenate([X[:, :6], X[:, 8:11], X[:, 6:8], X[:, 11:14], np.zeros((len(X), 1))], 1).astype('<f4'); J = np.concatenate(ts).astype('<i4'); tot += len(J); fo.write(struct.pack('<iB', k, len(s)) + s + struct.pack('<ii', len(X), len(J) * 3)); fo.write(X.tobytes()); fo.write(J.tobytes())
        print(name, '三角', tot, '高', round(Ht, 2), '轮半径', round(rad, 3), '轮心', hub.round(2).tolist() if near == 0 else '', '组', len(out[near]), os.path.getsize(O + name + '.bytes') // 1000, 'KB', flush=True)
    for u in used: shutil.copy(f'{T}/{d}/{u}.png', O + f'real_{d}_' + os.path.splitext(u)[0] + '.png')
    if d in TESLA:
        for a, m, v, n, u, I in P:
            nm = MT[m]['name']; t = v[np.unique(I)]; mn, mx = t.min(0), t.max(0)
            if re.search(r'steer', a, re.I) and 'movsteer_1.0.1' not in a and (mx - mn)[0] < 0.6 or a.startswith('roadster.014'): print('  方向盘', a[:30], ((mn + mx) / 2).round(2).tolist(), (mx - mn).round(2).tolist())
            if re.search('emissive|headlights_|_front_light', nm): f0 = t[(t[:, 2] > LEN * 0.36) & (t[:, 0] < -0.3)]; print('  灯', a[:34], nm[:20], len(I), f0.mean(0).round(2).tolist() if len(f0) else '-')
    if d in ('dolphin', 'mini', 'rs6', 'z009') + LUX:
        for a, m, v, n, u, I in P:
            if len(I) > 60000 or iswheel(a, m): continue
            L = pieces(v, I)
            for l in np.unique(L):
                t = v[I[L == l]].reshape(-1, 3); mn, mx = t.min(0), t.max(0); e = mx - mn; c = (mn + mx) / 2
                if len(t) > 250 and 0.28 < e[0] < 0.46 and 0.2 < e[1] < 0.46 and e[2] < 0.3 and -0.6 < c[0] < -0.2 and c[1] > 0.6 and c[2] > -0.3: print('  像方向盘', a[:30], m, len(t) // 3, c.round(2).tolist(), e.round(2).tolist())
    if d in ('ep9', 'm9', 'es7'): print('  ', d, '方向盘等', [(a[:22], MT[m]['name'][:16], ((v[I].reshape(-1, 3).min(0) + v[I].reshape(-1, 3).max(0)) / 2).round(2).tolist()) for a, m, v, n, u, I in P if re.search(r'_sw$|leather1', MT[m]['name'])][:4])
for d in sys.argv[2:] or CARS: build(d)
