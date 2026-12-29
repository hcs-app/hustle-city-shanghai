using System;
using System.Collections.Generic;
using UnityEngine;

/// 整个上海的原始数据：15 万栋楼、9 万段路、河和公园。按任意中心切出一块交给 City
public class Atlas
{
    readonly short[] b; readonly Vector2[] node; readonly List<Vector2[]> water = new List<Vector2[]>(); public readonly List<Vector2[]> parks = new List<Vector2[]>(); readonly List<Rect> waterBox = new List<Rect>(), parkBox = new List<Rect>();
    class Edge { public int a, b; public byte cls, lanes, one, level; public Vector2[] p; public float len, x0, x1, z0, z1, ha, hb, ca = 10, cb = 10; public bool up, down, span; }
    readonly Edge[] edges; public int Houses => b.Length / 6; public int Roads => edges.Length;
    // 东方明珠、上海中心、环球、金茂另外建模，(东, 北, 半径)
    static readonly Vector3[] Marks = { new Vector3(1126, 633, 90), new Vector3(1716, -265, 70), new Vector3(1849, -143, 60), new Vector3(1697, -66, 60) };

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
        Lift();
    }

    /// 桥面多高：接地的一头是 0，按坡度往上爬。爬不到 4 米的就是小河上的平桥，当地面路用
    /// 跨大江的桥：连着 250 米以上都在水面上
    public readonly List<(Vector2 at, float wet, int cls)> Spans = new List<(Vector2, float, int)>();
    bool Over(Edge e)
    {
        if (e.level != 1 || e.cls > 3 || e.len < 250) return false; float run = 0, best = 0; for (int i = 1; i < e.p.Length; i++) { var d = e.p[i] - e.p[i - 1]; float L = d.magnitude; for (float t = 0; t < L; t += 15) { var q = e.p[i - 1] + d * (t / L); bool wet = false; for (int k = 0; k < water.Count && !wet; k++) if (waterBox[k].Contains(q)) { var w = water[k]; for (int m = 0, n = w.Length - 1; m < w.Length; n = m++) if (w[m].y > q.y != w[n].y > q.y && q.x < (w[n].x - w[m].x) * (q.y - w[m].y) / (w[n].y - w[m].y) + w[m].x) wet = !wet; } run = wet ? run + Mathf.Min(15, L - t) : 0; best = Mathf.Max(best, run); } } if (best < 250) return false; Spans.Add((e.p[e.p.Length / 2], best, e.cls)); return true;
    }
    static float Top(Edge e, float t) => e.span ? Tall : Mathf.Max(10, Mathf.Max(e.ca - t * 0.055f, e.cb - (e.len - t) * 0.055f)); const float Tall = 46;
    static float Rise(Edge e, float t) => Mathf.Min(Top(e, t), Mathf.Min(e.ha + t * 0.055f, e.hb + (e.len - t) * 0.055f));
    void Lift()
    {
        const float High = 10, Slope = 0.055f; var h = new float[node.Length]; var ground = new bool[node.Length]; var touch = new Dictionary<int, List<Edge>>(); void T(int k, Edge e) { if (!touch.TryGetValue(k, out var l)) touch[k] = l = new List<Edge>(); l.Add(e); }
        foreach (var e in edges) if (e.level == 1) { T(e.a, e); T(e.b, e); } else ground[e.a] = ground[e.b] = true;
        var cap = new Dictionary<int, float>(); foreach (int k in touch.Keys) cap[k] = High; var up = new Queue<int>(); foreach (var e in edges) if (e.span = Over(e)) { cap[e.a] = cap[e.b] = Tall; up.Enqueue(e.a); up.Enqueue(e.b); }
        while (up.Count > 0) { int k = up.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = cap[k] - e.len * Slope; if (v > cap[o] + 0.001f) { cap[o] = v; up.Enqueue(o); } } }
        var q = new Queue<int>(); foreach (var kv in touch) { int k = kv.Key; h[k] = ground[k] || kv.Value.Count < 2 ? 0 : cap[k]; if (h[k] == 0) q.Enqueue(k); }
        while (q.Count > 0) { int k = q.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = h[k] + e.len * Slope; if (v < h[o] - 0.001f) { h[o] = v; q.Enqueue(o); } } }
        Dig(); foreach (var e in edges) if (e.level == 1) { e.ha = h[e.a]; e.hb = h[e.b]; e.ca = cap[e.a]; e.cb = cap[e.b]; } foreach (var e in edges) e.up = e.level == 1 && (Mathf.Max(h[e.a], h[e.b]) > 4 || Mathf.Min(High, (h[e.a] + h[e.b] + e.len * Slope) / 2) > 4);
    }

    /// 隧道往下钻多深。钻不到 5 米的短通道当地面路
    const float Deep = 9, Fall = 0.09f;
    void Dig()
    {
        var h = new float[node.Length]; var ground = new bool[node.Length]; var touch = new Dictionary<int, List<Edge>>(); void T(int k, Edge e) { if (!touch.TryGetValue(k, out var l)) touch[k] = l = new List<Edge>(); l.Add(e); } foreach (var e in edges) if (e.level == 2) { T(e.a, e); T(e.b, e); } else ground[e.a] = ground[e.b] = true;
        var q = new Queue<int>(); foreach (var kv in touch) { int k = kv.Key; h[k] = ground[k] || kv.Value.Count < 2 ? 0 : Deep; if (h[k] == 0) q.Enqueue(k); } while (q.Count > 0) { int k = q.Dequeue(); foreach (var e in touch[k]) { int o = e.a == k ? e.b : e.a; float v = h[k] + e.len * Fall; if (v < h[o] - 0.001f) { h[o] = v; q.Enqueue(o); } } }
        // 一整串隧道里只要有一段够深，整串都按隧道算，免得半路断开
        var seen = new HashSet<Edge>(); foreach (var e0 in edges) { if (e0.level != 2 || !seen.Add(e0)) continue; var set = new List<Edge> { e0 }; bool deep = false; for (int i = 0; i < set.Count; i++) { var e = set[i]; e.ha = h[e.a]; e.hb = h[e.b]; deep |= Mathf.Min(Deep, (e.ha + e.hb + e.len * Fall) / 2) > 5.6f; foreach (int k in new[] { e.a, e.b }) if (!ground[k]) foreach (var o in touch[k]) if (seen.Add(o)) set.Add(o); } foreach (var e in set) e.down = deep; }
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
        for (int i = 0; i < b.Length; i += 6)
        {
            float x = b[i] * 2f - 930 - o.x, z = -620 - b[i + 1] * 2f - o.y; if (x < -4500 || x > 4500 || z < -4500 || z > 4500) continue; float h = (b[i + 5] >> 2) / 10f; bool close = x > -600 && x < 630 && z > -430 && z < 540; if (!close && h <= 45) continue;
            bool mark = false; foreach (var m in Marks) mark |= (new Vector2(x + o.x - m.x, z + o.y - m.y)).sqrMagnitude < m.z * m.z; if (mark) continue;
            (close ? near : far).Add(new Row { v = new[] { x, z, b[i + 2] / 2f, b[i + 3] / 2f, -b[i + 4] / 1e4f, h, b[i + 5] & 3 } });
        }
        foreach (var m in Marks) { float x = m.x - o.x, z = m.y - o.y, s = m.z > 80 ? 30 : 54; if (x > -600 && x < 630 && z > -430 && z < 540) near.Add(new Row { v = new[] { x, z, s, s, 0, 400, 9 } }); }
        foreach (var e in edges)
        {
            if (e.x1 < o.x - 700 || e.x0 > o.x + 730 || e.z1 < o.y - 530 || e.z0 > o.y + 640) continue; var l = new List<float>(); bool lift = e.up || e.down; List<float> hs = lift ? new List<float>() : null; float at = 0; void Put(Vector2 q, float t) { l.Add(q.x - o.x); l.Add(q.y - o.y); hs?.Add(e.down ? -Mathf.Min(Deep, Mathf.Min(e.ha + t * Fall, e.hb + (e.len - t) * Fall)) : Rise(e, t)); }
            Put(e.p[0], 0); for (int i = 1; i < e.p.Length; i++) { float L = (e.p[i] - e.p[i - 1]).magnitude; int n = lift ? Mathf.Max(1, Mathf.CeilToInt(L / 12)) : 1; for (int k = 1; k <= n; k++) Put(Vector2.Lerp(e.p[i - 1], e.p[i], k / (float)n), at + L * k / n); at += L; } var p = l.ToArray();
            roads.Add(new RoadRow { a = e.a, b = e.b, c = e.cls, lanes = e.lanes, one = e.one, over = lift ? 1 : 0, flat = e.level == 1 && !e.up ? 1 : 0, p = p, h = hs?.ToArray() });
        }
        for (int k = 0; k < water.Count; k++) { var r = waterBox[k]; if (r.xMax < o.x - 900 || r.xMin > o.x + 900 || r.yMax < o.y - 900 || r.yMin > o.y + 900) continue; var q = water[k]; var v = new float[q.Length * 2]; for (int i = 0; i < q.Length; i++) { v[2 * i] = q[i].x - o.x; v[2 * i + 1] = q[i].y - o.y; } wet.Add(new Row { v = v }); }
        var lawn = new List<Row>(); for (int k = 0; k < parks.Count; k++) { var r = parkBox[k]; if (r.xMax < o.x - 500 || r.xMin > o.x + 520 || r.yMax < o.y - 450 || r.yMin > o.y + 490) continue; var q = parks[k]; var v = new float[q.Length * 2]; for (int i = 0; i < q.Length; i++) { v[2 * i] = q[i].x - o.x; v[2 * i + 1] = q[i].y - o.y; } lawn.Add(new Row { v = v }); }
        return new Block { park = lawn.ToArray(), near = near.ToArray(), far = far.ToArray(), water = wet.ToArray(), roads = roads.ToArray(), any = true, org = o };
    }
}
