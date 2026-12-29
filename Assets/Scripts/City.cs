using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable] public class Row { public float[] v; }
[Serializable] public class RoadRow { public int a, b, c, lanes, one, over, flat; public float[] p, h; }
[Serializable] public class Block { public Row[] near, far, water, park; public RoadRow[] roads; public bool any; public Vector2 org; }

public class House { public float x, z, w, d, r, h; public int kind; public float c, s; public Vector2 Local(float px, float pz) { float dx = px - x, dz = pz - z; return new Vector2(dx * c + dz * s, -dx * s + dz * c); } public Vector2 World(float u, float v) => new Vector2(x + u * c - v * s, z + u * s + v * c); public Vector2 Dir(float u, float v) => new Vector2(u * c - v * s, u * s + v * c); }
public class Road { public List<Vector2> p = new List<Vector2>(); public float half; public int a, b, cls, lanes; public float[] y; public bool[] lid, soft; public bool one, over, flat; public float len, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; }
public class Shop { public Vector2 at, n, wall; public float width, seed; public string name; public bool food, open, street; public int kind; }
public class Door { public Vector2 at, n, wall; public string addr; }

/// 真实街区：楼、路、水的位置，碰撞和找路，以及店铺和门牌放在哪。坐标 Vector2 = (X 东, Z 北)
public class City
{
    public const int GX0 = -385, GZ0 = -400, GW = 790, GH = 840;           // 能活动的范围，一格一米
    public readonly List<House> houses = new List<House>(), far = new List<House>(); public readonly List<Road> roads = new List<Road>(); public readonly List<Vector2[]> water = new List<Vector2[]>();
    public readonly List<Shop> shops = new List<Shop>(); public readonly List<Door> doors = new List<Door>();
    public readonly byte[] cell = new byte[GW * GH];                        // 0 不能走，1 靠墙，2 宽敞，3 马路
    readonly Dictionary<int, List<House>> bucket = new Dictionary<int, List<House>>(); bool[] main, drive; public readonly bool[] bridge = new bool[GW * GH]; readonly List<Vector3> spots = new List<Vector3>();
    static readonly string[] Food = { "阿婆生煎", "老弄堂面馆", "胖哥烧烤", "黄鱼面馆", "沪香小笼", "隆记猪脚饭", "川味麻辣烫", "奶茶研究所", "老街馄饨", "福气烧腊", "兰州拉面", "黄焖鸡米饭", "阿强炒饭", "葱油饼大王", "重庆小面", "深夜砂锅" };
    static readonly string[] Other = { "便民超市", "烟酒茶", "四季水果", "兰姐理发", "五金杂货", "24小时便利", "旺旺打印", "平价药房", "手机维修", "裁缝铺", "福利彩票", "钟表眼镜", "文具用品", "足浴养生", "房产中介", "洗衣店" };
    static readonly string[] Lanes = { "平安里", "福康里", "同德里", "永兴里", "仁和里", "吉祥里", "安乐坊", "长春里" };

    /// 这一块的原点在上海的哪里（相对最初的外滩街区）；同一栋楼不管从哪一块看，掷出来的点数都一样
    public Vector2 org; public System.Random Dice(float x, float z) => new System.Random(unchecked((int)Mathf.Round(x + org.x) * 73856093 ^ (int)Mathf.Round(z + org.y) * 19349663));
    /// 有没有车行、中介这些地方；没有时它们被放在很远处，谁也走不到
    public bool full => dealer.at.x < 9000; static Shop Nowhere(string n) => new Shop { name = n, at = Vector2.one * 9999, wall = Vector2.one * 9999, n = Vector2.up, width = 4 };
    /// 把水面画成 n×n 的格子
    public readonly List<Vector2[]> parks = new List<Vector2[]>(); public bool[] Raster(float x0, float z0, float step, int n, List<Vector2[]> set = null) { var r = new bool[n * n]; foreach (var w in set ?? water) System.Threading.Tasks.Parallel.For(0, n, j => { float y = z0 + (j + 0.5f) * step; var x = new List<float>(); for (int i = 0, k = w.Length - 1; i < w.Length; k = i++) if ((w[i].y > y) != (w[k].y > y)) x.Add((w[k].x - w[i].x) * (y - w[i].y) / (w[k].y - w[i].y) + w[i].x); x.Sort(); for (int q = 0; q + 1 < x.Count; q += 2) for (int i = Mathf.Max(0, Mathf.CeilToInt((x[q] - x0) / step - 0.5f)); i < n && x0 + (i + 0.5f) * step <= x[q + 1]; i++) r[i + j * n] = true; }); return r; }
    public bool OnBridge(Vector2 p) { int k = Index(p); return k >= 0 && bridge[k]; }
    public bool Wet(int k) => wet[k] && !bridge[k];
    public City(string json) : this(JsonUtility.FromJson<Block>(json), new Vector2(-285, 0)) { }
    /// 水面，一格一米；桥面不算
    readonly bool[] wet = new bool[GW * GH]; bool Shore(int i, int j, int m) { bool W(int x, int y) => x >= 0 && y >= 0 && x < GW && y < GH && wet[x + y * GW]; return W(i, j) || W(i + m, j) || W(i - m, j) || W(i, j + m) || W(i, j - m); }
    void Flood() { foreach (var w in water) for (int j = 0; j < GH; j++) { float y = GZ0 + j + 0.5f; var x = new List<float>(); for (int i = 0, k = w.Length - 1; i < w.Length; k = i++) if ((w[i].y > y) != (w[k].y > y)) x.Add((w[k].x - w[i].x) * (y - w[i].y) / (w[k].y - w[i].y) + w[i].x); x.Sort(); for (int q = 0; q + 1 < x.Count; q += 2) for (int i = Mathf.Max(0, Mathf.CeilToInt(x[q] - GX0 - 0.5f)); i < GW && GX0 + i + 0.5f <= x[q + 1]; i++) wet[i + j * GW] = true; } }
    /// 满足条件的格子里最大的一片；near 给了就取离它最近、又不太小的那片
    static bool[] Biggest(Func<int, bool> ok, Vector2? near) { var id = new int[GW * GH]; var st = new Stack<int>(); int n = 0, best = 0; float score = -1e18f; for (int s = 0; s < id.Length; s++) { if (id[s] != 0 || !ok(s)) continue; id[s] = ++n; st.Push(s); int size = 0; float d = 1e9f; while (st.Count > 0) { int k = st.Pop(); size++; if (near != null) d = Mathf.Min(d, (Pos(k) - near.Value).magnitude); foreach (int o in new[] { k + 1, k - 1, k + GW, k - GW }) if (o >= 0 && o < id.Length && id[o] == 0 && ok(o)) { id[o] = n; st.Push(o); } } float v = near != null && size > 4000 ? 1e8f - d * 1e4f : size; if (v > score) { score = v; best = n; } } var r = new bool[id.Length]; for (int k = 0; k < r.Length; k++) r[k] = best > 0 && id[k] == best; return r; }

    /// b 是切好的一块，home 是找店铺时从哪里开始找，stand 是人站的地方（隔着江时决定留哪一岸）
    public City(Block b, Vector2 home, Vector2? stand = null)
    {
        org = b.org;
        foreach (var r in b.roads)
        {
            var q = new Road { a = r.a, b = r.b, cls = r.c, one = r.one == 1, over = r.over == 1 || r.c == 0 && r.flat == 0 && !b.any, flat = r.flat == 1, lanes = r.lanes, y = r.over == 1 && r.h != null && r.h.Length > 1 ? r.h : null }; for (int i = 0; i < r.p.Length; i += 2) q.p.Add(new Vector2(r.p[i], r.p[i + 1]));
            q.half = r.lanes * (q.one ? 1 : 2) * 1.7f + 0.5f; if (!q.one && r.lanes == 1) q.half = 4.2f; for (int i = 1; i < q.p.Count; i++) q.len += (q.p[i] - q.p[i - 1]).magnitude; foreach (var o in q.p) { q.x0 = Mathf.Min(q.x0, o.x); q.x1 = Mathf.Max(q.x1, o.x); q.z0 = Mathf.Min(q.z0, o.y); q.z1 = Mathf.Max(q.z1, o.y); } roads.Add(q);
        }
        foreach (var w in b.water) { var p = new Vector2[w.v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(w.v[2 * i], w.v[2 * i + 1]); water.Add(p); }
        if (b.park != null) foreach (var w in b.park) { var p = new Vector2[w.v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(w.v[2 * i], w.v[2 * i + 1]); parks.Add(p); }
        Flood();
        House H(Row q) => new House { x = q.v[0], z = q.v[1], w = q.v[2], d = q.v[3], r = q.v[4], h = q.v[5], kind = (int)q.v[6], c = Mathf.Cos(q.v[4]), s = Mathf.Sin(q.v[4]) };
        foreach (var q in b.far) far.Add(H(q));
        foreach (var q in b.near)
        {
            // 楼的外形是取的矩形，会压到马路，压到就缩一点；缩不开就不要
            var h = H(q); int k = 0; for (; k < 9 && Mathf.Min(h.w, h.d) > 4 && OnRoad(h); k++) { h.w *= 0.9f; h.d *= 0.9f; }
            if (k == 9 || Mathf.Min(h.w, h.d) <= 4 || InWater(new Vector2(h.x, h.z))) continue; houses.Add(h);
        }
        foreach (var h in houses) { float R = Mathf.Sqrt(h.w * h.w + h.d * h.d) / 2 + 3; for (int i = Key(h.x - R); i <= Key(h.x + R); i++) for (int j = Key(h.z - R); j <= Key(h.z + R); j++) { int k = i * 1000 + j; if (!bucket.TryGetValue(k, out var l)) bucket[k] = l = new List<House>(); l.Add(h); } }
        Ramps(); if (b.any) Dividers();
        for (int j = 0; j < GH; j++) for (int i = 0; i < GW; i++)
        {
            var p = new Vector2(GX0 + i + 0.5f, GZ0 + j + 0.5f); if (i < 2 || j < 2 || i > GW - 3 || j > GH - 3) continue; float d = Wall(p, 1.5f); if (d < 0.6f) continue;
            cell[i + j * GW] = (byte)(d < 1.5f ? 1 : 2);
        }
        for (int j = 0; j < GH; j++) for (int i = 0; i < GW; i++) if (cell[i + j * GW] > 0 && Shore(i, j, 5)) cell[i + j * GW] = 0;
        foreach (var r in roads.Where(r => !r.over)) Along(r, 1, (p, d, t) => { int R = Mathf.CeilToInt(r.half); for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) if (i * i + j * j <= r.half * r.half) { int k = Index(p + new Vector2(i, j)); if (k < 0) continue; int x = k % GW, y = k / GW; if (cell[k] > 0) cell[k] = 3; else if (r.flat && x > 1 && y > 1 && x < GW - 2 && y < GH - 2 && Shore(x, y, 5) && Wall(Pos(k), 1.5f) >= 0.6f) { cell[k] = 3; bridge[k] = true; } } });
        // 隧道引道是斜坡，走路和地面导航都绕开
        foreach (var r in decks) if (r.y.Min() < 0) Along(r, 1, (p, d, t) => { float y = High(r, t); if (y > -0.15f || Shut(r, t) || Soft(r, t)) return; int R = Mathf.CeilToInt(r.half); for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) if (i * i + j * j <= r.half * r.half) { int k = Index(p + new Vector2(i, j)); if (k >= 0) cell[k] = 0; } });
        // 只保留和大马路连着的地方
        main = Biggest(k => cell[k] > 0, stand);
        for (int k = 0; k < cell.Length; k++) if (!main[k]) cell[k] = 0;
        drive = Biggest(k => cell[k] == 3 && Wall(Pos(k), 2) > 1.6f, stand);
        foreach (var r in roads) { if (r.over || r.cls > 4 || r.len < 24) continue; Along(r, 2, (p, d, t) => { if (t < 10 || t > r.len - 10) return; foreach (int q in new[] { 1, -1 }) { var f = r.one ? d : d * q; var o = p + new Vector2(d.y, -d.x) * q * (r.half - 1.4f); int k = Index(o); if (k >= 0 && drive[k]) spots.Add(new Vector3(o.x, o.y, Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg)); } }); }
        Lights(); Places(); Special(home); Parked(); if (b.any) Banks(); doors.RemoveAll(d => !Free(d.at)); shops.RemoveAll(q => !Free(q.at));
    }

    /// 有用处的地方：房产中介、车行、收银的便利店、搬货的批发店和货堆
    public Shop agent, dealer, store, market; public Vector2 pile;
    void Special(Vector2 o)
    {
        var l = shops.Where(q => q.open && !q.food && q.street).OrderBy(q => (q.at - o).sqrMagnitude).ToList(); Shop Take(string n, Func<Shop, bool> ok) { var q = l.FirstOrDefault(ok) ?? l.FirstOrDefault(); if (q == null) return null; l.Remove(q); q.name = n; return q; }
        bool Pile(Shop q, out Vector2 at) { var al = new Vector2(-q.n.y, q.n.x); foreach (float d in new[] { 17f, -17f, 14f, -14f, 20f, -20f }) { at = q.at + al * d + q.n * 1.2f; int k = Index(at); if (k >= 0 && cell[k] == 2 && !shops.Any(z => z.open && (z.at - q.at - al * d).magnitude < 1.5f && z.food) && Path(at, q.at) != null) return true; } at = q.at; return false; }
        if (l.Count < 4) { market = Nowhere("四季果蔬批发"); store = Nowhere("好邻居便利店"); dealer = Nowhere("阿强车行"); agent = Nowhere("安居房产"); pile = market.at; return; } market = Take("四季果蔬批发", q => Pile(q, out pile)); store = Take("好邻居便利店", q => true); dealer = Take("阿强车行", q => (q.at - market.at).magnitude > 25); agent = Take("安居房产", q => (q.at - market.at).magnitude > 25 && (q.at - dealer.at).magnitude > 15);
        foreach (var q in l) if (q.name == "房产中介") q.name = "家电维修";
    }

    // ───── 河岸、桥栏杆、中间隔离栏 ─────
    /// 一段矮墙：a 到 b，n 朝陆地。kind 0 防汛墙，1 桥栏杆，2 马路中间的隔离栏
    public struct Edge { public Vector2 a, b, n; public int kind; } public readonly List<Edge> edges = new List<Edge>();
    void Low(Vector2 a, Vector2 b, float thick, float hgt) { var d = b - a; float L = d.magnitude; if (L < 0.05f) return; d /= L; var o = (a + b) / 2; var h = new House { x = o.x, z = o.y, w = L, d = thick, h = hgt, kind = 12, c = d.x, s = d.y }; float R = L / 2 + 3; for (int i = Key(o.x - R); i <= Key(o.x + R); i++) for (int j = Key(o.y - R); j <= Key(o.y + R); j++) { int k = i * 1000 + j; if (!bucket.TryGetValue(k, out var l)) bucket[k] = l = new List<House>(); l.Add(h); } }
    void Dividers() { foreach (var r in roads) { if (r.over || r.one || r.lanes < 2 || r.cls > 2 || r.len < 70) continue; Vector2? from = null; Along(r, 3, (p, d, t) => { bool ok = t > 20 && t < r.len - 20 && Index(p) >= 0; if (ok && from != null) { edges.Add(new Edge { a = from.Value, b = p, n = new Vector2(d.y, -d.x), kind = 2 }); Low(from.Value, p, 0.12f, 1); } from = ok ? p : (Vector2?)null; }); } }
    void Banks()
    {
        bool W(Vector2 p) { int k = Index(p); return k >= 0 && wet[k]; }
        foreach (var w in water) for (int i = 0, j = w.Length - 1; i < w.Length; j = i++)
        {
            var d = w[i] - w[j]; float L = d.magnitude; if (L < 0.5f || L > 6000) continue; d /= L; var n = new Vector2(d.y, -d.x); int m = Mathf.Max(1, Mathf.RoundToInt(L / 4));
            for (int k = 0; k < m; k++) { Vector2 a = w[j] + d * (L * k / m), b = w[j] + d * (L * (k + 1) / m), o = (a + b) / 2; if (Index(o) < 0) continue; bool p = W(o + n * 1.6f), q = W(o - n * 1.6f); if (p == q) continue; bool near = false; for (float x = -2; x <= 2 && !near; x += 1) for (float y = -2; y <= 2; y += 1) if (OnBridge(o + new Vector2(x, y))) { near = true; break; } if (near) continue; edges.Add(new Edge { a = a, b = b, n = p ? -n : n, kind = 0 }); Low(a, b, 0.4f, 1.1f); }
        }
        foreach (var r in roads) if (r.flat) foreach (int s in new[] { 1, -1 }) { Vector2? from = null; Along(r, 2, (p, d, t) => { var n = new Vector2(d.y, -d.x) * s; var o = p + n * (r.half + 0.35f); int k = Index(p); bool ok = k >= 0 && bridge[k] && !(Index(o + n * 1.6f) is int z && z >= 0 && cell[z] == 3); if (ok && from != null) { edges.Add(new Edge { a = from.Value, b = o, n = -n, kind = 1 }); Low(from.Value, o, 0.2f, 1.1f); } from = ok ? o : (Vector2?)null; }); }
    }

    // ───── 红绿灯 ─────
    /// 靠得近的几个路口共用一组灯。axis 是主路方向（度），trim 是停止线要退多远
    public class Signal { public int id; public float axis, off, trim; public int State(Vector2 d, float t) { float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; bool main = Mathf.Abs(Mathf.DeltaAngle(a * 2, axis * 2)) < 90; float c = Mathf.Repeat(t + off + (main ? 0 : 17), 34); return c < 13 ? 2 : c < 15.5f ? 1 : 0; } }
    public readonly Dictionary<int, Signal> signals = new Dictionary<int, Signal>();
    public bool Link(Road r) => signals.TryGetValue(r.a, out var a) && signals.TryGetValue(r.b, out var b) && a.id == b.id;
    void Lights()
    {
        var deg = new Dictionary<int, List<Road>>(); foreach (var r in roads) if (!r.over && r.cls < 5) foreach (int k in new[] { r.a, r.b }) { if (!deg.TryGetValue(k, out var l)) deg[k] = l = new List<Road>(); l.Add(r); }
        Vector2 At(int k) { var r = deg[k][0]; return r.a == k ? r.p[0] : r.p[r.p.Count - 1]; } float Head(Road r, int k) { int m = r.p.Count - 1; var d = r.a == k ? r.p[1] - r.p[0] : r.p[m] - r.p[m - 1]; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
        var on = deg.Where(q => q.Value.Count > 2 && q.Value.Count(r => r.cls < 4) > 1 && q.Value.Any(r => Mathf.Abs(Mathf.DeltaAngle(Head(r, q.Key) * 2, Head(q.Value[0], q.Key) * 2)) > 80)).Select(q => q.Key).OrderBy(k => k).ToList(); var seen = new HashSet<int>();
        foreach (int s in on)
        {
            if (!seen.Add(s)) continue; var set = new List<int> { s }; for (int i = 0; i < set.Count; i++) foreach (int o in on) if (!seen.Contains(o) && (At(o) - At(set[i])).magnitude < 34 && (At(o) - At(s)).magnitude < 160) { seen.Add(o); set.Add(o); }
            Road big = null; int bk = s; foreach (int k in set) foreach (var r in deg[k]) if (big == null || r.cls < big.cls || r.cls == big.cls && r.len > big.len) { big = r; bk = k; } float axis = Head(big, bk); foreach (int k in set) signals[k] = new Signal { id = s, axis = axis, off = s * 7919 % 340 / 10f, trim = deg[k].Max(r => r.half) + 1.2f };
        }
    }

    // ───── 高架 ─────
    /// 隧道哪几段有盖板：够深的都有；地面马路横穿的地方也有，车从上面过，隧道从下面钻
    void Cover(Road r)
    {
        int n = r.p.Count; r.lid = new bool[n]; r.soft = new bool[n]; var at = new float[n]; for (int i = 1; i < n; i++) at[i] = at[i - 1] + (r.p[i] - r.p[i - 1]).magnitude; var hit = new List<(float a, float b)>();
        foreach (var g in roads)
        {
            if (g.over || g.x1 < r.x0 || g.x0 > r.x1 || g.z1 < r.z0 || g.z0 > r.z1) continue; for (int j = 1; j < g.p.Count; j++) { Vector2 c = g.p[j - 1], e = g.p[j] - c; for (int i = 1; i < n; i++) { Vector2 a = r.p[i - 1], d = r.p[i] - a; float x = d.x * e.y - d.y * e.x; if (Mathf.Abs(x) < 0.01f) continue; var q = c - a; float t = (q.x * e.y - q.y * e.x) / x, u = (q.x * d.y - q.y * d.x) / x; if (t < 0 || t > 1 || u < 0 || u > 1) continue; float s = at[i - 1] + t * d.magnitude; if (s < 1.5f && r.y[0] > -0.1f || s > at[n - 1] - 1.5f && r.y[n - 1] > -0.1f) continue; float w = (g.half + 2 + r.half * Mathf.Abs(Vector2.Dot(d.normalized, e.normalized))) / Mathf.Max(0.25f, Mathf.Abs(x) / (d.magnitude * e.magnitude)); hit.Add((s - w, s + w)); } }
        }
        // 马路横穿的地方提前钻深一点；洞口附近最陡两成
        const float Steep = 0.2f; float Floor(int k) { float m = 9; if (r.y[0] > -0.1f) m = Mathf.Min(m, at[k] * Steep); if (r.y[n - 1] > -0.1f) m = Mathf.Min(m, (at[n - 1] - at[k]) * Steep); return -m; }
        var low = new float[n]; for (int k = 0; k < n; k++) low[k] = Floor(k); foreach (var h in hit) for (int k = 0; k < n; k++) if (k > 0 && at[k - 1] < h.b && at[k] > h.a || k < n - 1 && at[k] < h.b && at[k + 1] > h.a) r.y[k] = Mathf.Max(low[k], Mathf.Min(r.y[k], -2.8f));
        for (int k = 1; k < n; k++) r.y[k] = Mathf.Min(r.y[k], r.y[k - 1] + (at[k] - at[k - 1]) * Steep); for (int k = n - 2; k >= 0; k--) r.y[k] = Mathf.Min(r.y[k], r.y[k + 1] + (at[k + 1] - at[k]) * Steep);
        for (int k = 1; k < n; k++) { float m = (r.y[k] + r.y[k - 1]) / 2; r.lid[k] = m < Lid; foreach (var h in hit) if (at[k] > h.a && at[k - 1] < h.b) { if (m < -2.4f) r.lid[k] = true; else r.soft[k] = true; } }
    }
    static bool Soft(Road r, float t) { for (int i = 1; i < r.p.Count; i++) { float L = (r.p[i] - r.p[i - 1]).magnitude; if (t <= L) return r.soft[i]; t -= L; } return false; }
    static bool Shut(Road r, float t) { if (r.lid == null) return false; for (int i = 1; i < r.p.Count; i++) { float L = (r.p[i] - r.p[i - 1]).magnitude; if (t <= L || i == r.p.Count - 1) return r.lid[i]; t -= L; } return false; }
    /// 在隧道里 y 这个高度，头顶有没有盖板
    public bool Covered(Vector2 p, float y) { if (y > -2) return false; foreach (var r in decks) { if (r.lid == null || !Around(r, p, r.half)) continue; for (int i = 1; i < r.p.Count; i++) { if (!r.lid[i]) continue; var d = r.p[i] - r.p[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - r.p[i - 1], d) / Mathf.Max(0.01f, d.sqrMagnitude)); if ((r.p[i - 1] + d * t - p).magnitude < r.half && Mathf.Abs(Mathf.Lerp(r.y[i - 1], r.y[i], t) - y) < 1.5f) return true; } } return false; }
    public readonly List<Road> decks = new List<Road>();
    /// 路面低过这个高度，头顶就有盖板了
    public const float Lid = -4.9f; public bool Open(Vector2 p) { foreach (var r in decks) { if (r.lid == null || !Around(r, p, r.half)) continue; for (int i = 1; i < r.p.Count; i++) { if (r.lid[i]) continue; var d = r.p[i] - r.p[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - r.p[i - 1], d) / Mathf.Max(0.01f, d.sqrMagnitude)); if ((r.p[i - 1] + d * t - p).magnitude < r.half + 0.3f && Mathf.Lerp(r.y[i - 1], r.y[i], t) < -0.02f) return true; } } return false; } public bool Ramp(Vector2 p) => Deck(p, 0.8f, 0.45f, out _) || Deck(p, -0.8f, 0.45f, out _);
    /// 引桥刚离地的那一截，下面钻不过去，当墙处理
    void Ramps()
    {
        foreach (var r in roads) { if (r.y == null) continue; decks.Add(r); if (r.y.Min() < 0) Cover(r); for (int i = 1; i < r.p.Count; i++) { float m = (r.y[i] + r.y[i - 1]) / 2; bool dug = Mathf.Min(r.y[i], r.y[i - 1]) < -0.75f && !r.lid[i] && !r.soft[i]; if (!dug && (m < 1.1f || m > 3.6f)) continue; var pa = r.p[i - 1]; var pb = r.p[i]; if (dug) { float ya = r.y[i - 1], yb = r.y[i]; if (ya > -0.7f) pa = Vector2.Lerp(pa, pb, (-0.7f - ya) / (yb - ya)); else if (yb > -0.7f) pb = Vector2.Lerp(pb, pa, (-0.7f - yb) / (ya - yb)); } var d = pb - pa; float L = d.magnitude; if (L < 0.5f) continue; d /= L; var o = (pa + pb) / 2; var h = new House { x = o.x, z = o.y, w = L, d = r.half * 2 - (dug ? 0.2f : 0.4f), h = dug ? 1.1f : m, kind = 12, c = d.x, s = d.y }; float R = (L + r.half * 2) / 2 + 3; for (int a = Key(o.x - R); a <= Key(o.x + R); a++) for (int b = Key(o.y - R); b <= Key(o.y + R); b++) { int k = a * 1000 + b; if (!bucket.TryGetValue(k, out var l)) bucket[k] = l = new List<House>(); l.Add(h); } } }
    }
    /// 点投到路中线上：离中线多远、那里的桥面多高、中线上的点
    static float Project(Road r, Vector2 p, out float y, out Vector2 c) { float best = 1e9f; y = 0; c = p; for (int i = 1; i < r.p.Count; i++) { var d = r.p[i] - r.p[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - r.p[i - 1], d) / Mathf.Max(0.01f, d.sqrMagnitude)); var q = r.p[i - 1] + d * t; float m = (p - q).sqrMagnitude; if (m < best) { best = m; c = q; y = Mathf.Lerp(r.y[i - 1], r.y[i], t); } } return Mathf.Sqrt(best); }
    static bool Around(Road r, Vector2 p, float m) => p.x > r.x0 - m && p.x < r.x1 + m && p.y > r.z0 - m && p.y < r.z1 + m;
    /// 头顶有没有低于 top 的桥面，匝道下面不能放高东西
    public bool Roof(Vector2 p, float pad, float top) { foreach (var r in decks) if (r.y != null && Around(r, p, r.half + pad) && Project(r, p, out var y, out _) < r.half + pad && y > 0.05f && y < top) return true; return false; }
    /// 这里在 alt 高度附近有没有桥面
    public bool Deck(Vector2 p, float alt, float tol, out float h, Road not = null) { h = 0; float b = tol; bool ok = false; foreach (var r in decks) { if (r == not || !Around(r, p, r.half) || Project(r, p, out var y, out _) > r.half) continue; float e = Mathf.Abs(y - alt); if (e < b) { b = e; h = y; ok = true; } } return ok; }
    /// 从地面开上桥或开进洞：人在车道里、方向也顺着，才算进去了
    public bool Mouth(Vector2 p, Vector2 dir, out float h) { h = 0; float b = 0.9f; bool ok = false; foreach (var r in decks) { if (!Around(r, p, r.half)) continue; for (int i = 1; i < r.p.Count; i++) { if (Mathf.Min(Mathf.Abs(r.y[i]), Mathf.Abs(r.y[i - 1])) > 0.9f) continue; var d = r.p[i] - r.p[i - 1]; float L = d.magnitude; if (L < 0.01f) continue; d /= L; float t = Vector2.Dot(p - r.p[i - 1], d); if (t < 0 || t > L || Mathf.Abs(Vector2.Dot(d, dir)) < 0.8f || (p - r.p[i - 1] - d * t).magnitude > r.half - 0.7f) continue; float y = Mathf.Lerp(r.y[i - 1], r.y[i], t / L); if (Mathf.Abs(y) < b) { b = Mathf.Abs(y); h = y; ok = true; } } } return ok; }
    /// 护栏：把半径 rad 的车留在桥面里，返回朝里的法线
    public Vector2 Rail(ref Vector2 p, float alt, float rad) { float b = 1e9f, y0 = 0; Vector2 to = p; foreach (var r in decks) { if (!Around(r, p, r.half + 6)) continue; float d = Project(r, p, out var y, out var c), over = d - (r.half - rad); if (Mathf.Abs(y - alt) > 1.5f) continue; if (over <= 0) return Vector2.zero; if (over < b) { b = over; y0 = y; to = c + (p - c) / d * (r.half - rad); } } if (b > 1e8f) return Vector2.zero; var n = (to - p).normalized; p = to; return n; }
    public static float High(Road r, float s) { if (r.y == null) return 0; for (int i = 1; i < r.p.Count; i++) { float L = (r.p[i] - r.p[i - 1]).magnitude; if (s <= L || i == r.p.Count - 1) return Mathf.Lerp(r.y[i - 1], r.y[i], L < 0.01f ? 0 : s / L); s -= L; } return 0; }

    /// 离某处最近的路边停车位置，yaw 是车头朝向
    public Vector2 RoadSpot(Vector2 near, out float yaw)
    {
        float best = 1e9f; var b = new Vector3(near.x, near.y, 0); foreach (var q in spots) { float m = (new Vector2(q.x, q.y) - near).sqrMagnitude; if (m < best) { best = m; b = q; } }
        yaw = b.z; return b;
    }

    /// 停着的汽车和一排排电瓶车，也会挡路。kind 10 汽车，11 电瓶车
    public readonly List<House> parked = new List<House>();
    void Parked()
    {
        var rng = Dice(0, 0);
        bool Fits(Vector2 c, float yaw, float w, float d, float gap, bool wall) { float cs = Mathf.Cos(yaw), sn = Mathf.Sin(yaw); for (float v = -d / 2 - gap; v <= d / 2 + gap; v += 0.7f) for (float u = -w / 2 - gap; u <= w / 2 + gap; u += 0.7f) { int k = Index(c + new Vector2(u * cs - v * sn, u * sn + v * cs)); if (k < 0 || cell[k] == 3 || cell[k] == 0 && !wall) return false; } return true; }
        void Put(Vector2 c, float yaw, float w, float d, int kind)
        {
            var h = new House { x = c.x, z = c.y, w = w, d = d, r = yaw, kind = kind, h = 1.4f, c = Mathf.Cos(yaw), s = Mathf.Sin(yaw) }; parked.Add(h); float R = d / 2 + w / 2 + 2; for (int i = Key(c.x - R); i <= Key(c.x + R); i++) for (int j = Key(c.y - R); j <= Key(c.y + R); j++) { int k = i * 1000 + j; if (!bucket.TryGetValue(k, out var l)) bucket[k] = l = new List<House>(); l.Add(h); }
            for (float z = -R; z <= R; z++) for (float x = -R; x <= R; x++) { int k = Index(c + new Vector2(x, z)); if (k < 0 || cell[k] == 0) continue; float q = Wall(Pos(k), 1.5f); if (q < 0.6f) cell[k] = 0; else if (q < 1.5f && cell[k] == 2) cell[k] = 1; }
        }
        foreach (var s in shops.Where(s => s.street && !s.open && (s.at - pile).magnitude > s.width / 2 + 3)) { rng = Dice(s.wall.x, s.wall.y); var c = s.wall + s.n * 1.15f; float yaw = Mathf.Atan2(s.n.x, -s.n.y) + Mathf.PI; if (rng.NextDouble() < 0.75 && Free(s.wall + s.n * 3.2f) && Free(s.wall + s.n * 4) && !shops.Any(o => o.open && (o.at - c).magnitude < s.width / 2 + 1.2f) && !doors.Any(o => (o.at - c).magnitude < 4)) Put(c, yaw, s.width - 0.6f, 1.7f, 11); }
        // 按绝对位置每 16 米一格，格里固定那几个候选车位
        const int G = 16; int n = 0; for (int gz = Mathf.CeilToInt((GZ0 + org.y) / G); (gz + 1) * G < GZ0 + GH + org.y; gz++) for (int gx = Mathf.CeilToInt((GX0 + org.x) / G); (gx + 1) * G < GX0 + GW + org.x; gx++) for (int k = 0; k < 4 && n < 80; k++)
        {
            if (k == 0) { rng = new System.Random(unchecked(gx * 73856093 ^ gz * 19349663)); if (rng.NextDouble() > 0.10) break; } var c = new Vector2((gx + (float)rng.NextDouble()) * G - org.x, (gz + (float)rng.NextDouble()) * G - org.y); if (!Free(c)) continue; float best = 1e9f; House near = null; foreach (var h in houses) { float q = (new Vector2(h.x, h.z) - c).sqrMagnitude; if (q < best) { best = q; near = h; } }
            if (near == null) break; float yaw = near.r + (rng.Next(2) == 0 ? 0 : Mathf.PI / 2); if (!Fits(c, yaw, 1.9f, 4.7f, 2.3f, false) || shops.Any(o => o.open && (o.at - c).magnitude < 7) || (pile - c).magnitude < 7 || doors.Any(o => (o.at - c).magnitude < 6)) continue; Put(c, yaw, 1.9f, 4.7f, 10); n++;
        }
    }

    /// 停着的车被开走，把它占的地方让出来
    public void Unpark(House h)
    {
        parked.Remove(h); foreach (var l in bucket.Values) l.Remove(h); var o = new Vector2(h.x, h.z); for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) { var p = o + new Vector2(i, j); int k = Index(p); if (k < 0 || cell[k] == 3 || Shore(k % GW, k / GW, 5)) continue; float d = Wall(Pos(k), 1.5f); if (d >= 0.6f) cell[k] = (byte)(d < 1.5f ? 1 : 2); }
    }
    /// 离某点最近的能走到的地方
    public Vector2 Near(Vector2 p) { if (Free(p)) return p; for (float r = 1; r < 60; r++) for (int a = 0; a < 24; a++) { var q = p + new Vector2(Mathf.Cos(a * 0.2618f), Mathf.Sin(a * 0.2618f)) * r; if (Free(q)) return q; } return p; }

    static int Key(float v) => Mathf.FloorToInt(v / 20) + 100;
    public static int Index(Vector2 p) { int i = Mathf.FloorToInt(p.x - GX0), j = Mathf.FloorToInt(p.y - GZ0); return i < 0 || j < 0 || i >= GW || j >= GH ? -1 : i + j * GW; }
    public static Vector2 Pos(int k) => new Vector2(GX0 + k % GW + 0.5f, GZ0 + k / GW + 0.5f);
    public bool Free(Vector2 p) { int k = Index(p); return k >= 0 && cell[k] > 0; }
    public static void Along(Road r, float step, Action<Vector2, Vector2, float> f) { float t = 0; for (int i = 1; i < r.p.Count; i++) { var d = r.p[i] - r.p[i - 1]; float L = d.magnitude; if (L < 0.01f) continue; d /= L; for (float q = 0; q < L; q += step) f(r.p[i - 1] + d * q, d, t + q); t += L; } }
    bool OnRoad(House h) { foreach (var r in roads) { bool dig = r.y != null && r.y.Min() < 0; if (r.over && !dig && h.h < 7) continue; float gap = r.over ? 0.8f : 2.2f; float R = (h.w + h.d) / 2 + r.half + 4; if (h.x < r.x0 - R || h.x > r.x1 + R || h.z < r.z0 - R || h.z > r.z1 + R) continue; bool hit = false; Along(r, 3, (p, d, t) => { if (hit || r.y != null && High(r, t) < Lid - 0.6f) return; var l = h.Local(p.x, p.y); if (Mathf.Abs(l.x) < h.w / 2 + r.half + gap && Mathf.Abs(l.y) < h.d / 2 + r.half + gap) hit = true; }); if (hit) return true; } return false; }
    public bool InWater(Vector2 p) { foreach (var w in water) { bool r = false; for (int i = 0, j = w.Length - 1; i < w.Length; j = i++) if ((w[i].y > p.y) != (w[j].y > p.y) && p.x < (w[j].x - w[i].x) * (p.y - w[i].y) / (w[j].y - w[i].y) + w[i].x) r = !r; if (r) return true; } return false; }

    /// 离最近的墙多远，超过 max 就返回 max；在楼里返回负数
    public float Wall(Vector2 p, float max, bool tall = false)
    {
        if (!bucket.TryGetValue(Key(p.x) * 1000 + Key(p.y), out var l)) return max;
        foreach (var h in l) { if (tall && h.h < 1.3f) continue; var q = h.Local(p.x, p.y); float a = Mathf.Abs(q.x) - h.w / 2, b = Mathf.Abs(q.y) - h.d / 2; float d = a > 0 && b > 0 ? Mathf.Sqrt(a * a + b * b) : Mathf.Max(a, b); if (d < max) max = d; }
        return max;
    }

    /// 圆形的人或车撞到楼就推出来，返回撞面的法线（没撞到为零）
    public Vector2 Push(ref Vector2 p, float r)
    {
        var n = Vector2.zero; float m = 1.5f; p.x = Mathf.Clamp(p.x, GX0 + m, GX0 + GW - m); p.y = Mathf.Clamp(p.y, GZ0 + m, GZ0 + GH - m);
        for (int pass = 0; pass < 3; pass++)
        {
            if (!bucket.TryGetValue(Key(p.x) * 1000 + Key(p.y), out var l)) return n; bool any = false;
            foreach (var h in l)
            {
                var q = h.Local(p.x, p.y); float a = Mathf.Abs(q.x) - h.w / 2, b = Mathf.Abs(q.y) - h.d / 2; if (a >= r || b >= r) continue; Vector2 o; float push;
                if (a > 0 && b > 0) { float d = Mathf.Sqrt(a * a + b * b); if (d >= r) continue; o = new Vector2(a / d * Mathf.Sign(q.x), b / d * Mathf.Sign(q.y)); push = r - d; }
                else if (a > b) { o = new Vector2(Mathf.Sign(q.x), 0); push = r - a; } else { o = new Vector2(0, Mathf.Sign(q.y)); push = r - b; }
                n = h.Dir(o.x, o.y); p += n * (push + 0.001f); any = true;
            }
            if (!any) break;
        }
        return n;
    }

    /// 树和灯柱：找路时绕开
    public void Block(Vector2 p, float r) { for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int k = Index(p + new Vector2(i, j)); if (k < 0 || cell[k] == 0) continue; float d = (Pos(k) - p).magnitude; if (d < r + 0.6f) cell[k] = 0; else if (d < r + 1.3f) cell[k] = 1; } }

    public bool Clear(Vector2 a, Vector2 b, bool road = false) { float L = (b - a).magnitude; for (float t = 0; t <= L; t += 0.5f) { int k = Index(Vector2.Lerp(a, b, t / Mathf.Max(L, 0.01f))); if (k < 0 || (road ? !drive[k] : cell[k] < 2)) return false; } return true; }

    /// 找路：马路最省力，贴墙最费力。找不到返回 null
    public List<Vector2> Path(Vector2 from, Vector2 to, bool road = false)
    {
        int s = Snap(from, road), g = Snap(to, road); if (s < 0 || g < 0) return null; var cost = new Dictionary<int, float> { [s] = 0 }; var back = new Dictionary<int, int>(); var heap = new Heap(); var end = Pos(g); heap.Push(s, 0); var done = new HashSet<int>();
        while (heap.Count > 0)
        {
            int k = heap.Pop(); if (!done.Add(k)) continue; if (k == g) break; float c0 = cost[k];
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dz == 0) continue; int q = k + dx + dz * GW; if (cell[q] == 0 || road && !drive[q] || dx != 0 && dz != 0 && (cell[k + dx] == 0 || cell[k + dz * GW] == 0)) continue;
                float c = c0 + (dx != 0 && dz != 0 ? 1.4142f : 1) * (cell[q] == 3 ? 1 : cell[q] == 2 ? 1.12f : 2.2f); if (cost.TryGetValue(q, out var old) && old <= c) continue;
                cost[q] = c; back[q] = k; heap.Push(q, c + (Pos(q) - end).magnitude);
            }
        }
        if (!done.Contains(g)) return null; var p = new List<Vector2> { to }; for (int k = g; k != s; k = back[k]) p.Add(Pos(k)); p.Add(from); p.Reverse();
        var o = new List<Vector2> { p[0] }; int at = 0; while (at < p.Count - 1) { int n = at + 1; for (int k = Mathf.Min(p.Count - 1, at + 45); k > at + 1; k -= 2) if (Clear(p[at], p[k], road)) { n = k; break; } o.Add(p[n]); at = n; }
        return o;
    }
    public static float Length(List<Vector2> p) { float L = 0; for (int i = 1; i < p.Count; i++) L += (p[i] - p[i - 1]).magnitude; return L; }
    int Snap(Vector2 p, bool road = false) { int b = -1; float bd = 1e9f; int R = road ? 14 : 4; for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) { int k = Index(p + new Vector2(i, j)); if (k >= 0 && (road ? drive[k] : cell[k] > 0)) { float d = (Pos(k) - p).sqrMagnitude; if (d < bd) { bd = d; b = k; } } } return b; }
    internal class Heap { readonly List<(float f, int k)> a = new List<(float, int)>(); public int Count => a.Count; public void Push(int k, float f) { a.Add((f, k)); int i = a.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (a[p].f <= a[i].f) break; (a[p], a[i]) = (a[i], a[p]); i = p; } } public int Pop() { int r = a[0].k; a[0] = a[a.Count - 1]; a.RemoveAt(a.Count - 1); int i = 0; while (true) { int l = 2 * i + 1; if (l >= a.Count) break; if (l + 1 < a.Count && a[l + 1].f < a[l].f) l++; if (a[i].f <= a[l].f) break; (a[i], a[l]) = (a[l], a[i]); i = l; } return r; } }

    void Places()
    {
        foreach (var h in houses)
        {
            if (h.kind == 9) continue; var rng = Dice(h.x, h.z); int f = rng.Next(99), o = rng.Next(99), lane = rng.Next(99);
            for (int side = 0; side < 4; side++)
            {
                var n = side < 2 ? h.Dir(side == 0 ? 1 : -1, 0) : h.Dir(0, side == 2 ? 1 : -1); float W = side < 2 ? h.d : h.w, D = side < 2 ? h.w : h.d; var m = new Vector2(h.x, h.z) + n * D / 2; var along = new Vector2(-n.y, n.x);
                if (Index(m + n * 2) < 0) continue; bool street = false; for (float q = 3; q < 13 && !street; q += 1) { int k = Index(m + n * q); if (k >= 0 && cell[k] == 3) street = true; if (k < 0 || cell[k] == 0) break; }
                int cnt = Mathf.FloorToInt((W - 0.8f) / 5.2f); bool one = !street && rng.NextDouble() < 0.10;
                if ((street || one) && cnt > 0 && h.h > 4.5f)
                {
                    float w = (W - 0.8f) / cnt; int pick = one ? rng.Next(cnt) : -1;
                    for (int k = 0; k < cnt; k++)
                    {
                        if (one && k != pick) continue; var c = m + along * ((k + 0.5f) * w - W / 2 + 0.4f); if (!Free(c + n * 1.5f) || !Free(c + n * 2.5f)) continue; double t = rng.NextDouble(); bool open = one || t < 0.72, food = open && rng.NextDouble() < 0.42;
                        shops.Add(new Shop { wall = c, at = c + n * 1.5f, n = n, width = w - 0.35f, street = street, open = open, food = food, seed = (float)rng.NextDouble(), kind = rng.Next(4), name = food ? Food[f++ % Food.Length] : Other[o++ % Other.Length] });
                    }
                }
                else if (!street && h.h < 26 && W > 5 && rng.NextDouble() < 0.6 && Free(m + n * 1.3f) && Free(m + n * 2)) { doors.Add(new Door { wall = m, at = m + n * 1.4f, n = n, addr = $"{Lanes[lane++ % Lanes.Length]} {rng.Next(1, 60)} 号" }); }
            }
        }
    }
}
