using System;
using System.Collections.Generic;
using UnityEngine;

/// 匝道落地的地方：数据里匝道和旁边的地面路画在同一条带子上。把它们往两边推开，还没分开的那段先贴地走
public partial class Atlas
{
    static float Half(Edge e) => e.one == 0 && e.lanes == 1 ? 4.2f : e.lanes * (e.one == 1 ? 1 : 2) * 1.7f + 0.5f;
    const float Low = 4.6f; static long Cell(float x, float z) => Mathf.FloorToInt(x / 40) * 100003L + Mathf.FloorToInt(z / 40);
    static bool Street(Edge e) => e.level == 0 || e.level == 1 && !e.up;
    Dictionary<long, List<(Edge e, int i)>> Streets() { var g = new Dictionary<long, List<(Edge, int)>>(); foreach (var e in edges) if (Street(e)) for (int i = 1; i < e.p.Length; i++) { Vector2 a = e.p[i - 1], b = e.p[i]; float m = Half(e) + 12; int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - m) / 40), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + m) / 40), z0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - m) / 40), z1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + m) / 40); if (!nearRamp.Overlaps(x0, x1, z0, z1)) continue; for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { long k = x * 100003L + z; if (!nearRamp.on.Contains(k)) continue; if (!g.TryGetValue(k, out var l)) g[k] = l = new List<(Edge, int)>(); l.Add((e, i)); } } return g; }
    class Zone { public HashSet<long> on = new HashSet<long>(); public bool Overlaps(int x0, int x1, int z0, int z1) { for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (on.Contains(x * 100003L + z)) return true; return false; } }
    Zone nearRamp = new Zone();
    /// 沿一条路每 step 米走一遍
    static void Walk(Edge e, float step, Action<Vector2, Vector2, float> f) { float at = 0; for (int i = 1; i < e.p.Length; i++) { var d = e.p[i] - e.p[i - 1]; float L = d.magnitude; if (L < 0.01f) continue; d /= L; int n = Mathf.Max(1, Mathf.CeilToInt(L / step)); for (int k = 0; k < n; k++) f(e.p[i - 1] + d * (L * (k + 0.5f) / n), d, at + L * (k + 0.5f) / n); at += L; } }
    /// 这一点上，顺着同一方向的地面路压进来多少米
    static float Press(Dictionary<long, List<(Edge e, int i)>> g, Edge r, Vector2 p, Vector2 d) { float worst = 0; if (g.TryGetValue(Cell(p.x, p.y), out var l)) foreach (var (e, i) in l) { if (e == r) continue; var a = e.p[i - 1]; var v = e.p[i] - a; float L = v.magnitude; if (L < 0.1f) continue; v /= L; if (Mathf.Abs(Vector2.Dot(v, d)) < 0.85f) continue; float u = Vector2.Dot(p - a, v); if (u < 0 || u > L) continue; worst = Mathf.Max(worst, Half(e) + Half(r) - (p - a - v * u).magnitude); } return worst; }
    class Bead { public Vector2 p, n, d, was; public float half, t; public Edge e; public bool pin, low; public int near1 = -1, near2 = -1; public List<int> more; }

    void Part()
    {
        var hit = new List<Vector2>(); nearRamp = new Zone(); var ramps = new List<Edge>(); foreach (var e in edges) if (e.level == 1 && e.up && Mathf.Min(e.ha, e.hb) < Low) { ramps.Add(e); Walk(e, 8, (p, d, t) => { if (Rise(e, t) < Low) for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) nearRamp.on.Add(Cell(p.x + x * 40, p.y + z * 40)); }); }
        var grid = Streets(); foreach (var e in ramps) Walk(e, 8, (p, d, t) => { if (Rise(e, t) < Low && Press(grid, e, p, d) > 0.3f) hit.Add(p); }); if (hit.Count == 0) return;
        // 只动重叠处 70 米以内的路，再远的钉住
        var close = new HashSet<long>(); foreach (var h in hit) for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) close.Add(Cell(h.x + x * 40, h.y + z * 40));
        var act = new List<Edge>(); var free = new HashSet<Edge>(); foreach (var e in edges) { if (e.level == 2 || e.span) continue; bool on = false; Walk(e, 20, (p, d, t) => on |= close.Contains(Cell(p.x, p.y))); if (on) { act.Add(e); free.Add(e); } }
        var fix = new HashSet<int>(); foreach (var e in edges) if (!free.Contains(e)) { fix.Add(e.a); fix.Add(e.b); }
        var beads = new List<Bead>(); var knot = new Dictionary<int, int>(); int Knot(int k) { if (!knot.TryGetValue(k, out int i)) { knot[k] = i = beads.Count; beads.Add(new Bead { p = node[k], pin = fix.Contains(k), more = new List<int>() }); } return i; }
        var chain = new Dictionary<Edge, List<int>>(); foreach (var e in act)
        {
            var c = new List<int> { Knot(e.a) }; float at = 0; for (int i = 1; i < e.p.Length; i++) { var d = e.p[i] - e.p[i - 1]; float L = d.magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(L / 5)); for (int k = 1; k <= n; k++) { if (i == e.p.Length - 1 && k == n) break; c.Add(beads.Count); var q = e.p[i - 1] + d * k / n; beads.Add(new Bead { p = q, e = e, half = Half(e), t = at + L * k / n, d = L > 0.01f ? d / L : Vector2.zero }); } at += L; } c.Add(Knot(e.b)); chain[e] = c;
            for (int i = 1; i < c.Count - 1; i++) { var b = beads[c[i]]; b.near1 = c[i - 1]; b.near2 = c[i + 1]; b.n = new Vector2(b.d.y, -b.d.x); b.low = e.level == 1 && e.up && Rise(e, b.t) < Low; } beads[c[0]].more.Add(c[1]); beads[c[c.Count - 1]].more.Add(c[c.Count - 2]);
        }
        // 找出并排的点对：匝道对地面路要推开；地面路之间只要求别比原来更挤
        var box = new Dictionary<long, List<int>>(); long B(Vector2 p, int x, int z) => (Mathf.FloorToInt(p.x / 25) + x) * 100003L + Mathf.FloorToInt(p.y / 25) + z; for (int i = 0; i < beads.Count; i++) { if (beads[i].e == null) continue; long k = B(beads[i].p, 0, 0); if (!box.TryGetValue(k, out var l)) box[k] = l = new List<int>(); l.Add(i); }
        var pair = new List<(int i, int j, float s, float want)>(); var side = new Dictionary<(Edge, Edge), float>();
        for (int i = 0; i < beads.Count; i++)
        {
            var a = beads[i]; if (a.e == null || a.e.level == 1 && a.e.up && !a.low) continue; var best = new Dictionary<Edge, (float lon, int j)>();
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (box.TryGetValue(B(a.p, x, z), out var l)) foreach (int j in l) { var b = beads[j]; if (b.e == a.e || !Street(b.e) || Street(a.e) && b.e.a * 1000003L + b.e.b > a.e.a * 1000003L + a.e.b || Mathf.Abs(Vector2.Dot(a.d, b.d)) < 0.85f) continue; var v = b.p - a.p; float lon = Mathf.Abs(Vector2.Dot(v, a.d)), lat = Mathf.Abs(Vector2.Dot(v, a.n)); if (lon > 3.5f || lat > a.half + b.half + 3) continue; if (!best.TryGetValue(b.e, out var q) || lon < q.lon) best[b.e] = (lon, j); }
            foreach (var kv in best) { var b = beads[kv.Value.j]; float s = Vector2.Dot(b.p - a.p, a.n); if (Street(a.e)) { if (Mathf.Abs(s) > 1) pair.Add((i, kv.Value.j, s, Mathf.Min(Mathf.Abs(s), a.half + b.half + 0.2f))); continue; } var key = (a.e, b.e); side.TryGetValue(key, out float sum); side[key] = sum + s; float from = Mathf.Min(a.e.ha < 0.5f ? a.t : 999, a.e.hb < 0.5f ? a.e.len - a.t : 999); pair.Add((i, kv.Value.j, s, -Mathf.Min(a.half + b.half + 0.4f, Mathf.Max(Mathf.Abs(s), 1 + from * 0.24f)))); }
        }
        foreach (var b in beads) b.was = b.p; const float Max = 9;
        for (int it = 0; it < 160; it++)
        {
            foreach (var (i, j, s, w) in pair) { var a = beads[i]; var b = beads[j]; float g = Mathf.Sign(w < 0 ? side[(a.e, b.e)] : s), now = s + Vector2.Dot(b.p - b.was - (a.p - a.was), a.n), need = Mathf.Abs(w) - g * now; if (need <= 0) continue; var m = a.n * g * need * 0.4f; b.p += m; a.p -= m; }
            foreach (var b in beads) { if (b.pin) { b.p = b.was; continue; } Vector2 avg = Vector2.zero; if (b.e != null) avg = (beads[b.near1].p - beads[b.near1].was + beads[b.near2].p - beads[b.near2].was) / 2; else { foreach (int k in b.more) avg += beads[k].p - beads[k].was; avg /= b.more.Count; } var v = Vector2.ClampMagnitude(Vector2.Lerp(b.p - b.was, avg, 0.45f) * 0.998f, Max); b.p = b.was + v; }
        }
        foreach (var kv in knot) node[kv.Key] = beads[kv.Value].p; int moved = 0; float far = 0;
        foreach (var e in act)
        {
            var c = chain[e]; float most = 0; foreach (int k in c) most = Mathf.Max(most, (beads[k].p - beads[k].was).magnitude); if (most < 0.02f) { e.p[0] = node[e.a]; e.p[e.p.Length - 1] = node[e.b]; continue; } moved++; far = Mathf.Max(far, most);
            var o = new List<Vector2> { beads[c[0]].p }; void Thin(int i, int j) { Vector2 a = beads[c[i]].p, d = beads[c[j]].p - a; float L = d.magnitude, w = 0.07f; int at = -1; for (int k = i + 1; k < j; k++) { var v = beads[c[k]].p - a; float q = L < 0.1f ? v.magnitude : Mathf.Abs(v.x * d.y - v.y * d.x) / L; if (q > w) { w = q; at = k; } } if (at >= 0) { Thin(i, at); Thin(at, j); } else o.Add(beads[c[j]].p); } Thin(0, c.Count - 1); e.p = o.ToArray();
            e.len = 0; e.x0 = e.z0 = 1e9f; e.x1 = e.z1 = -1e9f; for (int i = 0; i < e.p.Length; i++) { var q = e.p[i]; if (i > 0) e.len += (q - e.p[i - 1]).magnitude; e.x0 = Mathf.Min(e.x0, q.x); e.x1 = Mathf.Max(e.x1, q.x); e.z0 = Mathf.Min(e.z0, q.y); e.z1 = Mathf.Max(e.z1, q.y); }
        }
        // 从落地口往上走，还压着地面路的那一段先不爬升
        grid = Streets(); var touch = new Dictionary<int, List<Edge>>(); var land = new HashSet<int>(); foreach (var e in edges) { if (e.level == 1) { foreach (int k in new[] { e.a, e.b }) { if (!touch.TryGetValue(k, out var l)) touch[k] = l = new List<Edge>(); l.Add(e); } } else { land.Add(e.a); land.Add(e.b); } }
        var go = new Queue<(int k, float left)>(); foreach (int k in touch.Keys) if (land.Contains(k)) go.Enqueue((k, 80)); var seen = new HashSet<(Edge, int)>();
        while (go.Count > 0) { var (k, left) = go.Dequeue(); foreach (var e in touch[k]) { if (!e.up || !seen.Add((e, k))) continue; float run = 0; Walk(e, 2, (p, d, t) => { float s = e.a == k ? t : e.len - t; if (Press(grid, e, p, d) > 0.4f && s <= left) run = Mathf.Max(run, s + 1); }); if (run > 0) { /* 中间断开超过 12 米就停 */ float ok = 0; var on = new List<float>(); Walk(e, 2, (p, d, t) => { if (Press(grid, e, p, d) > 0.4f) on.Add(e.a == k ? t : e.len - t); }); on.Sort(); foreach (float s in on) { if (s > ok + 12 || s > left) break; ok = s + 1; } run = Mathf.Min(ok, e.len); } if (e.a == k) e.fa = run; else e.fb = run; if (run >= e.len - 2) go.Enqueue((e.a == k ? e.b : e.a, left - e.len)); } }
        foreach (var e in edges) if (e.fa + e.fb > e.len) { float s = e.len / (e.fa + e.fb); e.fa *= s; e.fb *= s; }
        foreach (var e in edges) if (e.fa + e.fb > 0) e.sl = 0.08f;
        Note = $"匝道重叠 {hit.Count * 8} 米，动了 {moved} 段路，最多挪 {far:0.0} 米";
    }
    public string Note = "";
    void Size(Edge e) { e.len = 0; e.x0 = e.z0 = 1e9f; e.x1 = e.z1 = -1e9f; for (int i = 0; i < e.p.Length; i++) { var q = e.p[i]; if (i > 0) e.len += (q - e.p[i - 1]).magnitude; e.x0 = Mathf.Min(e.x0, q.x); e.x1 = Mathf.Max(e.x1, q.x); e.z0 = Mathf.Min(e.z0, q.y); e.z1 = Mathf.Max(e.z1, q.y); } }
    /// 读提前算好的结果，启动时不用现算
    void Baked() { var f = Resources.Load<TextAsset>("merge"); if (!f) return; using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(f.bytes)); if (r.ReadInt32() != edges.Length) return; int n = r.ReadInt32(); for (int k = 0; k < n; k++) { var e = edges[r.ReadInt32()]; e.fa = r.ReadSingle(); e.fb = r.ReadSingle(); if (e.fa + e.fb > 0) e.sl = 0.08f; e.p = new Vector2[r.ReadInt32()]; for (int i = 0; i < e.p.Length; i++) e.p[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); node[e.a] = e.p[0]; node[e.b] = e.p[e.p.Length - 1]; Size(e); } }
    public byte[] Bake(Atlas old) { var m = new System.IO.MemoryStream(); using var w = new System.IO.BinaryWriter(m); var l = new List<int>(); for (int k = 0; k < edges.Length; k++) { var e = edges[k]; var o = old.edges[k]; bool same = e.fa + e.fb == 0 && e.p.Length == o.p.Length; for (int i = 0; same && i < e.p.Length; i++) same = e.p[i] == o.p[i]; if (!same) l.Add(k); } w.Write(edges.Length); w.Write(l.Count); foreach (int k in l) { var e = edges[k]; w.Write(k); w.Write(e.fa); w.Write(e.fb); w.Write(e.p.Length); foreach (var q in e.p) { w.Write(q.x); w.Write(q.y); } } w.Flush(); return m.ToArray(); }
}
