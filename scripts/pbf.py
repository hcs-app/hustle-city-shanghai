"""不装任何包读 .osm.pbf：blocks() 逐块给出 (节点, 路径, 关系)。地图 © OpenStreetMap contributors (ODbL)"""
import struct, zlib
def fields(b):
    i, n = 0, len(b)
    while i < n:
        k = s = 0
        while True:
            c = b[i]; i += 1; k |= (c & 127) << s; s += 7
            if c < 128: break
        t = k & 7
        if t == 0:
            v = s = 0
            while True:
                c = b[i]; i += 1; v |= (c & 127) << s; s += 7
                if c < 128: break
        elif t == 2:
            l = s = 0
            while True:
                c = b[i]; i += 1; l |= (c & 127) << s; s += 7
                if c < 128: break
            v = b[i:i+l]; i += l
        elif t == 1: v = b[i:i+8]; i += 8
        elif t == 5: v = b[i:i+4]; i += 4
        else: raise ValueError(t)
        yield k >> 3, v
def ints(b, signed=False):
    out = []; v = s = 0
    for c in b:
        v |= (c & 127) << s
        if c < 128: out.append((v >> 1) ^ -(v & 1) if signed else v); v = s = 0
        else: s += 7
    return out
def delta(b):
    x = 0; out = []
    for d in ints(b, True): x += d; out.append(x)
    return out
def blobs(path):
    out = []
    with open(path, 'rb') as f:
        while h := f.read(4):
            hd = dict(fields(f.read(struct.unpack('>i', h)[0]))); b = f.read(hd[3])
            if hd[1] == b'OSMData': out.append(b)
    return out
def block(raw):
    d = dict(fields(raw)); raw = zlib.decompress(d[3]) if 3 in d else d[1]
    st, groups, gran, la0, lo0 = [], [], 100, 0, 0
    for k, v in fields(raw):
        if k == 1: st = [x.decode('utf8', 'replace') for _, x in fields(v)]
        elif k == 2: groups.append(v)
        elif k == 17: gran = v
        elif k == 19: la0 = v
        elif k == 20: lo0 = v
    nodes, tagged, ways, rels = {}, [], [], []
    for g in groups:
        for k, v in fields(g):
            if k == 2:
                e = dict(fields(v)); ids = delta(e[1]); la = delta(e[8]); lo = delta(e[9])
                for a, b, c in zip(ids, la, lo): nodes[a] = ((lo0 + gran * c) * 1e-9, (la0 + gran * b) * 1e-9)
                kv = ints(e.get(10, b'')); j = q = 0
                while j < len(kv):
                    if kv[j] == 0: q += 1; j += 1; continue
                    t = {}
                    while kv[j]: t[st[kv[j]]] = st[kv[j+1]]; j += 2
                    tagged.append((ids[q], t))
            elif k == 1:
                e = dict(fields(v)); z = lambda n: (n >> 1) ^ -(n & 1); nodes[z(e[1])] = ((lo0 + gran * z(e[9])) * 1e-9, (la0 + gran * z(e[8])) * 1e-9)
            elif k in (3, 4):
                e = dict(fields(v)); t = {st[a]: st[b] for a, b in zip(ints(e.get(2, b'')), ints(e.get(3, b'')))}
                if k == 3: ways.append((e[1], t, delta(e.get(8, b''))))
                else: rels.append((e[1], t, list(zip(delta(e.get(9, b'')), ints(e.get(10, b'')), (st[r] for r in ints(e.get(8, b'')))))))
    return nodes, tagged, ways, rels
