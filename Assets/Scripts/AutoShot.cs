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

    IEnumerator Views()
    {
        var c = g.city; Vector2 edge = Vector2.zero; for (int i = City.GW - 3; i > 400; i--) { int k = i + 250 * City.GW; if (c.cell[k] > 0) { edge = City.Pos(k); break; } }
        yield return View("9-bund", new Vector3(edge.x - 7, 1.8f, edge.y), new Vector3(1500, 190, 170), 64);
        int n2 = 0; foreach (var r in c.roads) { if (r.over || r.len < 45 || r.cls > 4) continue; City.Along(r, 30, (p, d, t) => { }); var m = r.p[0]; var e = r.p[1]; if (City.Index(m) < 0 || City.Index(e) < 0) continue; if (n2 == 0 || n2 == 3) { var d = (e - m).normalized; g.me.pos = m + d * 25; for (int q = 0; q < 40; q++) g.street.Step(0.05f); var s = new Vector2(d.y, -d.x) * (r.half + 2.6f); yield return View(n2 == 0 ? "10-road" : "12-road", new Vector3(m.x + d.x * 8 + s.x, 1.65f, m.y + d.y * 8 + s.y), new Vector3(e.x, 4.5f, e.y), 60); } if (++n2 > 3) break; } yield return View("11-above", new Vector3(-330, 70, -150), new Vector3(80, 0, 60), 58);
        int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3) { n++; yield return null; } Debug.Log($"SHOT fps {n / 3f:0} {Screen.width}x{Screen.height}"); Application.Quit();
    }
}
