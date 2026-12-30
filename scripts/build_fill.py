"""补缺的楼：真实的小区、园区、商业用地里，地图几乎没画楼的，按常见排法生成。这些楼是推测的，类型记成 3。
另外补上地图里真有、但用“关系”画的楼（航站楼等，之前的转换漏了）：轮廓和位置是真的，大的按 26 米一格拼出来，也记成 3，重跑时一起重做。
再用 3D-GloBFP 的真实轮廓和高度补上地图没画的楼（见 footprints.py）；两份数据都没有楼的地块才推测。
用法：先跑 build_small.py，再 python3 scripts/build_fill.py <上海.osm.pbf> <3D-GloBFP 解压目录> <没处理过的原始 shanghai.bytes>。用地范围 © OpenStreetMap contributors (ODbL)"""
import array, collections, math, multiprocessing as mp, os, random, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import pbf, footprints
F = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'shanghai.bytes')
LON, LAT = 121.4737, 31.2304; KX = 111320 * math.cos(math.radians(LAT)); KY = 110900
def area(p): return abs(sum(p[i-1][0] * p[i][1] - p[i][0] * p[i-1][1] for i in range(len(p)))) / 2
def inside(x, y, p):
    r = False; j = len(p) - 1
    for i in range(len(p)):
        (a, b), (c, d) = p[i], p[j]
        if (b > y) != (d > y) and x < (c - a) * (y - b) / (d - b) + a: r = not r
        j = i
    return r
def clip(p, nx, ny, k):
    """留下 nx*x+ny*y<=k 的一半"""
    out = []
    for a, b in zip(p, p[1:] + p[:1]):
        u, v = a[0]*nx + a[1]*ny - k, b[0]*nx + b[1]*ny - k
        if u <= 0: out.append(a)
        if (u < 0 < v) or (v < 0 < u): t = u / (u - v); out.append((a[0] + (b[0]-a[0])*t, a[1] + (b[1]-a[1])*t))
    return out
def true_fill(B, new, road, used, rect, folder, shops):
    """真实轮廓补楼：近似成矩形，凹的（L 形、回字形）对半切开再近似；和已有的楼重叠就不要，压路先挪再缩"""
    G = collections.defaultdict(list); stat = collections.Counter()
    def put(q):
        R = math.hypot(q[2], q[3]) / 2
        for a in range(int((q[0]-R)//40), int((q[0]+R)//40) + 1):
            for b in range(int((q[1]-R)//40), int((q[1]+R)//40) + 1): G[a, b].append(q)
    def box(L, i): return (L[i]*2 - 930, -620 - L[i+1]*2, L[i+2]/2, L[i+3]/2, math.cos(-L[i+4]/1e4), math.sin(-L[i+4]/1e4), i if L is B else -1)
    for L in (B, new):
        for i in range(0, len(L), 6): put(box(L, i))
    def apart(p, q):
        dx, dy = q[0] - p[0], q[1] - p[1]; c, s = p[4]*q[4] + p[5]*q[5], p[4]*q[5] - p[5]*q[4]; c, s = abs(c), abs(s)
        pw, pd, qw, qd = (max(z * 0.35, z / 2 - 0.8) for z in (p[2], p[3], q[2], q[3]))
        return (abs(dx*p[4] + dy*p[5]) > pw + qw*c + qd*s or abs(-dx*p[5] + dy*p[4]) > pd + qw*s + qd*c
             or abs(dx*q[4] + dy*q[5]) > qw + pw*c + pd*s or abs(-dx*q[5] + dy*q[4]) > qd + pw*s + pd*c)
    def cells(q): R = math.hypot(q[2], q[3]) / 2; return ((a, b) for a in range(int((q[0]-R)//40), int((q[0]+R)//40) + 1) for b in range(int((q[1]-R)//40), int((q[1]+R)//40) + 1))
    def taken(q): return any(not apart(q, o) for k in cells(q) for o in G.get(k, ()))
    def onroad(q):
        x, y, w, d, c, s = q[:6]; R = math.hypot(w, d) / 2 + 16
        return any(abs((o[0]-x)*c + (o[1]-y)*s) < w/2 + o[2] - 5.5 and abs(-(o[0]-x)*s + (o[1]-y)*c) < d/2 + o[2] - 5.5 for a in range(int((x-R)//40), int((x+R)//40) + 1) for b in range(int((y-R)//40), int((y+R)//40) + 1) for o in road.get((a, b), ()))
    def split(p, deep=0):
        r = rect(p + p[:1]); S = area(p)
        if not r or S < 40: return
        _, t, u0, u1, v0, v1 = r; w, d = u1 - u0, v1 - v0; c, s = math.cos(t), math.sin(t)
        if min(w, d) < 3: return
        if deep < 4 and (S > 250 and S / (w*d) < 0.72 or max(w, d) > 90 and S / (w*d) < 0.9):
            nx, ny, k = (c, s, (u0+u1)/2) if w >= d else (-s, c, (v0+v1)/2)
            for h in (clip(p, nx, ny, k), clip(p, -nx, -ny, -k)):
                if len(h) > 2: yield from split(h, deep + 1)
            return
        u, v = (u0+u1)/2, (v0+v1)/2; k = math.sqrt(min(1, S / (w*d))); yield u*c - v*s, u*s + v*c, w*k, d*k, c, s, t
    ext = lambda f, k: f(L[i+k] for L in (B,) for i in range(0, len(L), 6)); x0, x1, y0, y1 = ext(min, 0)*2 - 930, ext(max, 0)*2 - 930, -620 - ext(max, 1)*2, -620 - ext(min, 1)*2
    P = [([((x - LON)*KX - 930, (y - LAT)*KY - 620) for x, y in p[:-1]], h) for p, h in footprints.read(folder, (x0+930)/KX + LON, (y0+620)/KY + LAT, (x1+930)/KX + LON, (y1+620)/KY + LAT)]
    P = [(area(p), p, min(600, max(3.2, h))) for p, h in P if len(p) > 2]; P.sort(key=lambda q: -q[0]); print('真实轮廓', len(P))
    # 已有的真楼，高度是随手填的（不是整米、也不是整层）就换成估算高度
    done = set()
    for S, p, h in P:
        if S < 40 or S > 60000: continue
        X, Y = sum(q[0] for q in p) / len(p), sum(q[1] for q in p) / len(p)
        for o in G.get((int(X // 40), int(Y // 40)), ()):
            i = o[6]
            if i < 0 or i in done or not inside(o[0], o[1], p): continue
            done.add(i); v = (B[i+5] & 0xffff) >> 2; k = B[i+5] & 3
            if v % 10 and min(v % 33, 33 - v % 33) and v < (700 if k == 2 else 210): B[i+5] = min(8000, round(h * 10)) * 4 + k; stat['换高度'] += 1
    for S, p, h in P:
        if S < 40: stat['太小'] += 1; continue
        if S > 60000: stat['太大'] += 1; continue
        for x, y, w, d, c, s, t in split(p):
            q = (x, y, w, d, c, s, -1)
            if taken(q): stat['已有'] += 1; continue
            if onroad(q):
                for g, k in [(g, k) for k in (1, .85, .7) for g in (0, 2, 4)]:
                    hit = next((z for a in range(8 if g else 1) for z in [(x + g*math.cos(a*math.pi/4), y + g*math.sin(a*math.pi/4), w*k, d*k, c, s, -1)] if min(z[2], z[3]) > 4 and not onroad(z) and not taken(z)), None)
                    if hit: q = hit; stat['挪开路'] += 1; break
                else: stat['压路不要'] += 1; continue
            put(q); used[int(q[0] // 40), int(q[1] // 40)].append(q[:4]); stat['补上'] += 1
            new.extend([round((q[0] + 930) / 2), round((-620 - q[1]) / 2), round(q[2] * 2), round(q[3] * 2), round(-t * 1e4), min(8000, round(h * 10)) * 4 + (3 if any(inside(q[0], q[1], z) for z in shops.get((int(q[0] // 200), int(q[1] // 200)), ())) else 1)])  # 3 商业用地里的，大块做玻璃幕墙；1 其他
    print('真实轮廓补楼', dict(stat))
def main():
    d = open(F, 'rb').read(); nb = struct.unpack_from('<i', d)[0]; B = array.array('h', d[4:4+nb*12]); real = array.array('h')
    if True:  # 切过的大楼、改过的高度不可逆：真楼一律从原始文件取，路和水用当前文件的
        z = open(sys.argv[3], 'rb').read(); B = array.array('h', z[4:4+struct.unpack_from('<i', z)[0]*12])
    for i in range(0, len(B), 6):
        if B[i+5] & 3 != 3: real.extend(B[i:i+6])
    B = real; n0 = len(B) // 6; o = 4 + nb * 12; rest = d[o:]
    I = lambda: struct.unpack_from('<i', d, o)[0]; n = I(); o += 4; v = struct.unpack_from(f'<{2*n}i', d, o); o += 8 * n; ne = I(); o += 4; road = collections.defaultdict(list)
    for _ in range(ne):
        a, b = struct.unpack_from('<2i', d, o); cls, ln, one, lv = d[o+8:o+12]; m = struct.unpack_from('<i', d, o + 12)[0]; q = struct.unpack_from(f'<{2*m}i', d, o + 16); o += 16 + 8 * m
        p = [v[2*a:2*a+2], *(q[i:i+2] for i in range(0, 2*m, 2)), v[2*b:2*b+2]]; hw = ln * (1.7 if one else 3.4) + (6.5 if lv != 1 else 9)
        for (ax, ay), (bx, by) in zip(p, p[1:]):
            c = max(1, math.ceil(math.dist((ax, ay), (bx, by)) / 6))
            for z in range(c + 1): x, y = ax + (bx-ax)*z/c, ay + (by-ay)*z/c; road[int(x // 40), int(y // 40)].append((x, y, hw))
    used = collections.defaultdict(list)
    for i in range(0, len(B), 6): x, y = B[i] * 2 - 930, -620 - B[i+1] * 2; used[x // 40, y // 40].append((x, y, B[i+2] / 2, B[i+3] / 2))
    with mp.Pool(4) as p: R = p.map(pbf.block, pbf.blobs(sys.argv[1]), chunksize=4)
    N, W, RL = {}, [], []
    for a, _, w, r in R: N.update(a); W += w; RL += r
    P = lambda w: [((N[k][0] - LON) * KX - 930, (N[k][1] - LAT) * KY - 620) for k in w if k in N]
    wet = collections.defaultdict(list); land = []
    for i, t, w in W:
        if w[0] != w[-1]: continue
        k = t.get('landuse'); no = t.get('natural') == 'water' or t.get('leisure') in ('park', 'garden', 'pitch', 'golf_course') or k in ('grass', 'forest', 'cemetery', 'construction', 'basin', 'reservoir') or t.get('amenity') == 'parking'
        if not no and k not in ('residential', 'industrial', 'commercial', 'retail'): continue
        p = P(w)
        if len(p) < 4: continue
        if no:
            xs, ys = [c[0] for c in p], [c[1] for c in p]
            if (max(xs) - min(xs)) * (max(ys) - min(ys)) > 4e7: continue
            for a in range(int(min(xs) // 200), int(max(xs) // 200) + 1):
                for b in range(int(min(ys) // 200), int(max(ys) // 200) + 1): wet[a, b].append(p)
        else: land.append((i, k, p))
    new = array.array('h'); ways = {i: (t, w) for i, t, w in W}; big = []; fixed = 0
    def rect(p):
        best = None
        for a, b in zip(p, p[1:]):
            if math.dist(a, b) < 3: continue
            t = math.atan2(b[1] - a[1], b[0] - a[0]); t -= math.pi / 2 * round(t / (math.pi / 2)); c, s = math.cos(t), math.sin(t)
            us, vs = [q[0]*c + q[1]*s for q in p], [-q[0]*s + q[1]*c for q in p]; S = (max(us) - min(us)) * (max(vs) - min(vs))
            if not best or S < best[0]: best = (S, t, min(us), max(us), min(vs), max(vs))
        return best
    def rings(parts):
        """外轮廓常拆成几段线，首尾相接拼成圈"""
        parts = [list(w) for w in parts]; out = []
        while parts:
            r = parts.pop()
            while r[0] != r[-1]:
                for k, q in enumerate(parts):
                    if q[0] == r[-1]: r += q[1:]; break
                    if q[-1] == r[-1]: r += q[::-1][1:]; break
                else: break
                parts.pop(k)
            if r[0] == r[-1]: out.append(r)
        return out
    for i, t, ms in RL:
        if 'building' in t or t.get('aeroway') == 'terminal': big += [(t, P(r)) for r in rings(ways[k][1] for k, _, role in ms if role == 'outer' and k in ways)]
    big += [(t, P(w)) for i, t, w in W if (t.get('building') in ('train_station', 'terminal') or t.get('aeroway') == 'terminal') and w[0] == w[-1]]
    for t, p in big:
        if len(p) < 4 or area(p) < 60 or max(abs(c) for q in p for c in q) > 60000: continue
        b = rect(p)
        if not b: continue
        _, a, u0, u1, v0, v1 = b; c, s = math.cos(a), math.sin(a); S = area(p); hub = t.get('building') in ('train_station', 'terminal') or t.get('aeroway') == 'terminal'
        try: h = float(t.get('height', '0').split()[0]) or float(t.get('building:levels', '0')) * 3.4
        except ValueError: h = 0
        h = h or (26 if hub else 16); x0, x1, y0, y1 = min(q[0] for q in p), max(q[0] for q in p), min(q[1] for q in p), max(q[1] for q in p)
        if sum(q[2] * q[3] for i in range(int(x0 // 40), int(x1 // 40) + 1) for j in range(int(y0 // 40), int(y1 // 40) + 1) for q in used.get((i, j), ()) if inside(q[0], q[1], p)) > S * 0.3: continue
        nu, nv = (max(1, round((u1 - u0) / 26)), max(1, round((v1 - v0) / 26))) if S > 3000 else (1, 1); du, dv = (u1 - u0) / nu, (v1 - v0) / nv; put = 0
        for i in range(nu):
            for j in range(nv):
                u, v = u0 + (i + .5) * du, v0 + (j + .5) * dv; x, y = u*c - v*s, u*s + v*c
                if nu * nv > 1 and not inside(x, y, p): continue
                k = 1 if nu * nv > 1 else max(0.6, math.sqrt(S / max(1, (u1 - u0) * (v1 - v0)))); new.extend([round((x + 930) / 2), round((-620 - y) / 2), round(du * 2 * k), round(dv * 2 * k), round(-a * 1e4), min(8000, round(h * 10)) * 4 + 3]); used[int(x // 40), int(y // 40)].append((x, y, du * k, dv * k)); put += 1
        fixed += put > 0
    # 整栋大楼只要压到一点路，游戏就整栋不要（虹桥的航站楼、火车站就是这样没的）：切成 26 米一块，只丢压路的那几块
    keep = array.array('h'); chopped = 0
    for i in range(0, len(B), 6):
        x, y, w, dd, t = B[i]*2 - 930, -620 - B[i+1]*2, B[i+2]/2, B[i+3]/2, -B[i+4]/1e4; c, s = math.cos(t), math.sin(t)
        def block(x, y, w, dd): return any(abs((q[0]-x)*c + (q[1]-y)*s) < w/2 + q[2] - 6 and abs(-(q[0]-x)*s + (q[1]-y)*c) < dd/2 + q[2] - 6 for a in range(int((x-w/2-dd/2-20)//40), int((x+w/2+dd/2+20)//40) + 1) for b in range(int((y-w/2-dd/2-20)//40), int((y+w/2+dd/2+20)//40) + 1) for q in road.get((a, b), ()))
        if w * dd < 3000 or B[i+5] < 0 or not block(x, y, w, dd): keep.extend(B[i:i+6]); continue
        nu, nv = max(1, round(w / 26)), max(1, round(dd / 26)); chopped += 1
        for a in range(nu):
            for b in range(nv):
                u, v = (a + .5) * w / nu - w / 2, (b + .5) * dd / nv - dd / 2; p, q = x + u*c - v*s, y + u*s + v*c
                if not block(p, q, w / nu, dd / nv): new.extend([round((p + 930) / 2), round((-620 - q) / 2), round(w * 2 / nu), round(dd * 2 / nv), B[i+4], (B[i+5] | 3)])
    B = keep; print('压路的大楼切块', chopped, '栋'); print('补回漏掉的真楼', fixed, '栋，拼成', len(new) // 6, '块')
    shops = collections.defaultdict(list)
    for _, k, p in land:
        if k in ('commercial', 'retail') and area(p) < 4e6:
            for a in range(int(min(c[0] for c in p) // 200), int(max(c[0] for c in p) // 200) + 1):
                for b in range(int(min(c[1] for c in p) // 200), int(max(c[1] for c in p) // 200) + 1): shops[a, b].append(p)
    true_fill(B, new, road, used, rect, sys.argv[2], shops)
    count = collections.Counter(); plots = collections.Counter()
    for i, k, p in land:
        S = area(p); xs, ys = [c[0] for c in p], [c[1] for c in p]; x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        if not 5000 < S < 1.5e6 or max(abs(x0), abs(x1), abs(y0), abs(y1)) > 60000: continue
        have = sum(b[2] * b[3] for a in range(int(x0 // 40), int(x1 // 40) + 1) for c in range(int(y0 // 40), int(y1 // 40) + 1) for b in used.get((a, c), ()) if inside(b[0], b[1], p))
        if have / S > 0.04: continue
        g = random.Random(i); best = (0, 0)
        for (ax, ay), (bx, by) in zip(p, p[1:]):
            L = math.dist((ax, ay), (bx, by)); t = math.atan2(by - ay, bx - ax); t -= math.pi / 2 * round(t / (math.pi / 2))
            if L > best[0] and abs(t) < 0.6: best = (L, t)
        t = best[1]; c, s = math.cos(t), math.sin(t); far = math.hypot((x0 + x1) / 2, (y0 + y1) / 2)
        if k == 'residential': bw, bd, gx, gy, hs = (30, 15, 16, 34, [54, 66, 78, 99]) if S > 25000 and far > 4000 and g.random() < 0.45 else (46, 12, 9, 17, [16.5, 19.8])
        elif k == 'industrial': bw, bd, gx, gy, hs = 62, 30, 14, 16, [9, 11, 13]
        else: bw, bd, gx, gy, hs = 42, 24, 18, 22, [22, 30, 42, 60]
        same = g.choice(hs); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; R2 = math.hypot(x1 - x0, y1 - y0) / 2; done = 0; v0 = -R2 + g.random() * 10
        while v0 < R2:
            u0 = -R2 + g.random() * 6
            while u0 < R2:
                x, y = cx + u0 * c - v0 * s, cy + u0 * s + v0 * c; u0 += bw + gx
                if not all(inside(x + a * (bw/2+4) * c - b * (bd/2+4) * s, y + a * (bw/2+4) * s + b * (bd/2+4) * c, p) for a in (-1, 0, 1) for b in (-1, 1)): continue
                hit = lambda G, f: any(f(q) for a in range(-2, 3) for b in range(-2, 3) for q in G.get((int(x // 40) + a, int(y // 40) + b), ()))
                if hit(road, lambda q: abs((q[0]-x)*c + (q[1]-y)*s) < bw/2 + q[2] and abs(-(q[0]-x)*s + (q[1]-y)*c) < bd/2 + q[2]) or hit(used, lambda q: math.dist(q[:2], (x, y)) < (bw + max(q[2], q[3])) / 2 + 5 and math.dist(q[:2], (x, y)) > 0.1): continue
                if any(inside(a, b, q) for a, b in ((x, y), (x + bw/2*c, y + bw/2*s), (x - bw/2*c, y - bw/2*s)) for q in wet.get((int(a // 200), int(b // 200)), ())): continue
                h = same if g.random() < 0.75 else g.choice(hs); new.extend([round((x + 930) / 2), round((-620 - y) / 2), bw * 2, bd * 2, round(-t * 1e4), min(8000, round(h * 10)) * 4 + 3]); count[k] += 1; done += 1
            v0 += bd + gy
        plots[k] += done > 0
    B.extend(new); open(F, 'wb').write(struct.pack('<i', len(B) // 6) + B.tobytes() + rest); print('原有楼', n0, '补', len(new) // 6, dict(count), '地块', dict(plots), '文件', round(os.path.getsize(F) / 1e6, 2), 'MB')
    hq = lambda L: sum(1 for i in range(0, len(L), 6) if abs(L[i]*2-930+15184) < 1000 and abs(-620-L[i+1]*2+4159) < 1000); print('虹桥站周围 2 公里见方：', hq(B) - hq(new), '→', hq(B))
    ring = sorted({(round(x, 1), round(y, 1)) for _, t, w in W if 'highway' in t and t.get('name') in ('人民路', '中华路') for x, y in P(w) if abs(x) < 2500 and abs(y) < 3000})
    def half(q):
        h = []
        for c in q:
            while len(h) > 1 and (h[-1][0]-h[-2][0])*(c[1]-h[-2][1]) - (h[-1][1]-h[-2][1])*(c[0]-h[-2][0]) <= 0: h.pop()
            h.append(c)
        return h[:-1]
    print('老城厢环线', half(ring) + half(ring[::-1]))
if __name__ == '__main__': main()
