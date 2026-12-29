using System.Linq;
using System.Collections.Generic;
using System;
using System.Collections;
using UnityEngine;

/// 检查用：加参数 -shot 文件夹，自动骑手送一单并沿路拍照，平时不起作用
public class AutoShot : MonoBehaviour
{
    public Game g; public static string dir;
    IEnumerator Shot(string n) { Time.timeScale = 1; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot($"{dir}/{n}.png"); yield return null; yield return null; Debug.Log($"SHOT {n} 帧 {1 / Mathf.Max(0.001f, Time.smoothDeltaTime):0} 速度 {g.me.speed:0.0}"); }
    IEnumerator Until(Func<bool> ok, float max) { Time.timeScale = 2.5f; float t = Time.time; while (!ok() && Time.time - t < max) yield return null; Time.timeScale = 1; }
    IEnumerator View(string n, Vector3 p, Vector3 look, float fov) { g.free = true; g.cam.transform.position = p; g.cam.transform.LookAt(look); g.cam.fieldOfView = fov; yield return null; yield return null; yield return Shot(n); g.free = false; }

    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs(); dir = a[Array.IndexOf(a, "-shot") + 1]; var me = g.me; if (Array.IndexOf(a, "-stress") >= 0) { Stress(); Application.Quit(); yield break; } Debug.Log($"SHOT 启动 {Time.realtimeSinceStartup:0.0}s"); yield return new WaitForSeconds(1.5f); yield return Shot("1-start"); var p = new Vector3(me.pos.x, 0, me.pos.y);
        var f = Quaternion.Euler(0, me.yaw, 0) * Vector3.forward; yield return View("2-face", p + f * 1.6f + Vector3.up * 1.6f, p + Vector3.up * 1.35f, 42);
        if (Array.IndexOf(a, "-real") >= 0) { yield return RealViews(); yield break; }
        if (Array.IndexOf(a, "-heavy") >= 0) { yield return new WaitForSeconds(2); long T(Renderer x) { var mf = x.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : x is SkinnedMeshRenderer sk ? sk.sharedMesh : null; if (!m) return 0; long t = 0; for (int z = 0; z < m.subMeshCount; z++) t += m.GetIndexCount(z) / 3; return t; } string Up(Transform t) { string n = t.name; for (int k = 0; k < 3 && t.parent; k++) { t = t.parent; n = t.name + "/" + n; } return n; }
            var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None); Debug.Log($"SHOT 重 全部 {all.Length} 个 {all.Sum(T) / 1000} 千三角"); foreach (var q in all.GroupBy(x => x.gameObject.layer + " " + x.name).Select(q => (q.Key, n: q.Count(), t: q.Sum(T), e: q.OrderByDescending(T).First())).OrderByDescending(q => q.t).Take(26)) Debug.Log($"SHOT 重 {q.Key} x{q.n} 共 {q.t / 1000} 千, 最大 {T(q.e) / 1000} 千, {Up(q.e.transform)}, 材质 {(q.e.sharedMaterial ? q.e.sharedMaterial.name : "无")}"); Application.Quit(); yield break; }
        if (Array.IndexOf(a, "-bench") >= 0) { yield return Bench(); yield break; }
        if (Array.IndexOf(a, "-sky") >= 0) { yield return SkyViews(); yield break; }
        if (Array.IndexOf(a, "-views") >= 0) { yield return Views(); yield break; }
        me.Step(0.01f, new Ctl { phone = true }); var keep = g.bot; g.bot = null; yield return null; yield return Shot("3-phone"); me.menu = null; g.bot = keep;
        g.bigMap = true; me.nav = g.city.agent.at; me.navName = g.city.agent.name; yield return new WaitForSeconds(1.5f); yield return Shot("3-map"); g.bigMap = false; me.nav = null; g.bot = null;
        g.street.ToCar(); yield return null; Debug.Log($"SHOT 抢车提示 {me.Hint}"); me.take(); yield return null; yield return Shot("3-steal"); Debug.Log($"SHOT 抢到 {me.veh} 追 {me.wanted}"); yield return Until(() => System.Linq.Enumerable.Any(g.street.Cops, q => (q - me.pos).magnitude < 14), 60); yield return Shot("3-chase"); yield return Until(() => me.wanted <= 0, 40); Debug.Log($"SHOT 被拦后 钱 {me.money} {me.veh}"); yield return new WaitForSeconds(2.5f); g.bot = keep; me.money = 312;
        me.Start(Work.Haul); yield return Until(() => me.job == Job.ToB, 60); yield return new WaitForSeconds(1.2f); yield return Shot("4-haul");
        me.bike = 2; me.bikePos = me.pos + new Vector2(2, 0); me.Start(Work.Food); yield return Until(() => me.veh == Veh.Bike && me.speed > 7, 60); yield return Shot("5-food");
        for (int k = 3; k >= 1; k--) { if (me.riding) { me.veh = Veh.None; me.speed = 0; } me.car = 2; me.model = k; me.carPos = g.city.RoadSpot(me.pos, out me.carYaw); me.pos = me.carPos + new Vector2(2.6f, 0); me.Start(Work.Ride); yield return Until(() => me.driving && me.speed > 8, 60); yield return Shot($"6-drive{k}"); var q = new Vector3(me.carPos.x, 0, me.carPos.y); var d = Quaternion.Euler(0, me.carYaw, 0); yield return View($"7-car{k}", q + d * new Vector3(3.0f, 1.35f, 4.2f), q + Vector3.up * 0.65f, 52); }
        yield return Until(() => me.job == Job.Done, 200); yield return Shot("8-paid"); Debug.Log($"SHOT 网约车 {me.done} 单 挣 {me.today}");
        yield return Views();
    }

    /// 不画面，快进 20 分钟游戏时间，记下骑手在哪卡住、被什么卡住
    void Stress()
    {
        var me = g.me; int crash = 0, inside = 0; float t = 0, still = 0, total = 0; Vector2 mark = me.pos; int last = 0; float since = 0, longest = 0; me.bump = v => crash++; me.say = s => { }; me.ding = s => { }; g.street.shout = (p, s) => { };
        var plan = new[] { Work.Food, Work.Ride, Work.Haul, Work.Cash }; int at = -1; me.bike = 2; me.car = 2; me.model = 1; me.carPos = g.city.RoadSpot(me.pos, out me.carYaw); while (t < 1200) { const float dt = 0.02f; me.clock = Life.Dusk; me.energy = 90; if ((int)(t / 480) != at && t < 960 || me.work == Work.None) { at = (int)(t / 480); if (me.driving && at == 0) me.veh = Veh.None; var w = plan[t < 960 ? at : t < 1100 ? 2 : 3]; if (me.riding) { me.veh = Veh.None; me.speed = 0; } if (w == Work.Ride) { me.carPos = g.city.RoadSpot(me.pos, out me.carYaw); } me.Start(w); Debug.Log($"SHOT 换活 {w} t={t:0} 已送 {me.done} 今天 {me.today:0}"); } g.street.Step(dt); me.Step(dt, g.bot.Think(dt)); t += dt; since += dt; if (g.city.Wall(me.pos, 1) < 0.2f) inside++; if (me.done > last) { last = me.done; longest = Mathf.Max(longest, since); since = 0; } if ((me.pos - mark).magnitude > 2.5f) { mark = me.pos; still = 0; } else if (me.Active && me.menu == null) { still += dt; if (still > 5) { total += dt; if (still - dt <= 5) { string near = ""; foreach (var b in me.bodies) { float d = (new Vector2(b.x, b.y) - me.pos).magnitude; if (d < 3) near += $" [{d:0.0} r{b.z:0.00}]"; } int k = City.Index(me.pos); Debug.Log($"SHOT 卡 t={t:0} 骑{me.riding} 位置{me.pos} 墙{g.city.Wall(me.pos, 3):0.0} 格{(k < 0 ? -1 : g.city.cell[k])} 目标{(me.Target - me.pos).magnitude:0} 旁边{near}"); } } } }
        Debug.Log($"SHOT 快进 送到 {me.done} 超时 {me.late} 撞 {crash} 穿墙 {inside} 卡住共 {total:0}s 最久一单 {longest:0}s");
    }

    /// 车行门口那条街，固定几个角度，用来做前后对比
    IEnumerator RealViews()
    {
        var d = g.city.dealer; Vector2 n = d.n, al = new Vector2(-n.y, n.x); g.me.pos = d.at + n * 3; for (int k = 0; k < 60; k++) g.street.Step(0.05f); Vector3 P(float a, float o, float y) { var q = d.wall + al * a + n * o; return new Vector3(q.x, y, q.y); }
        yield return View("r1", P(-16, 4.2f, 1.65f), P(12, 1.5f, 2.6f), 60); yield return View("r2", P(16, 4.2f, 1.65f), P(-12, 1.5f, 2.6f), 60); yield return View("r3", P(0, 6.5f, 1.6f), P(0, 0, 1.9f), 58); yield return View("r4", P(-8, 11, 1.7f), P(6, -2, 7), 66);
        g.me.car = 2; g.me.model = 3; g.me.carPos = g.city.RoadSpot(d.at, out g.me.carYaw); g.me.pos = g.me.carPos; g.me.veh = Veh.Car; g.me.Start(Work.None); var keep = g.bot; g.bot = null; yield return new WaitForSeconds(1.2f); Vector3 c = new Vector3(g.me.carPos.x, 0, g.me.carPos.y); var y = Quaternion.Euler(0, g.me.carYaw, 0);
        yield return View("r5", c + y * new Vector3(-2.9f, 1.3f, 4.3f), c + Vector3.up * 0.55f, 48); yield return View("r6", c + y * new Vector3(-3.4f, 1.5f, -4.2f), c + Vector3.up * 0.55f, 48); yield return View("r7", c + y * new Vector3(-1.9f, 1.55f, 1.9f), c + y * new Vector3(0, 0.75f, 0.3f), 40); yield return new WaitForSeconds(0.5f); yield return Shot("r8");
        for (int m = 0; m < 3; m++) { g.me.model = m; yield return new WaitForSeconds(0.4f); yield return View("m" + m + "a", c + y * new Vector3(-3.1f, 1.4f, 4.5f), c + Vector3.up * 0.6f, 48); yield return View("m" + m + "b", c + y * new Vector3(3.3f, 1.5f, -4.4f), c + Vector3.up * 0.6f, 48); }
        int n0 = 0; foreach (var q in new[] { "sedan", "hatchback", "wagon", "compact", "minivan", "suv" }) { var z = CarKit.Pack(q, Vehicles.Paints[n0], true, false); var at = c + y * new Vector3(-3.4f + (n0 % 2) * 3.2f, 0, 8 + n0 / 2 * 6); z.SetPositionAndRotation(at, y * Quaternion.Euler(0, 180, 0)); n0++; } yield return View("pack", c + y * new Vector3(-1.8f, 3.4f, 1.8f), c + y * new Vector3(-1.8f, 0.4f, 13), 60);
        int f = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 4) { f++; yield return null; } Debug.Log($"SHOT 街上帧率 {f / 4f:0} {Screen.width}x{Screen.height}"); Application.Quit();
    }

    /// 量每一帧花多少毫秒：先站在街上逐项关功能，再开车跑一段抓卡顿
    IEnumerator Bench()
    {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var eye = g.cam.GetComponent<Eye>(); var me = g.me;
        var ft = new FrameTiming[1]; IEnumerator Ms(string n, float sec = 1.4f) { for (int k = 0; k < 10; k++) yield return null; double gp = 0, mt = 0, rt = 0; int c = 0; float t0 = Time.realtimeSinceStartup; int f = 0; while (Time.realtimeSinceStartup - t0 < sec) { FrameTimingManager.CaptureFrameTimings(); yield return null; f++; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { gp += ft[0].gpuFrameTime; mt += ft[0].cpuMainThreadFrameTime; rt += ft[0].cpuRenderThreadFrameTime; c++; } } c = Mathf.Max(1, c); Debug.Log($"SHOT 量 {n}: 每帧 {sec * 1000 / f:0.0} 显卡 {gp / c:0.0} 主线程 {mt / c:0.0} 渲染线程 {rt / c:0.0}"); }
        me.car = 2; me.model = 1; me.carPos = g.city.RoadSpot(me.pos, out me.carYaw); me.pos = me.carPos + new Vector2(2.6f, 0); me.Start(Work.Ride); yield return Until(() => me.driving && me.speed > 6, 25);
        IEnumerator Drive(string n, float sec)
        {
            yield return new WaitForSeconds(1.5f); int gc = GC.CollectionCount(0); float q0 = Time.realtimeSinceStartup, was = q0; var all = new List<float>(); int big = 0, warn = 0, tail = 0, gl = GC.CollectionCount(0), rl = Scaler.Remade; double tm = 0, tr = 0; Vector2 p0 = me.pos + g.city.org; float dist = 0; Prof.On = true; Prof.Take();
            while (was - q0 < sec) { FrameTimingManager.CaptureFrameTimings(); yield return null; float now = Time.realtimeSinceStartup, m = (now - was) * 1000; was = now; all.Add(m); var pn = me.pos + g.city.org; dist += (pn - p0).magnitude; p0 = pn; string say = Prof.Take(); int g2 = GC.CollectionCount(0), r2 = Scaler.Remade; if (m > 25) say += (g2 != gl ? "内存回收 " : "") + (r2 != rl ? "换清晰度 " : ""); gl = g2; rl = r2; if (tail > 0) { tail--; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { tm = Math.Max(tm, ft[0].cpuMainThreadFrameTime); tr = Math.Max(tr, ft[0].cpuRenderThreadFrameTime); } if (tail == 0) Debug.Log($"SHOT 长卡顿之后 主线程最高 {tm:0} 渲染最高 {tr:0}"); } if (m > 100) { tail = 8; tm = tr = 0; } if (m > 18.5f) warn++; if (m > 25 && big++ < 16) { bool ok = FrameTimingManager.GetLatestTimings(1, ft) > 0; Debug.Log($"SHOT 卡顿 {n} {m:0} 毫秒 t={now - q0:0.0} [{say}] 主线程 {(ok ? ft[0].cpuMainThreadFrameTime : 0):0} 渲染 {(ok ? ft[0].cpuRenderThreadFrameTime : 0):0} 等屏幕 {(ok ? ft[0].cpuMainThreadPresentWaitTime : 0):0} 回收 {GC.CollectionCount(0) - gc} {g.roam}"); } g.roam = ""; }
            Prof.On = false; all.Sort(); Debug.Log($"SHOT 开车 {n}: 平均 {all.Average():0.0} 中位 {all[all.Count / 2]:0.0} 慢1% {all[(int)(all.Count * 0.99f)]:0.0} 最慢 {all[all.Count - 1]:0} 超18.5 {warn}/{all.Count} 超25 {big} 回收 {GC.CollectionCount(0) - gc} 开了 {dist:0} 米");
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sharp") >= 0)
        {
            Weather.Pour = 0; Scaler.Auto = false; g.bot = null; me.speed = 0; QualitySettings.vSyncCount = 0; foreach (bool ec in new[] { true, false }) { g.Eco(ec); QualitySettings.vSyncCount = 0; foreach (float h in new[] { 21f, 15.5f }) { Weather.Hour = h; yield return new WaitForSeconds(0.6f); foreach (float q in new[] { 0.62f, 0.8f, 1f }) { Scaler.Scale = q; yield return Ms($"{(ec ? "省电" : "全开")} {h} 点 清晰度 {q}", 1.3f); if (h > 20 != ec) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"q{(ec ? "e" : "f")}{q * 100:0}.png")); yield return new WaitForSeconds(0.3f); } } } }
            Debug.Log("SHOT 测完"); Application.Quit(); yield break;
        }
        Weather.Pour = 0; Weather.Hour = 21; g.Eco(true); yield return Drive("省电夜晚", 7); g.Eco(false); Debug.Log($"SHOT 清晰度 {Scaler.Scale:0.00}"); yield return Drive("夜晚", 9); Debug.Log($"SHOT 清晰度 {Scaler.Scale:0.00}"); Weather.Hour = 15.5f; yield return Drive("白天", 9); Debug.Log($"SHOT 清晰度 {Scaler.Scale:0.00}"); Weather.Hour = 20; Weather.Pour = 1; yield return Drive("雨夜", 9); Debug.Log($"SHOT 清晰度 {Scaler.Scale:0.00}"); Scaler.Auto = false; Scaler.Scale = 0.62f; QualitySettings.vSyncCount = 0;
        g.bot = null; me.speed = 0; yield return Ms("开车处 全开", 2); eye.still = true; yield return Ms("关倒影"); eye.still = false; World.Real = false; yield return Ms("关遮蔽"); World.Real = true; QualitySettings.antiAliasing = 0; yield return Ms("关抗锯齿"); QualitySettings.antiAliasing = 4; QualitySettings.shadows = ShadowQuality.Disable; yield return Ms("关影子"); QualitySettings.shadows = ShadowQuality.All; QualitySettings.pixelLightCount = 0; yield return Ms("关实时灯"); QualitySettings.pixelLightCount = 6;
        eye.enabled = false; yield return Ms("关后期和倒影"); eye.enabled = true; g.idleStreet = true; yield return Ms("停车流"); g.idleStreet = false; float fa = g.cam.farClipPlane; g.cam.farClipPlane = 400; yield return Ms("只画 400 米"); g.cam.farClipPlane = fa; int m0 = g.cam.cullingMask; g.cam.cullingMask = 0; yield return Ms("什么都不画"); g.cam.cullingMask = m0; Screen.SetResolution(1280, 689, FullScreenMode.Windowed); yield return new WaitForSeconds(0.5f); yield return Ms("窗口减半"); Screen.SetResolution(2560, 1378, FullScreenMode.Windowed); yield return new WaitForSeconds(0.5f);
        foreach (var gp2 in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(x => x.isVisible).GroupBy(x => x.gameObject.layer + " " + (x.sharedMaterial ? x.sharedMaterial.shader.name : "无")).OrderByDescending(x => x.Count()).Take(10)) Debug.Log($"SHOT 量 可见 {gp2.Key} {gp2.Count()} 个 三角 {gp2.Sum(x => { var mf = x.GetComponent<MeshFilter>(); var me2 = mf ? mf.sharedMesh : x is SkinnedMeshRenderer sk ? sk.sharedMesh : null; if (!me2) return 0L; long t = 0; for (int z = 0; z < me2.subMeshCount; z++) t += me2.GetIndexCount(z) / 3; return t; }) / 1000} 千"); Debug.Log("SHOT 测完"); Application.Quit();
    }

    /// 同样几个角度，换不同的时间和天气
    IEnumerator SkyViews()
    {
        var d = g.city.dealer; Vector2 n = d.n, al = new Vector2(-n.y, n.x); g.me.pos = d.at + n * 3; for (int k = 0; k < 60; k++) g.street.Step(0.05f); Vector3 P(float a, float o, float y) { var q = d.wall + al * a + n * o; return new Vector3(q.x, y, q.y); }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-high") >= 0)
        {
            g.bot = null; int j = 0; { var rr = g.city.roads.Where(q => !q.over && q.lanes >= 3 && q.cls < 4 && q.len > 90 && City.Index(q.p[0]) >= 0 && City.Index(q.p[q.p.Count - 1]) >= 0).OrderByDescending(q => q.lanes).FirstOrDefault(); if (rr != null) { Vector2 m0 = Vector2.zero, md = Vector2.up; City.Along(rr, 1, (q, d, t) => { if (t < 18) { m0 = q; md = d; } }); g.me.pos = g.city.Near(m0); for (int k = 0; k < 60; k++) g.street.Step(0.05f); foreach (float h in new[] { 15.5f, 20.5f }) { Weather.Pour = 0; Weather.Hour = h; yield return new WaitForSeconds(1); yield return View("lane" + (h < 18 ? "a" : "b"), new Vector3(m0.x, 5.5f, m0.y), new Vector3(m0.x + md.x * 30, 0, m0.y + md.y * 30), 62); } } else Debug.Log("SHOT 没找到大路"); }
            foreach (int st in new[] { 3, 1 }) { var s = Life.Stops[st]; g.me.travel(new Vector2(s.x, s.z), ""); yield return new WaitForSeconds(2.5f); Road best = null; int bi = 0; float bd = 1e9f; foreach (var r in g.city.decks) { if (r.y == null || r.cls > 1) continue; for (int i2 = 2; i2 < r.p.Count - 2; i2++) if (r.y[i2] > 6 && r.y[i2] < 22 && City.Index(r.p[i2]) >= 0 && r.p[i2].magnitude < bd) { bd = r.p[i2].magnitude; best = r; bi = i2; } } if (best == null) { Debug.Log("SHOT 没找到高架 " + s.n); continue; }
                Vector2 p2 = best.p[bi], d2 = (best.p[bi + 1] - best.p[bi - 1]).normalized, s2 = new Vector2(d2.y, -d2.x); float hy = best.y[bi]; g.me.pos = g.city.Near(p2 + s2 * (best.half + 14)); for (int k = 0; k < 40; k++) g.street.Step(0.05f); Vector3 At(float a, float o, float y) { var q = p2 + d2 * a + s2 * o; return new Vector3(q.x, y, q.y); }
                foreach (float h in new[] { 15.5f, 20.5f }) { Weather.Pour = 0; Weather.Hour = h; yield return new WaitForSeconds(1.2f); yield return View($"h{j}a", At(-28, best.half + 13, 1.7f), At(12, 0, hy - 1), 64); yield return View($"h{j}b", At(-16, best.half * 0.4f, hy + 1.7f), At(40, 0, hy + 3), 62); j++; } } Debug.Log("SHOT 高架拍完"); Application.Quit(); yield break;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-street") >= 0)
        {
            var de = g.city.dealer.at; g.bot = null; int j = 0; Vector2 was = Vector2.one * 1e5f; foreach (var s in g.city.shops.Where(q => q.street && q.open && (q.at - de).magnitude > 110 && (q.at - de).magnitude < 380).OrderBy(q => q.seed)) { if ((s.at - was).magnitude < 90) continue; was = s.at; var n2 = s.n; var a2 = new Vector2(-n2.y, n2.x); g.me.pos = s.at + n2 * 2; for (int k = 0; k < 40; k++) g.street.Step(0.05f); Vector3 Q(float a, float o, float y) { var q = s.wall + a2 * a + n2 * o; return new Vector3(q.x, y, q.y); }
                Weather.Pour = 0; Weather.Hour = j == 2 ? 20.5f : 15.5f; yield return new WaitForSeconds(1.2f); yield return View($"t{j}a", Q(-13, 5, 1.65f), Q(8, 0.5f, 3.6f), 62); yield return View($"t{j}b", Q(-3, 7.5f, 1.65f), Q(1, 0, 3.4f), 62); if (++j == 3) break; } Debug.Log("SHOT 街道拍完"); Application.Quit(); yield break;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bund") >= 0)
        {
            g.bot = null; g.me.travel(new Vector2(330, 0), ""); yield return new WaitForSeconds(2.5f); Vector3 B(float x, float y, float z) => new Vector3(x - g.city.org.x, y, z - g.city.org.y); for (int k = 0; k < 40; k++) g.street.Step(0.05f); int j = 0;
            foreach (float h in new[] { 15.5f, 17.8f, 21f }) { Weather.Hour = h; Weather.Pour = 0; yield return new WaitForSeconds(1.2f); yield return View($"b{j}a", B(372, 1.8f, 45), B(290, 12, -45), 62); yield return View($"b{j}b", B(470, 38, 130), B(300, 8, -60), 58); yield return View($"b{j}c", B(345, 1.7f, 75), B(420, 3, -70), 60); j++; } Debug.Log("SHOT 外滩拍完"); Application.Quit(); yield break;
        }
        int i = 0; foreach (var (h, r) in new[] { (15.3f, 0f), (17.75f, 0f), (18.7f, 0f), (16f, 1f), (21f, 1f) }) { Weather.Hour = h; Weather.Pour = r; yield return new WaitForSeconds(1.6f); yield return View($"s{i}a", P(-8, 11, 1.7f), P(6, -2, 7), 66); yield return View($"s{i}b", P(-16, 4.2f, 1.65f), P(12, 1.5f, 2.6f), 60); yield return View($"s{i}c", new Vector3(-330, 70, -150), new Vector3(80, 0, 60), 58);
            int f = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2) { f++; yield return null; } Debug.Log($"SHOT {h} 点 雨{r} 帧率 {f / 2f:0} {Screen.width}x{Screen.height}"); i++; }
        Application.Quit();
    }

    IEnumerator Views()
    {
        var c = g.city; Vector2 edge = Vector2.zero; for (int i = City.GW - 3; i > 400; i--) { int k = i + 250 * City.GW; if (c.cell[k] > 0) { edge = City.Pos(k); break; } }
        yield return View("9-bund", new Vector3(edge.x - 7, 1.8f, edge.y), new Vector3(1500, 190, 170), 64);
        int n2 = 0; foreach (var r in c.roads) { if (r.over || r.len < 45 || r.cls > 4) continue; City.Along(r, 30, (p, d, t) => { }); var m = r.p[0]; var e = r.p[1]; if (City.Index(m) < 0 || City.Index(e) < 0) continue; if (n2 == 0 || n2 == 3) { var d = (e - m).normalized; g.me.pos = m + d * 25; for (int q = 0; q < 40; q++) g.street.Step(0.05f); var s = new Vector2(d.y, -d.x) * (r.half + 2.6f); yield return View(n2 == 0 ? "10-road" : "12-road", new Vector3(m.x + d.x * 8 + s.x, 1.65f, m.y + d.y * 8 + s.y), new Vector3(e.x, 4.5f, e.y), 60); } if (++n2 > 3) break; } yield return View("11-above", new Vector3(-330, 70, -150), new Vector3(80, 0, 60), 58);
        int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3) { n++; yield return null; } Debug.Log($"SHOT fps {n / 3f:0} {Screen.width}x{Screen.height}"); Application.Quit();
    }
}
