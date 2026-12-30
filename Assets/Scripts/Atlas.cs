using System;
using System.Collections.Generic;
using UnityEngine;

/// 整个上海的原始数据：15 万栋楼、9 万段路、河和公园。按任意中心切出一块交给 City
public partial class Atlas
{
    readonly short[] b; readonly Vector2[] node; readonly List<Vector2[]> water = new List<Vector2[]>(); public readonly List<Vector2[]> parks = new List<Vector2[]>(); readonly List<Rect> waterBox = new List<Rect>(), parkBox = new List<Rect>();
    class Edge { public int a, b; public byte cls, lanes, one, level; public Vector2[] p; public float len, x0, x1, z0, z1, ha, hb, ca = 10, cb = 10, fa, fb, sl = 0.055f; public bool up, down, span; public List<(float t, float h)> hop; public List<(bool end, float f, Edge o, bool oend, float d, float sl)> pair; }
    readonly Edge[] edges; public int Houses => b.Length / 6; public int Roads => edges.Length;
    // 这几座另外建模（Lujiazui.cs），地图数据里的同一栋不再重复搭。(东, 北, 半径)
    static readonly Vector3[] Marks = { new Vector3(1126, 633, 90), new Vector3(1690, -50, 48), new Vector3(1862, 66, 44), new Vector3(1706, 140, 44), new Vector3(1364, 344, 30), new Vector3(1272, 288, 30) };

    /// 高架和隧道的折角改成圆弧：每个拐点两边最多各让出 28 米，直路不动
    static Vector2[] Round(Vector2[] p)
    {
        if (p.Length < 3) return p; var o = new List<Vector2> { p[0] };
        for (int i = 1; i < p.Length - 1; i++)
        {
            Vector2 a = p[i - 1] - p[i], b = p[i + 1] - p[i]; float la = a.magnitude, lb = b.magnitude; if (la < 1 || lb < 1 || Vector2.Angle(-a, b) < 2) { o.Add(p[i]); continue; }
            float t = Mathf.Min(28, Mathf.Min(la, lb) * 0.48f); Vector2 s = p[i] + a / la * t, e = p[i] + b / lb * t; int n = Mathf.Clamp(Mathf.CeilToInt(Vector2.Angle(-a, b) / 5), 2, 8); for (int k = 0; k <= n; k++) { float u = k / (float)n; o.Add(Vector2.Lerp(Vector2.Lerp(s, p[i], u), Vector2.Lerp(p[i], e, u), u)); }
        }
        o.Add(p[p.Length - 1]); return o.ToArray();
    }
    public Atlas(byte[] d)
    {
        int o = 0; int I() { int v = BitConverter.ToInt32(d, o); o += 4; return v; } Vector2 P() { float x = I(); return new Vector2(x, I()); } Rect Box(Vector2[] p) { Vector2 a = p[0], c = p[0]; foreach (var q in p) { a = Vector2.Min(a, q); c = Vector2.Max(c, q); } return Rect.MinMaxRect(a.x, a.y, c.x, c.y); }
        int n = I(); b = new short[n * 6]; Buffer.BlockCopy(d, o, b, 0, n * 12); o += n * 12; node = new Vector2[I()]; for (int k = 0; k < node.Length; k++) node[k] = P();
        edges = new Edge[I()]; for (int k = 0; k < edges.Length; k++)
        {
            var e = edges[k] = new Edge { a = I(), b = I(), cls = d[o], lanes = d[o + 1], one = d[o + 2], level = d[o + 3] }; o += 4; int m = I(); e.p = new Vector2[m + 2]; e.p[0] = node[e.a]; for (int i = 1; i <= m; i++) e.p[i] = P(); e.p[m + 1] = node[e.b]; if (e.level > 0) e.p = Round(e.p);
            var r = Box(e.p); (e.x0, e.x1, e.z0, e.z1) = (r.xMin, r.xMax, r.yMin, r.yMax); for (int i = 1; i < e.p.Length; i++) e.len += (e.p[i] - e.p[i - 1]).magnitude;
        }
        for (int s = 0; s < 2; s++) { int m = I(); for (int k = 0; k < m; k++) { var p = new Vector2[I()]; for (int i = 0; i < p.Length; i++) p[i] = P(); if (s == 0) { water.Add(p); waterBox.Add(Box(p)); } else { parks.Add(p); parkBox.Add(Box(p)); } } }
        { var p = Port.River(); water.Add(p); waterBox.Add(Box(p)); }
        if (Stack && Parting && !Compute) Baked(); Lift(); if (Compute) { Part(); foreach (var e in edges) e.hop = null; Spans.Clear(); Lift(); } Bore();
    }

    /// 桥面多高：接地的一头是 0，按坡度往上爬。爬不到 4 米的就是小河上的平桥，当地面路用
    /// 跨大江的桥：连着 250 米以上都在水面上
    public readonly List<(Vector2 at, float wet, int cls)> Spans = new List<(Vector2, float, int)>();
    bool Over(Edge e)
    {
        if (e.level != 1 || e.cls > 3 || e.len < 250) return false; float run = 0, best = 0; for (int i = 1; i < e.p.Length; i++) { var d = e.p[i] - e.p[i - 1]; float L = d.magnitude; for (float t = 0; t < L; t += 15) { var q = e.p[i - 1] + d * (t / L); bool wet = false; for (int k = 0; k < water.Count && !wet; k++) if (waterBox[k].Contains(q)) { var w = water[k]; for (int m = 0, n = w.Length - 1; m < w.Length; n = m++) if (w[m].y > q.y != w[n].y > q.y && q.x < (w[n].x - w[m].x) * (q.y - w[m].y) / (w[n].y - w[m].y) + w[m].x) wet = !wet; } run = wet ? run + Mathf.Min(15, L - t) : 0; best = Mathf.Max(best, run); } } if (best < 250) return false; Spans.Add((e.p[e.p.Length / 2], best, e.cls)); return true;
    }
    static float Top(Edge e, float t) { if (e.span) return Tall; float y = Mathf.Max(10, Mathf.Max(e.ca - t * 0.055f, e.cb - (e.len - t) * 0.055f)); if (e.hop != null) foreach (var q in e.hop) y = Mathf.Max(y, q.h - Mathf.Max(0, Mathf.Abs(t - q.t) - Flat) * 0.055f); return y; } const float Flat = 14; const float Tall = 46;
    static float Rise(Edge e, float t) => Mathf.Min(Top(e, t), Mathf.Min(e.ha + Mathf.Max(0, t - e.fa) * e.sl, e.hb + Mathf.Max(0, e.len - t - e.fb) * e.sl));
    void Lift()
    {
        const float High = 10, Slope = 0.055f; var h = new float[node.Length]; var ground = new bool[node.Length]; var touch = new Dictionary<int, List<Edge>>(); void T(int k, Edge e) { if (!touch.TryGetValue(k, out var l)) touch[k] = l = new List<Edge>(); l.Add(e); }
        foreach (var e in edges) if (e.level == 1) { T(e.a, e); T(e.b, e); } else ground[e.a] = ground[e.b] = true;
        var cap = new Dictionary<int, float>(); foreach (int k in touch.Keys) cap[k] = High; var up = new Queue<int>(); foreach (var e in edges) if (e.span = Over(e)) { cap[e.a] = cap[e.b] = Tall; up.Enqueue(e.a); up.Enqueue(e.b); }
        while (up.Count > 0) { int k = up.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = cap[k] - e.len * Slope; if (v > cap[o] + 0.001f) { cap[o] = v; up.Enqueue(o); } } }
        List<(Edge a, Edge b, float s, float t, bool north)> cross = null;
        for (int pass = 0; ; pass++)
        {
        var q = new Queue<int>(); foreach (var kv in touch) { int k = kv.Key; h[k] = ground[k] || kv.Value.Count < 2 ? 0 : cap[k]; if (h[k] == 0) q.Enqueue(k); }
        while (q.Count > 0) { int k = q.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = h[k] + Mathf.Max(0, e.len - (e.a == k ? e.fa : e.fb)) * e.sl; if (v < h[o] - 0.001f) { h[o] = v; q.Enqueue(o); } } }
        foreach (var e in edges) if (e.level == 1) { e.ha = h[e.a]; e.hb = h[e.b]; e.ca = cap[e.a]; e.cb = cap[e.b]; }
        // 立交：两条高架交叉的地方，把其中一条抬高一层，坡度照旧，一直顺到前后路段
        if (!Stack || pass >= 8) break; cross ??= Crossings(); int more = 0;
        foreach (var x in cross)
        {
            float ya = Rise(x.a, x.s), yb = Rise(x.b, x.t); if (Mathf.Abs(ya - yb) >= Gap || Mathf.Min(ya, yb) < 0.5f) continue; bool first = Mathf.Abs(ya - yb) > 1 ? ya > yb : x.north;
            bool Try(Edge e, float t, float low) { float want = low + Gap + 0.3f; if (want > 32 || Top(e, t) >= want - 0.01f || Mathf.Min(h[e.a] + Mathf.Max(0, t - e.fa) * e.sl + (ground[e.a] ? 0 : 99), h[e.b] + Mathf.Max(0, e.len - t - e.fb) * e.sl + (ground[e.b] ? 0 : 99)) < want) return false; (e.hop ??= new List<(float, float)>()).Add((t, want)); foreach (var (k, d) in new[] { (e.a, t), (e.b, e.len - t) }) { float v = want - Mathf.Max(0, d - Flat) * Slope; if (v > cap[k]) { cap[k] = v; up.Enqueue(k); } } return true; }
            if (first ? Try(x.a, x.s, yb) || Try(x.b, x.t, ya) : Try(x.b, x.t, ya) || Try(x.a, x.s, yb)) more++;
        }
        if (more == 0) break; while (up.Count > 0) { int k = up.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = cap[k] - e.len * Slope; if (v > cap[o] + 0.001f) { cap[o] = v; up.Enqueue(o); } } }
        }
        Dig(); foreach (var e in edges) if (e.level == 1) { e.ha = h[e.a]; e.hb = h[e.b]; e.ca = cap[e.a]; e.cb = cap[e.b]; } foreach (var e in edges) e.up = e.level == 1 && (Mathf.Max(h[e.a], h[e.b]) > 4 || Mathf.Min(High, (h[e.a] + h[e.b] + (e.len - e.fa - e.fb) * e.sl) / 2) > 4);
        // 一头连着抬起来的桥，自己也得跟着抬，不然接口处会差一截
        for (bool more = true; more;) { more = false; foreach (var e in edges) { if (e.level != 1 || e.up) continue; foreach (int k in new[] { e.a, e.b }) if (h[k] > 0.3f && touch[k].Exists(o => o.up)) { e.up = more = true; break; } } }
    }

    /// 关掉就是老样子（所有高架同一个高度），只给测试对比用
    public static bool Stack = true, Parting = true, Compute; const float Gap = 6.4f;
    /// 全市高架互相交叉的地方（共用路口的不算，那是汇入）
    List<(Edge, Edge, float, float, bool)> Crossings(int level = 1)
    {
        var o = new List<(Edge, Edge, float, float, bool)>(); var grid = new Dictionary<long, List<(Edge e, int i, float at)>>(); long Key(int x, int z) => x * 100003L + z;
        foreach (var e in edges)
        {
            if (e.level != level || (level == 1 ? Rise(e, e.len / 2) < 2 : Mathf.Min(e.ha, e.hb) + e.len / 2 * Fall < 2)) continue; float at = 0; for (int i = 1; i < e.p.Length; i++) { Vector2 a = e.p[i - 1], b = e.p[i]; var s = (e, i, at); at += (b - a).magnitude; int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / 80), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / 80), z0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) / 80), z1 = Mathf.FloorToInt(Mathf.Max(a.y, b.y) / 80); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { if (!grid.TryGetValue(Key(x, z), out var l)) grid[Key(x, z)] = l = new List<(Edge, int, float)>(); l.Add(s); } }
        }
        var seen = new HashSet<(Edge, int, Edge, int)>();
        foreach (var l in grid.Values) for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
        {
            var (e, ei, ea) = l[i]; var (f, fi, fa) = l[j]; if (e == f || e.a == f.a || e.a == f.b || e.b == f.a || e.b == f.b) continue; Vector2 a = e.p[ei - 1], d = e.p[ei] - a, c = f.p[fi - 1], g = f.p[fi] - c; float x = d.x * g.y - d.y * g.x; if (Mathf.Abs(x) < 0.12f * d.magnitude * g.magnitude || x == 0) continue; var q = c - a; float t = (q.x * g.y - q.y * g.x) / x, u = (q.x * d.y - q.y * d.x) / x; if (t < 0 || t > 1 || u < 0 || u > 1 || !seen.Add((e, ei, f, fi))) continue;
            o.Add((e, f, ea + t * d.magnitude, fa + u * g.magnitude, Mathf.Abs(d.y) * g.magnitude > Mathf.Abs(g.y) * d.magnitude));
        }
        return o;
    }

    /// 全市体检：每个高架交叉点上下差多少。返回总数、差不到 5.2 米的，以及它们的位置
    public (int all, List<(Vector2 at, float ya, float yb)> bad) Check(int level = 1)
    {
        var bad = new List<(Vector2, float, float)>(); int n = 0; Vector2 P(Edge e, float t) { for (int i = 1; i < e.p.Length; i++) { float L = (e.p[i] - e.p[i - 1]).magnitude; if (t <= L || i == e.p.Length - 1) return Vector2.Lerp(e.p[i - 1], e.p[i], L < 0.01f ? 0 : t / L); t -= L; } return e.p[0]; }
        foreach (var (a, b, s, t, _) in Crossings(level)) { if (level == 1 ? !a.up || !b.up : !a.down || !b.down) continue; float ya = level == 1 ? Rise(a, s) : Sink(a, s), yb = level == 1 ? Rise(b, t) : Sink(b, t); if (Mathf.Min(ya, yb) < 0.5f) continue; n++; if (Mathf.Abs(ya - yb) < 5.2f) bad.Add((P(a, s), ya, yb)); } return (n, bad);
    }

    /// 隧道往下钻多深。钻不到 5 米的短通道当地面路
    const float Deep = 9, Fall = 0.09f;
    /// 岔口：两条隧道左右还没分开的那一段，一样高（取深的），分开以后再各走各的
    static float Sink(Edge e, float t)
    {
        float y = Raw(e, t); if (e.pair == null) return y;
        foreach (var q in e.pair) { float u = q.end ? e.len - t : t; y = Mathf.Max(y, u <= q.f ? Raw(q.o, q.oend ? q.o.len - u : u) : q.d - (u - q.f) * q.sl); } return y;
    }
    void Forks(Dictionary<int, List<Edge>> touch)
    {
        foreach (var kv in touch) for (int i = 0; i < kv.Value.Count; i++) for (int j = i + 1; j < kv.Value.Count; j++)
        {
            Edge a = kv.Value[i], b = kv.Value[j]; if (a == b || !a.down || !b.down || a.a == a.b || b.a == b.b) continue; bool ea = a.b == kv.Key, eb = b.b == kv.Key; Vector2 O(Edge e, bool end, float u) => Spot(e, end ? e.len - u : u);
            var n = node[kv.Key]; float lim = Mathf.Min(120, Mathf.Min(a.len, b.len) * 0.9f), s0 = Mathf.Min(8, lim); if (Vector2.Dot((O(a, ea, s0) - n).normalized, (O(b, eb, s0) - n).normalized) < 0.2f) continue;
            float f = 0; for (float u = 0; u <= lim; u += 2) if ((O(a, ea, u) - O(b, eb, u)).magnitude < Half(a) + Half(b) + 0.8f) f = u + 2; f = Mathf.Min(f, lim);   // 有的分开后又贴回来，按最后一次分开算
            for (; f >= 4; f -= 2)
            {
                float d = Mathf.Max(Raw(a, ea ? a.len - f : f), Raw(b, eb ? b.len - f : f)); float S(Edge e, bool end) => Mathf.Max(0.1f, (d - Raw(e, end ? 0 : e.len)) / Mathf.Max(0.5f, e.len - f)); float sa = S(a, ea), sb = S(b, eb); if (Mathf.Max(sa, sb) > 0.19f) continue;
                (a.pair ??= new List<(bool, float, Edge, bool, float, float)>()).Add((ea, f, b, eb, d, sa)); (b.pair ??= new List<(bool, float, Edge, bool, float, float)>()).Add((eb, f, a, ea, d, sb)); break;
            }
        }
    }
    static Vector2 Spot(Edge e, float t) { for (int i = 1; i < e.p.Length; i++) { float L = (e.p[i] - e.p[i - 1]).magnitude; if (t <= L || i == e.p.Length - 1) return Vector2.Lerp(e.p[i - 1], e.p[i], L < 0.01f ? 0 : t / L); t -= L; } return e.p[0]; }
    static float Raw(Edge e, float t) { float y = Mathf.Max(Deep, Mathf.Max(e.ca - t * Fall, e.cb - (e.len - t) * Fall)); if (e.hop != null) foreach (var q in e.hop) y = Mathf.Max(y, q.h - Mathf.Max(0, Mathf.Abs(t - q.t) - Flat) * Fall); return Mathf.Min(y, Mathf.Min(e.ha + t * Fall, e.hb + (e.len - t) * Fall)); }
    void Dig()
    {
        foreach (var e in edges) e.pair = null;
        var h = new float[node.Length]; var ground = new bool[node.Length]; var touch = new Dictionary<int, List<Edge>>(); void T(int k, Edge e) { if (!touch.TryGetValue(k, out var l)) touch[k] = l = new List<Edge>(); l.Add(e); } foreach (var e in edges) if (e.level == 2) { T(e.a, e); T(e.b, e); } else ground[e.a] = ground[e.b] = true;
        var cap = new Dictionary<int, float>(); foreach (int k in touch.Keys) cap[k] = Deep; List<(Edge a, Edge b, float s, float t, bool north)> cross = null;
        for (int pass = 0; ; pass++)
        {
            var q = new Queue<int>(); foreach (var kv in touch) { int k = kv.Key; h[k] = ground[k] || kv.Value.Count < 2 ? 0 : cap[k]; if (h[k] == 0) q.Enqueue(k); } while (q.Count > 0) { int k = q.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = h[k] + e.len * Fall; if (v < h[o] - 0.001f) { h[o] = v; q.Enqueue(o); } } }
            foreach (var e in edges) if (e.level == 2) { e.ha = h[e.a]; e.hb = h[e.b]; e.ca = cap[e.a]; e.cb = cap[e.b]; }
            // 两条隧道交叉：其中一条再往下挖一层
            if (!Stack || pass >= 8) break; cross ??= Crossings(2); int more = 0; var down = new Queue<int>();
            foreach (var x in cross)
            {
                float ya = Sink(x.a, x.s), yb = Sink(x.b, x.t); if (Mathf.Abs(ya - yb) >= Gap || Mathf.Min(ya, yb) < 0.5f) continue; bool first = Mathf.Abs(ya - yb) > 1 ? ya > yb : x.north;
                bool Try(Edge e, float t, float other) { float want = other + Gap + 0.3f; if (want > 30 || Mathf.Min(e.ha + t * Fall + (ground[e.a] ? 0 : 99), e.hb + (e.len - t) * Fall + (ground[e.b] ? 0 : 99)) < want || e.hop != null && e.hop.Exists(o => Mathf.Abs(o.t - t) < 1 && o.h >= want - 0.01f)) return false; (e.hop ??= new List<(float, float)>()).Add((t, want)); foreach (var (k, d) in new[] { (e.a, t), (e.b, e.len - t) }) { float v = want - Mathf.Max(0, d - Flat) * Fall; if (v > cap[k]) { cap[k] = v; down.Enqueue(k); } } return true; }
                if (first ? Try(x.a, x.s, yb) || Try(x.b, x.t, ya) : Try(x.b, x.t, ya) || Try(x.a, x.s, yb)) more++;
            }
            if (more == 0) break; while (down.Count > 0) { int k = down.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = cap[k] - e.len * Fall; if (v > cap[o] + 0.001f) { cap[o] = v; down.Enqueue(o); } } }
        }
        // 一整串隧道里只要有一段够深，整串都按隧道算，免得半路断开
        var seen = new HashSet<Edge>(); foreach (var e0 in edges) { if (e0.level != 2 || !seen.Add(e0)) continue; var set = new List<Edge> { e0 }; bool deep = false; for (int i = 0; i < set.Count; i++) { var e = set[i]; e.ha = h[e.a]; e.hb = h[e.b]; deep |= Mathf.Min(Deep, (e.ha + e.hb + e.len * Fall) / 2) > 5.6f; foreach (int k in new[] { e.a, e.b }) if (!ground[k]) foreach (var o in touch[k]) if (seen.Add(o)) set.Add(o); } foreach (var e in set) e.down = deep; }
        Forks(touch);
    }

    // ───── 给地图和导航用 ─────
    public List<Vector2[]> Water => water; public void EachHouse(Action<Vector2, float, float, float> f) { for (int i = 0; i < b.Length; i += 6) f(new Vector2(b[i] * 2f - 930, -620 - b[i + 1] * 2f), b[i + 2] / 2f, b[i + 3] / 2f, -b[i + 4] / 1e4f); } public void EachRoad(Action<Vector2[], int, int, bool, int> f) { foreach (var e in edges) f(e.p, e.cls, e.lanes, e.one == 1, e.level); }
    int[] first, link; static readonly float[] Pace = { 20, 17, 13, 10.5f, 8, 6 };
    void Net() { var n = new int[node.Length + 1]; foreach (var e in edges) { n[e.a + 1]++; if (e.one == 0) n[e.b + 1]++; } for (int k = 1; k < n.Length; k++) n[k] += n[k - 1]; var l = new int[n[node.Length]]; var at = (int[])n.Clone(); for (int k = 0; k < edges.Length; k++) { l[at[edges[k].a]++] = k; if (edges[k].one == 0) l[at[edges[k].b]++] = ~k; } link = l; first = n; }
    /// 全市开车导航：走真实路网、高架和隧道，靠右行驶。坐标是绝对的，找不到返回 null
    public List<Vector2> Route(Vector2 from, Vector2 to)
    {
        lock (node) if (first == null) Net(); const int N = 10; List<(float d, int k)> Close(Vector2 p) { var l = new List<(float d, int k)>(); foreach (var e in edges) { if (e.level != 0 || e.x0 > p.x + 900 || e.x1 < p.x - 900 || e.z0 > p.y + 900 || e.z1 < p.y - 900) continue; l.Add(((node[e.a] - p).magnitude, e.a)); l.Add(((node[e.b] - p).magnitude, e.b)); } l.Sort(); var o = new List<(float, int)>(); int was = -1; foreach (var q in l) { if (q.k == was) continue; was = q.k; o.Add(q); if (o.Count >= N) break; } return o; }
        var cost = new Dictionary<int, float>(); var back = new Dictionary<int, int>(); var heap = new City.Heap(); var end = new Dictionary<int, float>(); foreach (var q in Close(to)) end[q.k] = q.d / 5; foreach (var q in Close(from)) { cost[q.k] = q.d / 5; heap.Push(q.k, q.d / 5 + (node[q.k] - to).magnitude / 20); } var done = new HashSet<int>(); int goal = -1; float best = 1e9f;
        while (heap.Count > 0)
        {
            int k = heap.Pop(); if (!done.Add(k)) continue; float c0 = cost[k]; if (c0 + (node[k] - to).magnitude / 20 >= best) break; if (end.TryGetValue(k, out var tail) && c0 + tail < best) { best = c0 + tail; goal = k; }
            for (int i = first[k]; i < first[k + 1]; i++) { int x = link[i]; var e = edges[x < 0 ? ~x : x]; int o = x < 0 ? e.a : e.b; float c = c0 + e.len / Pace[Mathf.Min((int)e.cls, 5)] + 1.2f; if (cost.TryGetValue(o, out var old) && old <= c) continue; cost[o] = c; back[o] = x; heap.Push(o, c + (node[o] - to).magnitude / 20); }
        }
        if (goal < 0) return null; var way = new List<int>(); for (int k = goal; back.TryGetValue(k, out int x);) { way.Add(x); var e = edges[x < 0 ? ~x : x]; k = x < 0 ? e.b : e.a; if (way.Count > 20000) return null; } way.Reverse(); var r = new List<Vector2> { from };
        foreach (int x in way) { var e = edges[x < 0 ? ~x : x]; int m = e.p.Length; float side = e.one == 1 ? 0 : e.lanes < 2 ? 1.8f : e.lanes * 1.68f; Vector2 P(int i) => e.p[x < 0 ? m - 1 - i : i]; for (int i = 0; i < m; i++) { var d = (i > 0 ? (P(i) - P(i - 1)).normalized : Vector2.zero) + (i < m - 1 ? (P(i + 1) - P(i)).normalized : Vector2.zero); d.Normalize(); var p = P(i) + new Vector2(d.y, -d.x) * side; if ((p - r[r.Count - 1]).sqrMagnitude > 4) r.Add(p); } } r.Add(to); return r;
    }

    /// 以 o 为原点切一块，坐标都换算成相对 o
    public Block Cut(Vector2 o)
    {
        List<Row> near = new List<Row>(), far = new List<Row>(), wet = new List<Row>(); var roads = new List<RoadRow>();
        bool port = Port.Near(o); if (port) foreach (var q in Port.Solid) { var m = Port.Out((q[0] + q[2]) / 2, (q[1] + q[3]) / 2) - o; if (m.x > -600 && m.x < 630 && m.y > -430 && m.y < 540) near.Add(new Row { v = new[] { m.x, m.y, q[2] - q[0], q[3] - q[1], Port.R, 20, 9 } }); }
        for (int i = 0; i < b.Length; i += 6)
        {
            float x = b[i] * 2f - 930 - o.x, z = -620 - b[i + 1] * 2f - o.y; if (x < -4500 || x > 4500 || z < -4500 || z > 4500) continue; float h = (b[i + 5] >> 2) / 10f; bool close = x > -600 && x < 630 && z > -430 && z < 540; if (!close && h <= 45 && !(h > 5 && x > -1150 && x < 1180 && z > -1000 && z < 1100)) continue;
            bool mark = false; foreach (var m in Marks) mark |= (new Vector2(x + o.x - m.x, z + o.y - m.y)).sqrMagnitude < m.z * m.z; if (mark || port && Port.Covers(x + o.x, z + o.y) || Landmark.Covers(x + o.x, z + o.y, b[i + 5] & 3)) continue;
            (close ? near : far).Add(new Row { v = new[] { x, z, b[i + 2] / 2f, b[i + 3] / 2f, -b[i + 4] / 1e4f, h, port && (b[i + 5] & 3) != 3 && Port.Estate(new Vector2(x + o.x, z + o.y)) ? 1 : b[i + 5] & 3 } });
        }
        foreach (var q in Landmark.Bund) { float x = q.x - o.x, z = q.z - o.y; if (x < -4500 || x > 4500 || z < -4500 || z > 4500) continue; (x > -600 && x < 630 && z > -430 && z < 540 ? near : far).Add(new Row { v = new[] { x, z, q.w, q.d, q.r, q.h, 8 } }); }
        foreach (var m in Marks) { float x = m.x - o.x, z = m.y - o.y, s = m.z > 80 ? 56 : m.z > 46 ? 72 : m.z > 40 ? 56 : 46; if (x > -600 && x < 630 && z > -430 && z < 540) near.Add(new Row { v = new[] { x, z, s, s, 0, 400, 9 } }); }
        foreach (var e in edges)
        {
            if (e.x1 < o.x - 700 || e.x0 > o.x + 730 || e.z1 < o.y - 530 || e.z0 > o.y + 640 || port && e.cls >= 4 && e.level == 0 && Port.Inner(e.p)) continue; var l = new List<float>(); bool lift = e.up || e.down; List<float> hs = lift ? new List<float>() : null; float at = 0; void Put(Vector2 q, float t) { l.Add(q.x - o.x); l.Add(q.y - o.y); hs?.Add(e.down ? -Sink(e, t) : Rise(e, t)); }
            Put(e.p[0], 0); for (int i = 1; i < e.p.Length; i++) { float L = (e.p[i] - e.p[i - 1]).magnitude; int n = lift ? Mathf.Max(1, Mathf.CeilToInt(L / 12)) : 1; for (int k = 1; k <= n; k++) Put(Vector2.Lerp(e.p[i - 1], e.p[i], k / (float)n), at + L * k / n); at += L; } var p = l.ToArray();
            roads.Add(new RoadRow { a = e.a, b = e.b, c = e.cls, lanes = e.lanes, one = e.one, over = lift ? 1 : 0, flat = e.level == 1 && !e.up ? 1 : 0, p = p, h = hs?.ToArray() });
        }
        for (int k = 0; k < water.Count; k++) { var r = waterBox[k]; if (r.xMax < o.x - 900 || r.xMin > o.x + 900 || r.yMax < o.y - 900 || r.yMin > o.y + 900) continue; var q = water[k]; var v = new float[q.Length * 2]; for (int i = 0; i < q.Length; i++) { v[2 * i] = q[i].x - o.x; v[2 * i + 1] = q[i].y - o.y; } wet.Add(new Row { v = v }); }
        var lawn = new List<Row>(); for (int k = 0; k < parks.Count; k++) { var r = parkBox[k]; if (r.xMax < o.x - 500 || r.xMin > o.x + 520 || r.yMax < o.y - 450 || r.yMin > o.y + 490) continue; var q = parks[k]; var v = new float[q.Length * 2]; for (int i = 0; i < q.Length; i++) { v[2 * i] = q[i].x - o.x; v[2 * i + 1] = q[i].y - o.y; } lawn.Add(new Row { v = v }); }
        return new Block { park = lawn.ToArray(), near = near.ToArray(), far = far.ToArray(), water = wet.ToArray(), roads = roads.ToArray(), any = true, org = o };
    }
}
