"""把真实的小马路接进 Assets/Resources/shanghai.bytes：原有路段编号不变，中间被接上的地面路切成两段，新的都加在最后。
用法：python3 scripts/build_small.py <上海.osm.pbf>。有名字的小路铺全市；没名字的多半是小区里的内部路，只在衡复一带收。地图 © OpenStreetMap contributors (ODbL)"""
import array, collections, math, multiprocessing as mp, os, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import pbf
BOX = (-65000, 65000, -65000, 75000); FR = (-5700, -3650, -3500, -1900); RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources')
SRC = os.path.join(RES, '..', '..', '.base', 'Resources'); LON, LAT = 121.4737, 31.2304; KX = 111320 * math.cos(math.radians(LAT)); KY = 110900
def main():
    d = open(os.path.join(SRC, 'shanghai.bytes'), 'rb').read(); o = 0
    def I(n=1):
        nonlocal o
        v = struct.unpack_from(f'<{n}i', d, o); o += 4 * n; return v if n > 1 else v[0]
    n = I(); head = d[:4 + n * 12]; o = len(head); n = I(); v = struct.unpack_from(f'<{2*n}i', d, o); o += 8 * n; node = [tuple(v[i:i+2]) for i in range(0, 2*n, 2)]
    E = []
    for _ in range(I()):
        a, b = I(2); at = d[o:o+4]; o += 4; m = I(); q = struct.unpack_from(f'<{2*m}i', d, o); o += 8 * m; E.append([a, b, at, [q[i:i+2] for i in range(0, 2*m, 2)]])
    tail = d[o:]; e0 = len(E); m = open(os.path.join(SRC, 'merge.bytes'), 'rb').read(); assert struct.unpack_from('<i', m)[0] == e0
    # 匝道数据里已经改过形状的路段，不能切
    k = 8; used = set()
    for _ in range(struct.unpack_from('<i', m, 4)[0]): used.add(struct.unpack_from('<i', m, k)[0]); k += 12; k += 4 + 8 * struct.unpack_from('<i', m, k)[0]
    assert k == len(m)
    with mp.Pool(4) as p: R = p.map(pbf.block, pbf.blobs(sys.argv[1]), chunksize=4)
    N, W = {}, []
    for a, _, w, _ in R: N.update(a); W += w
    xy = lambda k: (round((N[k][0] - LON) * KX) - 930, -620 - round(-(N[k][1] - LAT) * KY)); inside = lambda p, b: b[0] < p[0] < b[1] and b[2] < p[1] < b[3]; inb = lambda p: inside(p, BOX)
    big = {'motorway', 'trunk', 'primary', 'secondary', 'tertiary'}; small = {'residential', 'unclassified', 'living_street'}; S = []; use = collections.Counter()
    for _, t, w in W:
        h = t.get('highway', '').replace('_link', ''); w = [k for k in w if k in N]
        if h not in big | small or len(w) < 2: continue
        if h in small and t.get('access') not in ('no', 'private') and not t.get('tunnel') and (t.get('name') or h == 'unclassified' or all(inside(xy(k), FR) for k in w)) and all(inb(xy(k)) for k in w): S.append((t, w)); use[w[0]] += 1; use[w[-1]] += 1
        use.update(set(w))
    near = [i for i, e in enumerate(E) if e[2][3] == 0 and i not in used and any(inb(node[k]) for k in e[:2])]; pts = {node[k]: k for i in near for k in E[i][:2]}; made = {}; cut = collections.defaultdict(list)
    G = 40; gp, ge = collections.defaultdict(list), collections.defaultdict(set)
    for q, j in pts.items(): gp[q[0] // G, q[1] // G].append((q, j))
    for i in near:
        e = E[i]; q = [node[e[0]], *e[3], node[e[1]]]
        for (ax, ay), (bx, by) in zip(q, q[1:]):
            c = max(1, math.ceil(math.dist((ax, ay), (bx, by)) / 20))
            for z in range(c + 1): ge[int((ax + (bx-ax)*z/c) // G), int((ay + (by-ay)*z/c) // G)].add(i)
    around = lambda g, p: [x for a in (-1, 0, 1) for b in (-1, 0, 1) for x in g.get((p[0] // G + a, p[1] // G + b), ())]
    onbig = {k for _, t, w in W if t.get('highway', '').replace('_link', '') in big for k in w}
    def join(k):
        """这个路口在游戏路网里是哪个节点；落在大路中间就把大路切开"""
        if k in made: return made[k]
        p = xy(k); r = pts.get(p)
        if r is None and k in onbig:
            best = (6, None)
            for q, j in around(gp, p):
                g = math.dist(p, q)
                if g < best[0]: best = (g, j)
            r = best[1]
            if r is None:
                best = (6, None)
                for i in sorted(set(around(ge, p))):
                    e = E[i]; q = [node[e[0]], *e[3], node[e[1]]]
                    for s in range(1, len(q)):
                        (ax, ay), (bx, by) = q[s-1], q[s]; L = (bx-ax)**2 + (by-ay)**2
                        if not L: continue
                        u = max(0, min(1, ((p[0]-ax)*(bx-ax) + (p[1]-ay)*(by-ay)) / L)); c = (ax + u*(bx-ax), ay + u*(by-ay)); g = math.dist(p, c)
                        if g < best[0]: best = (g, (i, s, u, c))
                if best[1]: i, s, u, c = best[1]; r = len(node); node.append((round(c[0]), round(c[1]))); cut[i].append((s + u, r))
        if r is None: r = len(node); node.append(p)
        made[k] = r; return r
    def simp(p, e=1.5):
        if len(p) < 3: return p
        (ax, ay), (bx, by) = p[0], p[-1]; L = math.dist(p[0], p[-1]); b, k = e, 0
        for i in range(1, len(p) - 1):
            g = abs((bx-ax)*(p[i][1]-ay) - (by-ay)*(p[i][0]-ax)) / L if L else math.dist(p[0], p[i])
            if g > b: b, k = g, i
        return simp(p[:k+1], e)[:-1] + simp(p[k:], e) if k else [p[0], p[-1]]
    new, km = [], 0
    # 隧道口附近的坡很浅：横在上面的小路会把隧道挤低、接口出台阶，不接
    deg = collections.defaultdict(set)
    for e in E: deg[e[0]].add(e[2][3] == 2); deg[e[1]].add(e[2][3] == 2)
    mouth = collections.defaultdict(list)
    for e in E:
        if e[2][3] != 2: continue
        ends = [node[k] for k in e[:2] if len(deg[k]) == 2]; q = [node[e[0]], *e[3], node[e[1]]]
        near_mouth = lambda c: any(math.dist(c, m) < 75 for m in ends) or any(math.dist(c, node[k]) < 75 for k in e[:2])
        for a, b in zip(q, q[1:]):
            n = max(1, math.ceil(math.dist(a, b) / 5))
            for z in range(n + 1):
                c = (a[0] + (b[0]-a[0])*z/n, a[1] + (b[1]-a[1])*z/n)
                if near_mouth(c): mouth[int(c[0] // 20), int(c[1] // 20)].append(c)
    def over(p):
        for a, b in zip(p, p[1:]):
            n = max(1, math.ceil(math.dist(a, b) / 5))
            for z in range(n + 1):
                x, y = a[0] + (b[0]-a[0])*z/n, a[1] + (b[1]-a[1])*z/n
                if any(math.dist((x, y), c) < 9 for i in (-1, 0, 1) for j in (-1, 0, 1) for c in mouth.get((int(x // 20) + i, int(y // 20) + j), ())): return True
        return False
    skipped = 0
    for t, w in S:
        one = t.get('oneway') in ('yes', '1', '-1'); w = w[::-1] if t.get('oneway') == '-1' else w; s = 0
        try: ln = int(t.get('lanes', '1'))
        except ValueError: ln = 1
        ln = max(1, min(2, ln if one else ln // 2)); lv = 1 if t.get('bridge') not in (None, 'no') else 0
        for i in range(1, len(w)):
            if use[w[i]] > 1 or i == len(w) - 1:
                if lv == 0 and over([xy(k) for k in w[s:i+1]]): s = i; skipped += 1; continue
                mid = simp([xy(k) for k in w[s:i+1]])[1:-1]; a, b = join(w[s]), join(w[i]); s = i
                if a != b: new.append([a, b, bytes([4, ln, int(one), lv]), mid]); q = [node[a], *mid, node[b]]; km += sum(math.dist(q[j-1], q[j]) for j in range(1, len(q))) / 1000
    for i, c in cut.items():
        a, b, at, mid = E[i]; c.sort(); q = [node[a], *mid, node[b]]; part = []; cur, s = a, 0
        for u, r in c: part.append([cur, r, at, q[s+1:math.ceil(u)] if s < len(q) else []]); cur, s = r, math.ceil(u) - 1
        part.append([cur, b, at, q[s+1:-1]]); E[i] = part[0]; new += part[1:]
    E += new; print('隧道口上方不接的小路', skipped, '段')
    # 自查：从大路能走到多少小路
    assert not used & set(cut)
    adj = collections.defaultdict(list)
    for a, b, *_ in E: adj[a].append(b); adj[b].append(a)
    seen = {E[near[0]][0]}; st = list(seen)
    while st:
        for y in adj[st.pop()]:
            if y not in seen: seen.add(y); st.append(y)
    lost = {id(e) for e in new if e[2][0] == 4 and e[0] not in seen}; dead = sum(id(e) in lost for e in new); new = [e for e in new if id(e) not in lost]; E = E[:e0] + new
    out = bytearray(head); out += struct.pack('<i', len(node)) + array.array('i', [c for p in node for c in p]).tobytes() + struct.pack('<i', len(E))
    for a, b, at, mid in E: out += struct.pack('<ii', a, b) + at + struct.pack('<i', len(mid)) + array.array('i', [c for p in mid for c in p]).tobytes()
    open(os.path.join(RES, 'shanghai.bytes'), 'wb').write(out + tail)
    open(os.path.join(RES, 'merge.bytes'), 'wb').write(struct.pack('<i', len(E)) + m[4:])
    print('加入小马路', len(S), '条', round(km), 'km；路段', e0, '→', len(E), '；切开大路', len(cut), '段；去掉不连通的', dead, '段','；文件', round(len(out + tail) / 1e6, 2), 'MB')
    # 性能：玩家周围那一块要处理多少段路。真楼：照 City 的规则缩 9 次还压着路的会被去掉
    def load(L):
        c = collections.Counter()
        for a, b, *_ in L: c[node[a][0] // 1430, node[a][1] // 1170] += 1
        v = sorted(c.values()); return v[-1], v[len(v) * 95 // 100], v[len(v) // 2]
    print('每块路段数 最多/95%/一半：原来', load(E[:e0]), '现在', load(E))
    seg = collections.defaultdict(list)
    for a, b, at, mid in E[e0:]:
        if at[3]: continue
        q = [node[a], *mid, node[b]]; hw = at[1] * 1.7 + 0.5 if at[2] else 4.2 if at[1] == 1 else at[1] * 3.4 + 0.5
        for (ax, ay), (bx, by) in zip(q, q[1:]):
            m = max(1, math.ceil(math.dist((ax, ay), (bx, by)) / 3))
            for z in range(m + 1): x, y = ax + (bx-ax)*z/m, ay + (by-ay)*z/m; seg[int(x // 50), int(y // 50)].append((x, y, hw + 2.2))
    nb = (len(head) - 4) // 12; B = array.array('h', head[4:]); gone = shrunk = 0
    for i in range(0, nb * 6, 6):
        x, z, w, dd, an = B[i] * 2 - 930, -620 - B[i+1] * 2, B[i+2] / 2, B[i+3] / 2, -B[i+4] / 1e4; c, sn = math.cos(an), math.sin(an); R = int((w + dd) / 2 // 50) + 1; need = 1
        P = [q for a in range(-R, R + 1) for b in range(-R, R + 1) for q in seg.get((x // 50 + a, z // 50 + b), ())]
        L = [(abs((px-x)*c + (py-z)*sn), abs(-(px-x)*sn + (py-z)*c), g) for px, py, g in P]; k = 0
        while k < 9 and min(w, dd) > 4 and any(u < w/2 + g and v < dd/2 + g for u, v, g in L): w *= .9; dd *= .9; k += 1
        if k: gone += k == 9 or min(w, dd) <= 4; shrunk += 1
    print('受新路影响的楼', shrunk, '其中会被去掉', gone, '，共', nb)
if __name__ == '__main__': main()
