"""从《上海天际线》的真实地图数据里切出广东路、福州路一带，写成 Assets/Resources/block.json。
坐标：原点 = 原数据 (930, -620)，X 向东、Z 向北，单位米。地图 © OpenStreetMap contributors (ODbL)"""
import array, json, math, os
P = os.path.expanduser('~/wawa/mayor/public/'); O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'block.json')
CX, CZ = 930, -620; X0, X1, Z0, Z1 = 330, 1560, -1160, -190
b = array.array('h'); b.frombytes(open(P + 'buildings.bin', 'rb').read())
near, far = [], []
marks = [(2056, -1253, 90), (2646, -355, 70), (2779, -477, 60), (2627, -554, 60)]  # 东方明珠、上海中心、环球、金茂，另外建模
for i in range(0, len(b), 6):
    x, z, w, d, r, h = b[i] * 2, b[i+1] * 2, b[i+2] / 2, b[i+3] / 2, b[i+4] / 1e4, (b[i+5] >> 2) / 10; k = b[i+5] & 3
    row = [x - CX, -(z - CZ), round(w, 1), round(d, 1), round(-r, 4), round(h, 1), k]
    if X0 < x < X1 and Z0 < z < Z1: near.append(row)
    elif h > 45 and -900 < x < 5200 and -4200 < z < 2600 and not any(math.hypot(x - a, z - c) < q for a, c, q in marks): far.append(row)
R = json.load(open(P + 'roads.json')); N = R['nodes']; roads = []
for e in R['edges']:
    if e[5] == 2: continue
    p = [(N[2*e[0]], N[2*e[0]+1])] + list(zip(e[6::2], e[7::2])) + [(N[2*e[1]], N[2*e[1]+1])]
    if any(X0 - 100 < x < X1 + 100 and Z0 - 100 < z < Z1 + 100 for x, z in p):
        roads.append({'a': e[0], 'b': e[1], 'c': e[2], 'lanes': e[3], 'one': e[4], 'over': e[5], 'p': [v for x, z in p for v in (x - CX, -(z - CZ))]})
water = []
for q in json.load(open(P + 'city.json'))['water']:
    o = q[0]; pts = [(o[i] * 5 - CX, -(o[i+1] * 5 - CZ)) for i in range(0, len(o), 2)]
    if any(200 < x < 900 and -600 < z < 800 for x, z in pts): water.append([v for p in pts for v in p])
json.dump({'near': [{'v': r} for r in near], 'far': [{'v': r} for r in far], 'roads': roads, 'water': [{'v': w} for w in water]}, open(O, 'w'), separators=(',', ':'))
print('近处楼', len(near), '远处高楼', len(far), '路段', len(roads), '水面', len(water), [len(w)//2 for w in water], round(os.path.getsize(O)/1e3), 'KB')
