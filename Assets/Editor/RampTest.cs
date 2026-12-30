using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// 查匝道低处和地面道路叠在一起的情况：每 2 米取一个横断面
public static class RampTest
{
    public static void Run()
    {
        if (System.Environment.GetEnvironmentVariable("NOPART") == null) { var raw = Resources.Load<TextAsset>("shanghai").bytes; Atlas.Parting = false; var o0 = new Atlas(raw); Atlas.Parting = Atlas.Compute = true; var o1 = new Atlas(raw); Atlas.Compute = false; System.IO.File.WriteAllBytes("Assets/Resources/merge.bytes", o1.Bake(o0)); AssetDatabase.ImportAsset("Assets/Resources/merge.bytes"); Debug.Log("TEST 算好 " + o1.Note); }
        Atlas.Parting = System.Environment.GetEnvironmentVariable("NOPART") == null; var sw = System.Diagnostics.Stopwatch.StartNew(); var a = new Atlas(Resources.Load<TextAsset>("shanghai").bytes); Debug.Log($"TEST {a.Note} 读入 {sw.ElapsedMilliseconds} 毫秒"); { var ck = a.Check(); Debug.Log($"TEST 立交 {ck.all} 处 不够高 {ck.bad.Count}"); } int[] tot = new int[6]; int all = 0;
        foreach (var s in Life.Stops)
        {
            var o = new Vector2(Mathf.Round(s.x), Mathf.Round(s.z)); var c = new City(a.Cut(o), Vector2.zero, Vector2.zero); int[] n = new int[6]; int len = 0; int hs = c.houses.Count; float step = 0; foreach (var r in c.decks) foreach (var q in c.roads) { if (r == q) continue; foreach (int e in new[] { 0, r.p.Count - 1 }) foreach (int f in new[] { 0, q.p.Count - 1 }) if ((e == 0 ? r.a : r.b) == (f == 0 ? q.a : q.b)) { float z = Mathf.Abs(r.y[e] - (q.y == null ? 0 : q.y[f])); if (z > 0.3f) Debug.Log($"TEST 断口 {s.n} {r.a}-{r.b} 高{r.y[e]:0.0} 接 {q.a}-{q.b} 级{q.cls} 平桥{q.flat} 高{(q.y == null ? 0 : q.y[f]):0.0}"); step = Mathf.Max(step, z); } } var worst = new List<(float m, string t)>();
            foreach (var r in c.decks)
            {
                if (r.y.Min() < 0 || r.y.Min() > 4.6f) continue; float bad = 0; string w = "";
                City.Along(r, 2, (p, d, t) =>
                {
                    if (City.Index(p) < 0) return; float y = City.High(r, t); if (y > 4.6f) return; len += 2; int k = -1;
                    foreach (var g in c.roads)
                    {
                        if (g.over || p.x < g.x0 - 20 || p.x > g.x1 + 20 || p.y < g.z0 - 20 || p.y > g.z1 + 20) continue;
                        for (int i = 1; i < g.p.Count; i++) { var e = g.p[i] - g.p[i - 1]; float L = e.magnitude; if (L < 0.1f) continue; e /= L; float u = Vector2.Dot(p - g.p[i - 1], e); if (u < 0 || u > L) continue; float gap = (p - g.p[i - 1] - e * u).magnitude - g.half - r.half; if (gap > -0.5f) continue; bool par = Mathf.Abs(Vector2.Dot(e, d)) > 0.85f; int q = (y < 0.15f ? 0 : y < 1.2f ? 1 : 2) + (par ? 0 : 3); if (q > k) { k = q; w = $"路{g.a}-{g.b}级{g.cls}道{g.lanes} 压{-gap:0.0}米 {(par ? "顺" : "横")}"; } }
                    }
                    if (k >= 0) { n[k] += 2; if (k % 3 > 0) bad += 2; }
                });
                if (bad > 0) worst.Add((bad, $"{r.a}-{r.b} 级{r.cls}道{r.lanes} 长{r.len:0} 高{r.y[0]:0.0}→{r.y[r.y.Length - 1]:0.0} 压{bad:0}米 {w} 中点{r.p[r.p.Count / 2] + o}"));
            }
            if (c.doors.Count > 40)
            { int shown = 0, tries = 0, fell = 0, lost = 0, off = 0; foreach (var r in c.decks) for (int i = 1; i < r.p.Count; i += 3) { float y = (r.y[i] + r.y[i - 1]) / 2; var o0 = (r.p[i] + r.p[i - 1]) / 2; if (Mathf.Abs(y) < 2 || City.Index(o0) < 0 || (r.p[i] - r.p[i - 1]).magnitude < 4) continue; tries++; var d = (r.p[i] - r.p[i - 1]).normalized; var m = new Life(c, 1) { veh = Veh.Car, car = 2, model = 1 }; m.pos = m.carPos = o0; m.alt = y; m.yaw = m.carYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; m.Step(0.02f, new Ctl { use = true }); if (m.riding) { lost++; continue; } float last = m.alt; bool f = false; for (int k = 0; k < 400; k++) { float an = k / 100 * 90 * Mathf.Deg2Rad; m.Step(0.02f, new Ctl { move = new Vector2(Mathf.Sin(an), Mathf.Cos(an)), run = true }); bool jump = Mathf.Abs(m.alt - last) > 0.4f, air = Mathf.Abs(m.alt) > 0.6f && !new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right }.Any(v => c.Deck(m.pos + v * 0.7f, m.alt, 0.5f, out _)); if ((jump || air) && !f && shown++ < 6) Debug.Log($"TEST 掉 {s.n} {(jump ? "跳" : "空")} 高{last:0.00}→{m.alt:0.00} 桥高{y:0.0} 半宽{r.half:0.0} 走了{k}步 离桥中{(m.pos - o0).magnitude:0.0} 同高桥面{c.Deck(m.pos, last, 1.6f, out var hh)}:{hh:0.00}"); if (jump || air) f = true; last = m.alt; } if (f) fell++; m.pos = m.carPos + new Vector2(d.y, -d.x) * 1.6f; m.alt = m.carAlt; m.Step(0.02f, new Ctl { use = true }); if (!m.riding || Mathf.Abs(m.alt - y) > 0.5f) off++; } Debug.Log($"TEST 桥上下车 {s.n} 试{tries}次 下不来{lost} 走着掉下去{fell} 回不到车上{off}"); }
            if (c.doors.Count > 40)
            { int tries = 0, stop = 0; foreach (var r in c.decks) for (int i = 1; i < r.p.Count; i++) foreach (int q in new[] { -1, 1 }) { float L = (r.p[i] - r.p[i - 1]).magnitude, y = (r.y[i] + r.y[i - 1]) / 2; if (r.y.Min() < 0 || y < 2 || L < 6 || c.Fence(r, i, q).Count > 0) continue; var d = (r.p[i] - r.p[i - 1]) / L; var nv = new Vector2(d.y, -d.x) * q; var o0 = (r.p[i] + r.p[i - 1]) / 2 + nv * (r.half - 1.7f) - d * 4; if (City.Index(o0) < 0 || !c.Deck(o0 + nv * 4 + d * 14, y, 0.7f, out _, r)) continue; tries++; var dir = (d + nv * 0.3f).normalized; var m = new Life(c, 1) { veh = Veh.Car, car = 2, model = 1 }; m.pos = m.carPos = o0; m.alt = y; m.yaw = m.carYaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg; m.speed = 12; for (int k = 0; k < 60; k++) m.Step(1 / 60f, new Ctl { gas = 1 }); if (Vector2.Dot(m.carPos - o0, nv) < 2.2f) stop++; } Debug.Log($"TEST 并线 {s.n} 试{tries}次 被挡{stop}次"); }
            if (c.doors.Count > 40)
            { int tries = 0, thru = 0, stuck = 0; float worstOut = 0; foreach (var r in c.decks) for (int i = 1; i < r.p.Count; i += 2) foreach (int q in new[] { -1, 1 }) foreach (var f in c.Fence(r, i, q)) { if (r.y.Min() < 0 || (f.y - f.x) * (r.p[i] - r.p[i - 1]).magnitude < 4) continue; float u = (f.x + f.y) / 2, y = Mathf.Lerp(r.y[i - 1], r.y[i], u); if (y < 1.2f) continue; var o0 = Vector2.Lerp(r.p[i - 1], r.p[i], u); if (City.Index(o0) < 0) continue; var d = (r.p[i] - r.p[i - 1]).normalized; var nv = new Vector2(d.y, -d.x) * q; foreach (float ang in new[] { 30f, 75f }) { tries++; var dir = d * Mathf.Cos(ang * Mathf.Deg2Rad) + nv * Mathf.Sin(ang * Mathf.Deg2Rad); var m = new Life(c, 1) { veh = Veh.Car, car = 2, model = 8 }; m.pos = m.carPos = o0; m.alt = y; m.yaw = m.carYaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg; m.speed = 30; float bad = 0; for (int k = 0; k < 40; k++) { m.Step(1 / 60f, new Ctl { gas = 1 }); var fw = new Vector2(Mathf.Sin(m.carYaw * Mathf.Deg2Rad), Mathf.Cos(m.carYaw * Mathf.Deg2Rad)); foreach (float z in new[] { -2.2f, 2.2f }) { var e = m.carPos + fw * z; float t = Vector2.Dot(e - r.p[i - 1], d), L = (r.p[i] - r.p[i - 1]).magnitude; if (t < f.x * L || t > f.y * L || Mathf.Abs(m.alt - y) > 1.5f) continue; bad = Mathf.Max(bad, Vector2.Dot(e - o0, nv) - r.half); } } if (bad > 0.35f) thru++; worstOut = Mathf.Max(worstOut, bad); } } Debug.Log($"TEST 护栏 {s.n} 撞{tries}次 穿出{thru}次 最多伸出{worstOut:0.0}米"); }
            Debug.Log($"TEST {s.n} 楼{hs} 接口高差{step:0.0} 低匝道{len}米 顺:贴地{n[0]} 矮{n[1]} 高{n[2]} 横:贴地{n[3]} 矮{n[4]} 高{n[5]}"); foreach (var v in worst.OrderByDescending(v => v.m).Take(3)) Debug.Log("TEST   " + s.n + " " + v.t); all += len; for (int i = 0; i < 6; i++) tot[i] += n[i];
        }
        Debug.Log($"TEST END 低匝道{all}米 顺:贴地{tot[0]} 矮{tot[1]} 高{tot[2]} 横:贴地{tot[3]} 矮{tot[4]} 高{tot[5]}"); EditorApplication.Exit(0);
    }
}
