using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 全市隧道体检：每个接口两边差多少高，路面最陡多少，有没有突然抬起来
public static class TunnelTest
{
    public static void Run()
    {
        var data = Resources.Load<TextAsset>("shanghai").bytes; Atlas.Boring = false; var t0 = System.Diagnostics.Stopwatch.StartNew(); new Atlas(data); long off = t0.ElapsedMilliseconds; Atlas.Boring = true; t0.Restart(); var a = new Atlas(data); Debug.Log($"TEST 推开隧道 {a.Bored} 段 最多挪 {a.BoredFar:0.0} 米 读入 {off}→{t0.ElapsedMilliseconds} 毫秒"); var at = new Dictionary<(int, int), Vector2>(); a.EachRoad((p, c, l, o, lv) => { if (lv != 2) return; for (int i = 1; i < p.Length; i++) { float L = (p[i] - p[i - 1]).magnitude; for (float t = 0; t <= L; t += 100) { var q = Vector2.Lerp(p[i - 1], p[i], L < 1 ? 0 : t / L); at[(Mathf.FloorToInt(q.x / 700), Mathf.FloorToInt(q.y / 750))] = q; } } });
        var sw = System.Diagnostics.Stopwatch.StartNew(); var gaps = new Dictionary<string, float>(); var steep = new Dictionary<string, float>(); var pairs = new Dictionary<string, (int n, float lo, float hi, string at)>(); int fork = 0, cross = 0; var spots = new List<string>(); int done = 0, joints = 0; object key = new object();
        System.Threading.Tasks.Parallel.ForEach(at.Keys.ToArray(), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 5 }, k =>
        {
            if (sw.ElapsedMilliseconds > 150000) return; var o = new Vector2(k.Item1 * 700 + 350, k.Item2 * 750 + 375); var c = new City(a.Cut(o), Vector2.zero, Vector2.zero); lock (key) done++; var pc = c.Pierce(pairs); lock (key) { fork += pc.fork; cross += pc.cross; if (pc.where != "") spots.Add(pc.where); }
            foreach (var r in c.decks)
            {
                if (r.y.Min() > -1) continue; for (int i = 1; i < r.p.Count; i++) { float L = (r.p[i] - r.p[i - 1]).magnitude, g = Mathf.Abs(r.y[i] - r.y[i - 1]) / Mathf.Max(0.5f, L); if (g > 0.205f && Mathf.Abs(r.y[i] - r.y[i - 1]) > 0.3f) lock (key) steep[$"{r.a}-{r.b}"] = Mathf.Max(g, steep.TryGetValue($"{r.a}-{r.b}", out var w) ? w : 0); }
                foreach (var q in c.decks) if (q != r) foreach (int e in new[] { 0, r.p.Count - 1 }) foreach (int f in new[] { 0, q.p.Count - 1 }) if ((e == 0 ? r.a : r.b) == (f == 0 ? q.a : q.b)) { float z = Mathf.Abs(r.y[e] - q.y[f]); lock (key) { joints++; if (z > 0.15f) { var w = r.p[e] + o; gaps[$"{(e == 0 ? r.a : r.b)} 在({w.x:0},{w.y:0}) {r.y[e]:0.0}/{q.y[f]:0.0}"] = z; } } }
            }
        });
        Debug.Log($"TEST 隧道 看了 {done}/{at.Count} 块 接口 {joints / 2} 差超过15厘米 {gaps.Count} 太陡 {steep.Count} 用时 {sw.ElapsedMilliseconds / 1000} 秒"); foreach (var g in gaps.OrderByDescending(x => x.Value).Take(16)) Debug.Log("TEST 隧道断口 " + g.Key); foreach (var g in steep.OrderByDescending(x => x.Value).Take(8)) Debug.Log($"TEST 隧道太陡 {g.Key} {g.Value:0.00}"); Debug.Log($"TEST 隧道互插 岔口 {fork} 点 交叉 {cross} 点"); Debug.Log($"TEST 隧道互插 一共 {pairs.Count} 对"); foreach (var z in pairs.OrderByDescending(x => x.Value.n).Take(45)) Debug.Log($"TEST 对 {z.Key} {z.Value.n}点 差{z.Value.lo:0.0}~{z.Value.hi:0.0} {z.Value.at}"); Debug.Log("TEST END"); UnityEditor.EditorApplication.Exit(0);
    }
}
