using System.Collections.Generic;
using UnityEngine;

/// 数据里有几对隧道的中心线几乎画在一起，深浅又差不多。把它们左右推开，洞口和别的路相接的地方不动
public partial class Atlas
{
    class Dot { public Vector2 p, was, d, n; public Edge e; public float t, y; public bool pin; public List<int> near = new List<int>(); }
    public static bool Boring = true; public int Bored; public float BoredFar;
    void Bore()
    {
        if (!Boring || !Stack) return;
        // 先粗找：哪些隧道和不相连的隧道并排压在一起
        var all = new List<Edge>(); foreach (var e in edges) if (e.level == 2 && e.down) all.Add(e);
        var grid = new Dictionary<long, List<(Edge e, Vector2 p, Vector2 d, float y)>>();
        foreach (var e in all) Walk(e, 5, (p, d, t) => { long k = Cell(p.x, p.y); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<(Edge, Vector2, Vector2, float)>(); l.Add((e, p, d, Sink(e, t))); });
        bool Kin(Edge a, Edge b) => a.a == b.a || a.a == b.b || a.b == b.a || a.b == b.b;
        bool Clash(Edge a, Edge b, Vector2 v, Vector2 d, Vector2 g, float ya, float yb) => a != b && !Kin(a, b) && Mathf.Min(ya, yb) > 3 && Mathf.Abs(ya - yb) < 5.2f && Mathf.Abs(Vector2.Dot(d, g)) > 0.85f && Mathf.Abs(Vector2.Dot(v, d)) < 3.5f && Mathf.Abs(v.x * d.y - v.y * d.x) < Half(a) + Half(b) + 0.4f;
        var act = new HashSet<Edge>(); foreach (var e in all) Walk(e, 5, (p, d, t) => { float y = Sink(e, t); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (grid.TryGetValue(Cell(p.x + x * 40, p.y + z * 40), out var l)) foreach (var o in l) if (Clash(e, o.e, o.p - p, d, o.d, y, o.y)) { act.Add(e); act.Add(o.e); } });
        if (act.Count == 0) return;
        var fix = new HashSet<int>(); foreach (var e in edges) if (!act.Contains(e)) { fix.Add(e.a); fix.Add(e.b); }
        var dots = new List<Dot>(); var knot = new Dictionary<int, int>(); var uses = new Dictionary<int, int>(); foreach (var e in act) foreach (int k in new[] { e.a, e.b }) uses[k] = (uses.TryGetValue(k, out int u) ? u : 0) + 1;
        int Knot(int k) { if (!knot.TryGetValue(k, out int i)) { knot[k] = i = dots.Count; dots.Add(new Dot { p = node[k], was = node[k], pin = fix.Contains(k) || uses[k] < 2 }); } return i; }
        var chain = new Dictionary<Edge, List<int>>(); foreach (var e in edges)
        {
            if (!act.Contains(e)) continue; var c = new List<int> { Knot(e.a) }; float at = 0; for (int i = 1; i < e.p.Length; i++) { var d = e.p[i] - e.p[i - 1]; float L = d.magnitude; if (L < 0.01f) continue; int n = Mathf.Max(1, Mathf.CeilToInt(L / 5)); for (int k = 1; k <= n; k++) { if (i == e.p.Length - 1 && k == n) break; var q = e.p[i - 1] + d * k / n; float t = at + L * k / n; c.Add(dots.Count); dots.Add(new Dot { p = q, was = q, e = e, d = d / L, n = new Vector2(d.y, -d.x) / L, t = t, y = Sink(e, t) }); } at += L; } c.Add(Knot(e.b)); chain[e] = c;
            for (int i = 1; i < c.Count; i++) { dots[c[i]].near.Add(c[i - 1]); dots[c[i - 1]].near.Add(c[i]); }
        }
        var box = new Dictionary<long, List<int>>(); for (int i = 0; i < dots.Count; i++) if (dots[i].e != null) { long k = Cell(dots[i].p.x, dots[i].p.y); if (!box.TryGetValue(k, out var l)) box[k] = l = new List<int>(); l.Add(i); }
        var pair = new List<(int i, int j, float s, (Edge, Edge) key)>(); var side = new Dictionary<(Edge, Edge), float>();
        for (int i = 0; i < dots.Count; i++)
        {
            var a = dots[i]; if (a.e == null) continue; var best = new Dictionary<Edge, (float lon, int j)>();
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (box.TryGetValue(Cell(a.p.x + x * 40, a.p.y + z * 40), out var l)) foreach (int j in l) { var b = dots[j]; if (b.e.a * 1000003L + b.e.b >= a.e.a * 1000003L + a.e.b || !Clash(a.e, b.e, b.p - a.p, a.d, b.d, a.y, b.y)) continue; float lon = Mathf.Abs(Vector2.Dot(b.p - a.p, a.d)); if (!best.TryGetValue(b.e, out var q) || lon < q.lon) best[b.e] = (lon, j); }
            foreach (var kv in best) { float s = Vector2.Dot(dots[kv.Value.j].p - a.p, a.n); var key = (a.e, kv.Key); side.TryGetValue(key, out float sum); side[key] = sum + s; pair.Add((i, kv.Value.j, s, key)); }
        }
        // 只算重叠处前后 200 米，别处不动
        var live = new bool[dots.Count]; var ring = new Queue<(int i, int left)>(); foreach (var (i, j, _, _) in pair) { if (!live[i]) { live[i] = true; ring.Enqueue((i, 40)); } if (!live[j]) { live[j] = true; ring.Enqueue((j, 40)); } } while (ring.Count > 0) { var (i, left) = ring.Dequeue(); if (left > 0) foreach (int k in dots[i].near) if (!live[k]) { live[k] = true; ring.Enqueue((k, left - 1)); } }
        var move = new List<int>(); for (int i = 0; i < dots.Count; i++) if (live[i] && !dots[i].pin) move.Add(i);
        const float Max = 12; var next = new Vector2[dots.Count];
        var goal = new (Dot a, Dot b, float s, float g, float want)[pair.Count]; for (int k = 0; k < goal.Length; k++) { var (i, j, s, key) = pair[k]; goal[k] = (dots[i], dots[j], s, side[key] < 0 ? -1 : 1, Half(dots[i].e) + Half(dots[j].e) + 0.8f); }
        for (int it = 0; it < 400; it++)
        {
            foreach (var (a, b, s, g, want) in goal) { float vx = b.p.x - b.was.x - a.p.x + a.was.x, vz = b.p.y - b.was.y - a.p.y + a.was.y, need = want - g * (s + vx * a.n.x + vz * a.n.y); if (need <= 0) continue; float m = g * need * 0.4f; b.p.x += a.n.x * m; b.p.y += a.n.y * m; a.p.x -= a.n.x * m; a.p.y -= a.n.y * m; }
            foreach (int i in move) { var b = dots[i]; float ax = 0, az = 0; foreach (int k in b.near) { var o = dots[k]; ax += o.p.x - o.was.x; az += o.p.y - o.was.y; } int n = b.near.Count; next[i] = Vector2.ClampMagnitude(new Vector2((b.p.x - b.was.x) * 0.55f + ax / n * 0.45f, (b.p.y - b.was.y) * 0.55f + az / n * 0.45f), Max); }
            foreach (int i in move) dots[i].p = dots[i].was + next[i]; foreach (var (i, j, _, _) in pair) { if (dots[i].pin) dots[i].p = dots[i].was; if (dots[j].pin) dots[j].p = dots[j].was; }
        }
        foreach (var kv in knot) node[kv.Key] = dots[kv.Value].p;
        foreach (var kv in chain)
        {
            var c = kv.Value; var o = new List<Vector2> { dots[c[0]].p }; void Thin(int i, int j) { Vector2 a = dots[c[i]].p, d = dots[c[j]].p - a; float L = d.magnitude, w = 0.07f; int at = -1; for (int k = i + 1; k < j; k++) { var v = dots[c[k]].p - a; float q = L < 0.1f ? v.magnitude : Mathf.Abs(v.x * d.y - v.y * d.x) / L; if (q > w) { w = q; at = k; } } if (at >= 0) { Thin(i, at); Thin(at, j); } else o.Add(dots[c[j]].p); }
            Thin(0, c.Count - 1); float far = 0; foreach (int k in c) far = Mathf.Max(far, (dots[k].p - dots[k].was).magnitude); if (far < 0.05f) continue; Bored++; BoredFar = Mathf.Max(BoredFar, far); kv.Key.p = o.ToArray(); Size(kv.Key);
        }
        foreach (var e in all) e.hop = null; Dig();
    }
}
