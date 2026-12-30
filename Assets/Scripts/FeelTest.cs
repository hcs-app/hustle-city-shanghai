using System.Collections; using System.Linq; using System.IO; using UnityEngine;
/// 手感、车灯、声音、隧道的自动检查（-feel）
public static class FeelTest
{
    static void Dump(AudioClip c) { var d = new float[Mathf.Min(c.samples, c.frequency * 12)]; c.GetData(d, 0); using var w = new BinaryWriter(File.Create(Path.Combine(AutoShot.dir, "snd-" + c.name + ".wav"))); int n = d.Length * 2; w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(c.frequency); w.Write(c.frequency * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n); float p = 0; double q = 0; foreach (var v in d) { p = Mathf.Max(p, Mathf.Abs(v)); q += v * v; w.Write((short)(Mathf.Clamp(v, -1, 1) * 32000)); } Debug.Log($"SHOT 声 {c.name} {c.length:0.0}s 峰值 {p:0.00} 平均 {System.Math.Sqrt(q / d.Length):0.000} 坏点 {d.Count(float.IsNaN)}"); }
    public static IEnumerator Run(Game g, System.Func<string, IEnumerator> shot)
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-park") >= 0)
        {
            var m1 = g.me; Weather.Hour = 15; Weather.Pour = 0; m1.car = 2; m1.model = 10; m1.veh = default; var roads = g.city.roads.Where(r => !r.over && r.cls >= 2 && r.cls <= 4 && r.len > 70 && r.p[0].magnitude < 260).OrderBy(r => r.cls).ToList();
            bool onlyMount = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mount") >= 0; if (!onlyMount)
            for (int k = 0; k < 3; k++)
            {
                var r = roads[k * (roads.Count - 1) / 2]; Vector2 at = default, dir = default; City.Along(r, 2, (p, d, t) => { if (t < r.len / 2 + 1) { at = p; dir = d; } }); var side = new Vector2(dir.y, -dir.x); at += side * (k == 0 ? r.half - 1.4f : Mathf.Min(r.half - 1.7f, 1.9f)); m1.carPos = at; m1.carYaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + (k == 2 ? 25 : 0); m1.pos = g.city.Near(at + side * (r.half + 3)); m1.speed = 0;
                float w = 0, close = 99, bad = 0; var been = new System.Collections.Generic.HashSet<int>(); int passed = 0; bool snap = false; while (w < 45) { w += Time.deltaTime; float gap = g.street.Closest(m1.carPos, m1.carYaw, been, dir, ref passed); if (w > 1) { close = Mathf.Min(close, gap); if (gap < 1.55f) bad += Time.deltaTime; } if (!snap && gap < 2.6f && w > 2) { snap = true; g.free = true; g.cam.fieldOfView = 55; var o = new Vector3(at.x, 0, at.y); g.cam.transform.position = o + new Vector3(side.x, 0, side.y) * 6 + new Vector3(dir.x, 0, dir.y) * 9 + Vector3.up * 5; g.cam.transform.LookAt(o); yield return shot($"park{k}"); g.free = false; } yield return null; }
                Debug.Log($"SHOT 停车 {(k == 0 ? "路边" : k == 1 ? "车道正中" : "斜停车道")} 级{r.cls} 道{r.lanes} 单{r.one} 经过{passed} 最近{close:0.00} 压车{bad:0.0}秒 {g.street.Stats()}");
            }
            // 凹痕不能跟着共用的精细车模跑到别的车上
            {
                Transform Ball(string nm, Transform up) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; o.name = nm; o.SetParent(up, false); return o; } Mesh M(Transform t) => t.GetComponent<MeshFilter>().sharedMesh;
                Transform A = new GameObject("A").transform, B = new GameObject("B").transform; Ball("Body", A); Ball("Body", B); var u = new GameObject(Dents.Swap).transform; u.SetParent(A, false); var skin = Ball("Body", u); var clean = M(skin);
                Dents.Hit(A, new Vector3(0, 0, 0.5f), Vector3.back, 0.3f); bool dented = M(skin) != clean; Dents.Fix(u); u.SetParent(B, false); Dents.Copy(B, u); bool other = M(skin) == clean; Dents.Fix(u); u.SetParent(A, false); Dents.Copy(A, u); bool again = M(skin) != clean; Dents.Fix(A); bool mended = M(skin) == clean && M(A.Find("Body")) == clean;
                Debug.Log($"SHOT 停车 凹痕：撞了会瘪{dented} 换到别的车是好的{other} 换回来还是瘪的{again} 修好复原{mended}"); Object.Destroy(A.gameObject); Object.Destroy(B.gameObject);
            }
            // 抢来的车：轮子要转，不能带着路上车用的灯块
            foreach (var kind in new[] { "real:", "hatchback" })
            {
                Transform t = null; for (int k = 0; k < 60 && !t; k++) { var q = Vehicles.MakeCar("7A2E2A", false, true); if (q.GetComponent<Fine>().kind.StartsWith(kind)) t = q; else Object.Destroy(q.gameObject); } if (!t) { Debug.Log($"SHOT 停车 没造出 {kind}"); continue; }
                string name = t.GetComponent<Fine>().kind; var r = roads[roads.Count / 2]; Vector2 at = r.p[0], to = r.p[r.p.Count - 1], dir = (to - at).normalized; Weather.Hour = 21; g.street.given(t); m1.Steal((at + to) / 2, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, false); yield return null; yield return null;
                var ws = Object.FindObjectsByType<Wheels>(FindObjectsSortMode.None).OrderBy(o => (new Vector2(o.transform.position.x, o.transform.position.z) - m1.hotPos).sqrMagnitude).First(); float turned = 0; var last = ws.w[2].localRotation; for (int k = 0; k < 50; k++) { m1.speed = 5; yield return null; turned += Quaternion.Angle(last, ws.w[2].localRotation); last = ws.w[2].localRotation; }
                bool lamp = ws.GetComponentsInChildren<Transform>(true).Any(o => o.name == "Stop"); foreach (int e in new[] { 1, -1 }) { m1.speed = 0; g.free = true; g.cam.fieldOfView = 50; var o = ws.transform; g.cam.transform.position = o.position + o.forward * 4.6f * e + o.right * 3.2f + Vector3.up * 1.7f; g.cam.transform.LookAt(o.position + Vector3.up * 0.6f); yield return shot($"hot-{kind.TrimEnd(':')}{(e > 0 ? "a" : "b")}"); g.free = false; }
                Debug.Log($"SHOT 停车 抢来的 {name}：轮子转了{turned:0}度 还带灯块{lamp}"); m1.veh = default; m1.hot = false; m1.speed = 0; yield return null; yield return null;
            }
            // 上下车动作：从右边绕过去上车，再下车，各拍几张
            {
                Weather.Hour = 14; var r = roads[roads.Count / 2]; Vector2 A = r.p[0], B = r.p[r.p.Count - 1], d = (B - A).normalized, rt = new Vector2(d.y, -d.x); m1.car = 2; m1.model = 1; m1.carAlt = 0; m1.carPos = (A + B) / 2; m1.carYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; m1.pos = m1.carPos + rt * 1.6f; m1.alt = 0; m1.menu = null; m1.hot = false; m1.veh = default; m1.board = 0; yield return null; yield return null;
                void Cam() { g.free = true; g.cam.fieldOfView = 45; var o = new Vector3(m1.carPos.x, 0, m1.carPos.y); g.cam.transform.position = o + new Vector3(d.x, 0, d.y) * 2.6f - new Vector3(rt.x, 0, rt.y) * 4.6f + Vector3.up * 1.9f; g.cam.transform.LookAt(o + Vector3.up * 0.8f - new Vector3(rt.x, 0, rt.y) * 0.5f); }
                m1.Step(0.001f, new Ctl { use = true }); bool got = m1.riding; float all = m1.boardAll; foreach (float f in new[] { 1.4f, 1.0f, 0.6f }) { m1.board = f; yield return null; Cam(); yield return shot($"in-{f:0.00}"); } g.free = false; float wt = 0; while (m1.board > 0 && wt < 6) { wt += Time.deltaTime; yield return null; } yield return null; Cam(); yield return shot("in-done"); m1.speed = 0; m1.Step(0.001f, new Ctl { use = true }); foreach (float f in new[] { 1.1f, 0.6f }) { m1.board = f; yield return null; Cam(); yield return shot($"out-{f:0.00}"); } m1.board = 0.25f; yield return null; Cam(); yield return shot("out-0.25"); m1.board = 0; yield return null; yield return null; Cam(); yield return shot("feet"); g.free = false; Debug.Log($"SHOT 停车 脚步{g.GetComponent<Sound>().walkedSteps}声 上车{got} 用时{all:0.0}秒 下车{!m1.riding}"); yield return new WaitForSeconds(1);
            }
            // 高架汇入口：有护栏和没护栏的交界处
            {
                m1.veh = default; m1.hot = false; m1.board = 0; m1.travel(new Vector2(-3894, -1198), "静安寺"); yield return new WaitForSeconds(5); Weather.Hour = 14; m1.menu = null; m1.board = 0; if (m1.work != Work.None) m1.Quit(false);
                if (g.world.mouths.Count == 0) Debug.Log("SHOT 停车 附近没有地铁口"); else { var mo = g.world.mouths[0]; m1.pos = g.city.Near(mo.at); m1.alt = 0; yield return null; string hint = m1.Hint; m1.Step(0.001f, new Ctl { use = true }); Debug.Log($"SHOT 停车 地铁口 {mo.name} 距{(m1.pos - mo.at).magnitude:0.0} 提示[{hint}] 菜单[{m1.menu?.title}]"); yield return null; yield return shot("metro"); m1.menu = null; }
                int n9 = 0; Vector2 was9 = Vector2.one * 1e6f; foreach (var r in g.city.decks) { if (n9 > 2) break; for (int i = 2; i < r.p.Count - 1 && n9 < 3; i++) foreach (int q in new[] { -1, 1 }) { float y = r.y[i]; if (r.y.Min() < 0 || y < 4 || r.half < 5 || n9 > 2 || r.p[i].magnitude > 330 || (r.p[i] - was9).magnitude < 90) continue; bool A = g.city.Fence(r, i, q).Count > 0, B = g.city.Fence(r, i + 1, q).Count > 0; if (A == B) continue; was9 = r.p[i]; var d = (r.p[i + 1] - r.p[i - 1]).normalized * (A ? -1 : 1); var o = new Vector3(r.p[i].x, y, r.p[i].y); m1.pos = r.p[i]; g.free = true; g.cam.fieldOfView = 60; g.cam.transform.position = o - new Vector3(d.x, 0, d.y) * 16 + Vector3.up * 7; g.cam.transform.LookAt(o + new Vector3(d.x, 0, d.y) * 14); yield return new WaitForSeconds(0.4f); yield return shot($"merge{n9++}"); } } g.free = false; Debug.Log($"SHOT 停车 汇入口 {n9}");
            }
            Debug.Log("SHOT 测完"); Application.Quit(); yield break;
        }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ramp") >= 0)
        {
            var m0 = g.me; Weather.Hour = 14; Weather.Pour = 0; m0.car = 2; m0.model = 10; int c0 = 0; foreach (var at in new[] { new Vector2(97, -256), new Vector2(-3727, -1368), new Vector2(-1093, -700) })
            {
                m0.veh = default; m0.travel(at, "测"); for (float w = 0; w < 6; w += Time.deltaTime) yield return null; var best = g.city.decks.Where(r => r.y.Min() >= 0 && r.y.Min() < 0.1f && r.y.Max() > 2 && City.Index(r.p[0]) >= 0).OrderBy(r => (r.p[r.p.Count / 2] - (at - g.city.org)).magnitude).FirstOrDefault(); if (best == null) { Debug.Log("SHOT 没匝道"); continue; }
                bool up = best.y[0] < 0.1f; var l = Enumerable.Range(0, best.p.Count).Select(i => up ? i : best.p.Count - 1 - i).ToList(); int j = l.FindIndex(i => best.y[i] > 0.8f); Vector2 q = best.p[l[Mathf.Max(0, j)]], d = (best.p[l[Mathf.Max(1, j)]] - best.p[l[Mathf.Max(1, j) - 1]]).normalized; Vector3 P(Vector2 z, float y) => new Vector3(z.x, y, z.y); var foot = q - d * 26;
                m0.veh = Veh.Car; m0.alt = 0; m0.pos = m0.carPos = foot; m0.yaw = m0.carYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; m0.speed = 0; g.free = false; yield return new WaitForSeconds(1.5f); yield return shot($"ramp{c0}-a"); g.free = true; g.cam.fieldOfView = 55; g.cam.transform.position = P(q - d * 45, 24); g.cam.transform.LookAt(P(q + d * 12, 0)); yield return null; yield return null; yield return shot($"ramp{c0}-b"); g.free = false; c0++;
            }
            Debug.Log("SHOT 测完"); Application.Quit(); yield break;
        }
        var me = g.me; foreach (var c in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(s => s.clip).Where(c => c).GroupBy(c => c.name).Select(q => q.First())) if (c.loadType == AudioClipLoadType.DecompressOnLoad) Dump(c);
        me.car = 2; me.veh = Veh.Car; me.carPos = g.city.RoadSpot(me.pos, out me.carYaw); var home = me.pos = me.carPos; float yaw0 = me.carYaw; g.enabled = false; const float dt = 1 / 60f;
        void Step(Ctl c) { me.energy = 100; me.Step(dt, c); me.pos = me.carPos = home; }
        bool quick = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tun") >= 0; for (int k = 0; k < Life.Cars.Length && !quick; k++)
        {
            if (!Life.Has(k)) continue; me.model = k; me.speed = 0; float t100 = 0, back = 0, dist = 0, rollMax = 0, dipMax = 0, slipMax = 0; while (me.speed < 60 / 3.6f && t100 < 30) { Step(new Ctl { gas = 1 }); t100 += dt; dipMax = Mathf.Min(dipMax, me.dip); }
            while (me.speed > 0.1f && back < 20) { Step(new Ctl { brake = true }); back += dt; dist += me.speed * dt; } float dipB = me.dip; me.speed = 14; float y0 = me.carYaw, tt = 0, turned = 0; while (tt < 2) { Step(new Ctl { turn = 1, gas = 0.5f }); tt += dt; turned += Mathf.Abs(Mathf.DeltaAngle(y0, me.carYaw)); y0 = me.carYaw; rollMax = Mathf.Max(rollMax, Mathf.Abs(me.roll)); }
            me.speed = 16; tt = 0; while (tt < 1.2f) { Step(new Ctl { turn = 1, brake = true }); tt += dt; slipMax = Mathf.Max(slipMax, Mathf.Abs(me.slip)); } Debug.Log($"SHOT 手感 {Life.Cars[k].name}: 0-60公里 {t100:0.0}秒 60刹停 {dist:0.0}米 弯道两秒转 {turned:0}度 侧倾 {rollMax:0.0} 抬头 {dipMax:0.0} 甩尾 {slipMax:0}度");
            for (int i = 0; i < 240; i++) Step(new Ctl { brake = true });
        }
        g.enabled = true; me.carYaw = yaw0; me.speed = 0; Weather.Hour = 22; Weather.Pour = 0;
        foreach (int k in new[] { 4, 1, 10, 11, 12, 13, 14, 15 }) { if (!Life.Has(k) || quick && k != 10) continue; me.model = k; foreach (int m in new[] { 1, 2 }) { g.lampMode = m; g.free = false; yield return new WaitForSeconds(k == 4 && m == 1 ? 3 : 1); g.free = true; var f = Quaternion.Euler(0, me.carYaw, 0); var o = new Vector3(me.carPos.x, 0, me.carPos.y); g.cam.fieldOfView = 50; g.cam.transform.position = o + f * new Vector3(2.6f, 1.5f, 6); g.cam.transform.LookAt(o + Vector3.up * 0.6f); yield return null; yield return null; yield return shot($"lamp-{k}-{m}"); } } g.free = false; g.lampMode = 0;
        // 隧道里面：专拍岔口和接口，相机沿着路面往后退，不会站到墙里
        int n = 0; me.veh = default; foreach (var spot in new[] { new Vector2(197, -470), new Vector2(2034, -34), new Vector2(1700, -300), new Vector2(439, -137) })
        {
            me.speed = 0; me.alt = 0; me.veh = default; me.travel(spot, "测"); float w = 0; while (w < 6) { w += Time.deltaTime; yield return null; } me.veh = Veh.Car; var c = g.city;
            var ends = c.decks.Where(r => r.y.Min() < -6 && r.len > 34).SelectMany(r => new[] { (r, end: false), (r, end: true) }).Select(q => { int k = q.end ? q.r.p.Count - 1 : 0; return (q.r, q.end, at: q.r.p[k], y: q.r.y[k], n: c.decks.Count(o => o != q.r && (o.a == (q.end ? q.r.b : q.r.a) || o.b == (q.end ? q.r.b : q.r.a)))); }).Where(q => q.n > 0 && q.y < -5.5f && q.at.magnitude < 460).OrderByDescending(q => q.n > 1 ? 1 : 0).ThenBy(q => (q.at + c.org - spot).magnitude).Take(3).ToList();
            Debug.Log($"SHOT 站 {spot} 原点 {c.org} 接口 {ends.Count}");
            foreach (var q in ends)
            {
                // 从离接口 26 米处看过去
                (Vector2 p, float y) S(float back) { float t = Mathf.Clamp(back, 0, q.r.len - 0.5f); if (q.end) t = q.r.len - t; float t0 = t; for (int i = 1; i < q.r.p.Count; i++) { float L = (q.r.p[i] - q.r.p[i - 1]).magnitude; if (t <= L || i == q.r.p.Count - 1) return (Vector2.Lerp(q.r.p[i - 1], q.r.p[i], L < 0.01f ? 0 : t / L), City.High(q.r, t0)); t -= L; } return (q.at, q.y); }
                var car = S(20); var to = S(12); var eye = S(27.5f); var d = (to.p - car.p).normalized; me.alt = car.y; me.pos = me.carPos = car.p; me.carYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; me.speed = 0; g.free = false; yield return new WaitForSeconds(0.8f); g.free = true; g.cam.fieldOfView = 66; g.cam.transform.position = new Vector3(eye.p.x, eye.y + 2.4f, eye.p.y); g.cam.transform.LookAt(new Vector3(q.at.x, q.y + 1.6f, q.at.y)); yield return null; yield return null; Debug.Log($"SHOT 隧道 {n} 接口 {(q.end ? q.r.b : q.r.a)} 在 {q.at + c.org} 岔 {q.n} 深 {q.y:0.0}"); yield return shot($"tun-{n++}"); g.free = false;
            }
        }
        Debug.Log("SHOT 测完"); Application.Quit();
    }
}
