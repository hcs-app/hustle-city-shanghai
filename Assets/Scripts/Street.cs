using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 街上的车流和路人。只在主角附近活动，走远了就换个地方重新出现。
public class Street
{
    class Car { public Transform t; public Road r; public int dir, lane; public float at, v, yaw, jam, y, tilt, off = 99, cool, turn, blink; public Road nxt; public int nd; public GameObject stop, left, right; public Vector2 pos, kick; public float spin, daze, harm; public int pass = -1; public bool bus; public float L = 2.4f, dwell; public Vector2 served = Vector2.one * 1e6f; }
    class Walker { public Person p; public List<Vector2> path; public int at; public Vector2 pos; public float yaw, v, want, stop, hurt, nerve = 1, run, down, wait; public Vector2 flee, slide; public Walker mate; }
    City c; readonly Life me; readonly List<Car> cars = new List<Car>(); readonly List<Walker> people = new List<Walker>(); readonly System.Random rng = new System.Random(3); readonly Dictionary<int, List<Road>> at = new Dictionary<int, List<Road>>(); List<Vector3> solids;
    // ───── 抢车和追车 ─────
    class Cop { public float stun; public Vector2 kick; public Transform t; public GameObject red, blue; public Vector2 pos; public float yaw, v, find; public List<Vector2> path; public int at; public System.Threading.Tasks.Task<List<Vector2>> job; }
    readonly List<Cop> cops = new List<Cop>(); public World world; public System.Action<Transform> given; float lost, near, grace, clock; public float Siren { get; private set; }
    Car near1; House near2;
    bool CanTake() { near1 = null; near2 = null; if (me.riding) return false; float b = 3.1f; foreach (var q in cars) { float d = (q.pos - me.pos).magnitude; if (!q.bus && d < b && q.v < 5 && Mathf.Abs(q.y) < 0.3f) { b = d; near1 = q; } } foreach (var h in c.parked) if (h.kind == 10) { float d = (new Vector2(h.x, h.z) - me.pos).magnitude; if (d < b) { b = d; near2 = h; near1 = null; } } return near1 != null || near2 != null; }
    void Take()
    {
        if (!CanTake()) return;
        if (near1 != null)
        {
            var q = near1; var side = new Vector2(-Mathf.Cos(q.yaw * Mathf.Deg2Rad), Mathf.Sin(q.yaw * Mathf.Deg2Rad)); int k = cars.IndexOf(q); var t = Vehicles.MakeCar(Vehicles.Paints[rng.Next(6)], rng.Next(3) == 0, true); t.SetParent(q.t.parent, false); World.Blob(t, 2.6f, 5.4f); var n = new Car { t = t, r = q.r }; cars[k] = n; Drop(n, 90); given(q.t);
            var w = people.OrderByDescending(o => (o.pos - me.pos).sqrMagnitude).First(); w.pos = q.pos + side * 2.2f; c.Push(ref w.pos, 0.3f); w.path = null; w.stop = 6; w.hurt = 4; w.yaw = q.yaw + 90; shout?.Invoke(w.pos, new[] { "抢车啦！来人啊！", "我的车！你给我下来！", "报警！快报警！" }[rng.Next(3)]); me.Steal(q.pos, q.yaw, true);
        }
        else { var h = near2; var t = world.parked[h]; world.parked.Remove(h); c.Unpark(h); given(t); me.Steal(new Vector2(h.x, h.z), -h.r * Mathf.Rad2Deg, rng.NextDouble() < 0.4); }
        lost = near = 0; grace = 5;
    }
    void Chase(float dt)
    {
        clock += dt; Siren = 0; if (me.wanted <= 0) { foreach (var q in cops) if (q.t.gameObject.activeSelf && (q.pos - me.pos).magnitude > 70) q.t.gameObject.SetActive(false); else { q.red.SetActive(false); q.blue.SetActive(false); } if (cops.Count > 0 && cops.All(q => !q.t.gameObject.activeSelf)) { foreach (var q in cops) Object.Destroy(q.t.gameObject); cops.Clear(); } return; }
        if ((grace -= dt) > 0) return;
        while (cops.Count < 2) { var t = Vehicles.MakePatrol(out var a, out var b); World.Blob(t, 2.6f, 5.4f); var q = new Cop { t = t, red = a, blue = b }; for (int k = 0; k < 40; k++) { float g = Rnd(0, 6.283f); q.pos = c.RoadSpot(me.pos + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * Rnd(80, 130), out q.yaw); float d = (q.pos - me.pos).magnitude; if (d > 60 && d < 170 && cops.All(o => (o.pos - q.pos).magnitude > 15)) break; } cops.Add(q); }
        float min = 1e9f; foreach (var q in cops)
        {
            if (!q.t.gameObject.activeSelf) q.t.gameObject.SetActive(true); float d = (q.pos - me.pos).magnitude; min = Mathf.Min(min, d); bool on = Mathf.Repeat(clock + cops.IndexOf(q) * 0.2f, 0.5f) < 0.25f; q.red.SetActive(on); q.blue.SetActive(!on);
            if (q.job != null && q.job.IsCompleted) { q.path = q.job.Result; q.at = 1; q.job = null; } if ((q.find -= dt) <= 0 && q.job == null) { q.find = 0.8f; Vector2 a = q.pos, b = me.pos; q.job = System.Threading.Tasks.Task.Run(() => c.Path(a, b, true)); }
            Vector2 aim = me.pos; if (d > 9 && q.path != null) { while (q.at < q.path.Count - 1 && (q.path[q.at] - q.pos).magnitude < 3.5f) q.at++; aim = q.path[Mathf.Min(q.at, q.path.Count - 1)]; } var to = aim - q.pos; float off = Mathf.DeltaAngle(q.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg), vmax = d < 4.8f || to.magnitude < 1.5f ? 0 : Mathf.Abs(off) > 50 ? 3.5f : Mathf.Abs(off) > 20 ? 8 : d < 14 ? Mathf.Max(5, Mathf.Abs(me.speed) + 1.5f) : 14.5f; foreach (var o in cops) if (o != q && (o.pos - q.pos).magnitude < 6 && cops.IndexOf(o) < cops.IndexOf(q)) vmax = Mathf.Min(vmax, 2);
            if ((q.stun -= dt) > 0) { vmax = q.v = 0; q.pos += q.kick * dt; q.kick = Vector2.MoveTowards(q.kick, Vector2.zero, 7 * dt); } q.v = Mathf.MoveTowards(q.v, vmax, (vmax < q.v ? 12 : 5) * dt); q.yaw += Mathf.Clamp(off, -60, 60) * Mathf.Min(1, q.v * 0.4f) * 2.6f * dt; q.pos += new Vector2(Mathf.Sin(q.yaw * Mathf.Deg2Rad), Mathf.Cos(q.yaw * Mathf.Deg2Rad)) * q.v * dt; c.Push(ref q.pos, 1.0f); q.t.SetPositionAndRotation(new Vector3(q.pos.x, 0, q.pos.y), Quaternion.Euler(0, q.yaw, 0));
        }
        Siren = Mathf.Clamp01(1 - min / 120); near = Mathf.Abs(me.alt) < 2 && min < 6.5f && Mathf.Abs(me.speed) < 2.5f ? near + dt : Mathf.Max(0, near - dt); lost = min > 75 ? lost + dt : 0; me.wanted = Mathf.Clamp(1 - lost / 12, 0.01f, 1); me.hold = near / 2; if (near > 2) { near = 0; me.Bust(); } else if (lost > 12) me.Lose();
    }

    public System.Action<Vector2, string> shout; float Rnd(float a, float b) => a + (b - a) * (float)rng.NextDouble();

    public Street(City city, Life life, Transform root, List<Vector3> fix)
    {
        c = city; me = life; solids = fix; me.canTake = CanTake; me.take = Take; Net();
        for (int k = 0; k < 32; k++) { bool bus = k % 8 == 7; var t = bus ? Vehicles.MakeBus($"{new[] { 17, 49, 71, 926 }[k / 8]}路") : Vehicles.MakeCar(Vehicles.Paints[k % 6], k % 3 == 0, true); t.SetParent(root, false); World.Blob(t, bus ? 3.4f : 2.6f, bus ? 10.8f : 5.4f); World.Layer(t, 10); var q = new Car { t = t, bus = bus, L = bus ? Vehicles.BusL / 2 : 2.4f }; cars.Add(q); Drop(q, 25); }
        string[] who = { "Male_Adult_01", "Female_Adult_03", "Male_Adult_02", "Female_Adult_12", "Female_Adult_05" };
        for (int k = 0; k < 26; k++) { var w = new Walker { p = Person.Make(who[k % who.Length], root), want = Rnd(0.95f, 1.45f) }; w.nerve = Rnd(0.35f, 1.1f); w.p.phone = k % 4 == 0; if (k % 6 == 5) { w.mate = people[k - 1]; people[k - 1].mate = null; } World.Blob(w.p.transform, 0.95f, 0.95f); World.Layer(w.p.transform, 11); people.Add(w); Spawn(w, 8); }
    }

    void Net() { at.Clear(); foreach (var r in c.roads.Where(r => !r.over || r.y != null)) foreach (int k in new[] { r.a, r.b }) { if (!at.TryGetValue(k, out var l)) at[k] = l = new List<Road>(); l.Add(r); } }
    /// 换到相邻的一块：附近的车和人原地接着走，只有落在外面的才重新安排
    public void Move(City city, World w, Vector2 d)
    {
        c = city; world = w; solids = w.solids; near1 = null; near2 = null; Net();
        foreach (var q in cars) { q.pos -= d; q.nxt = null; var o = q.r; q.r = at.TryGetValue(o.a, out var l) ? l.FirstOrDefault(r => r.a == o.a && r.b == o.b && Mathf.Abs(r.len - o.len) < 0.5f) : null; if (q.r == null) { q.r = o; Drop(q, 60); } }
        foreach (var q in people) { q.pos -= d; q.path = null; if (!c.Free(q.pos)) Spawn(q, 40); } foreach (var q in cops) { q.pos -= d; q.path = null; q.job = null; }
    }

    // ───── 汽车 ─────
    void Drop(Car q, float min)
    {
        Dents.Fix(q.t); q.kick = Vector2.zero; q.spin = q.daze = q.harm = 0;
        for (int k = 0; k < 80; k++) { var l = c.roads; var r = l[rng.Next(l.Count)]; if (r.over && r.y == null || r.cls > 4 || r.len < 8 || q.bus && k < 70 && (r.cls < 2 || r.cls > 3 || r.len < 50 || r.y != null)) continue; q.dwell = 0; q.off = 99; q.nxt = null; q.r = r; q.lane = q.bus ? Mathf.Max(1, r.lanes) - 1 : rng.Next(Mathf.Max(1, r.lanes)); q.dir = r.one || rng.Next(2) == 0 ? 1 : -1; q.at = Rnd(0, r.len); if (r.y == null && !c.Link(r) && c.signals.TryGetValue(q.dir > 0 ? r.b : r.a, out var sg) && (q.dir > 0 ? r.len - q.at : q.at) < sg.trim + 26) continue; q.pass = -1; var p = Lane(q, 0); float d = (p - me.pos).magnitude; if (d < min || d > 260 || cars.Any(o => o != q && (o.pos - p).magnitude < 4.2f + q.L + o.L)) continue; q.off = 99; q.nxt = null; p = Lane(q, 0); q.pos = p; q.y = City.High(r, q.at); var a = Lane(q, 3) - p; q.yaw = Mathf.Atan2(a.x, a.y) * Mathf.Rad2Deg; q.v = 6; q.jam = 0; return; }
    }
    static Vector2 On(Road r, float s, out Vector2 d) { s = Mathf.Clamp(s, 0, r.len); d = Vector2.up; for (int i = 1; i < r.p.Count; i++) { var e = r.p[i] - r.p[i - 1]; float L = e.magnitude; if (L < 0.01f) continue; d = e / L; if (s <= L || i == r.p.Count - 1) return r.p[i - 1] + d * Mathf.Min(s, L); s -= L; } return r.p[0]; }
    static float Offset(Road r, int lane) { int ln = Mathf.Min(lane, r.lanes - 1); return r.one ? (ln + 0.5f) * 3.4f - r.lanes * 1.7f : r.lanes < 2 ? Mathf.Min(r.half - 1.7f, 1.9f) : (ln + 0.5f) * 3.35f; }
    /// 自己车道上往前 ahead 米的点；过了路口就接到下一条路上
    Vector2 Lane(Car q, float ahead)
    {
        float s = q.at + ahead * q.dir, over = q.dir > 0 ? s - q.r.len : -s; if (over > 0 && q.nxt != null) { var g = On(q.nxt, q.nd > 0 ? over : q.nxt.len - over, out var e); e *= q.nd; return g + new Vector2(e.y, -e.x) * Offset(q.nxt, q.lane); }
        var p = On(q.r, s, out var d); d *= q.dir; if (over > 0) p += d * over; return p + new Vector2(d.y, -d.x) * (q.off > 90 ? Offset(q.r, q.lane) : q.off);
    }
    /// 提前想好下一个路口往哪走，好打灯、并线、减速
    void Choose(Car q)
    {
        int n = q.dir > 0 ? q.r.b : q.r.a; var go = at.TryGetValue(n, out var l) ? l.Where(r => r != q.r && r.len > 3 && (r.a == n || !r.one)).ToList() : new List<Road>(); q.turn = 0; if (go.Count == 0) return; On(q.r, q.dir > 0 ? q.r.len : 0, out var d0); d0 *= q.dir; float best = -99;
        foreach (var r in go) { bool fw = r.a == n; On(r, fw ? 0 : r.len, out var d1); d1 *= fw ? 1 : -1; float dot = Vector2.Dot(d0, d1), v = dot + Rnd(0, 0.95f) - (dot < -0.8f ? 3 : 0) - (r.cls > q.r.cls + 1 ? 0.35f : 0) - (q.bus && (r.y != null || r.cls > 3) ? 1.6f : 0); if (v > best) { best = v; q.nxt = r; q.nd = fw ? 1 : -1; q.turn = -Vector2.SignedAngle(d0, d1); } }
    }
    public static bool Tell; public float signalT; int ranRed, stopsMade; public Transform Bus => cars.Where(q => q.bus).OrderBy(q => (q.pos - me.pos).sqrMagnitude).First().t; public string Stats() { int stop = cars.Count(q => q.v < 0.3f), hit = 0; for (int i = 0; i < cars.Count; i++) for (int j = i + 1; j < cars.Count; j++) if ((cars[i].pos - cars[j].pos).magnitude < 1.7f && Mathf.Abs(cars[i].y - cars[j].y) < 2) hit++; return $"车{cars.Count} 停着{stop} 最久{cars.Max(q => q.jam):0}秒 均速{cars.Average(q => q.v) * 3.6f:0}km/h 重叠{hit} 闯红灯{ranRed} 公交靠站{stopsMade} 桥上{cars.Count(q => q.y > 2)} 灯{c.signals.Count}"; }

    void Drive(Car q, float dt)
    {
        if (q.kick.sqrMagnitude > 0.05f || Mathf.Abs(q.spin) > 4) { Slide(q, dt); return; } if (q.daze > 0) { q.daze -= dt; q.v = 0; bool hz = Mathf.Repeat(clock, 0.7f) < 0.38f; Lamp(q, true, hz, hz); if (q.daze <= 0) { if ((q.pos - me.pos).magnitude > 60 && (q.harm > 0.7f || q.jam > 20)) Drop(q, 110); else if (q.harm > 0.7f) q.daze = 15; else Rejoin(q); } return; }
        var f = new Vector2(Mathf.Sin(q.yaw * Mathf.Deg2Rad), Mathf.Cos(q.yaw * Mathf.Deg2Rad)); float gap = 99, lead = 99, sight = 18 + q.v * 2.2f; if (q.nxt == null) Choose(q);
        void See(Vector2 p, float r, float y, float v, float ext = 0) { if (Mathf.Abs(y - q.y) > 2.5f) return; var d = p - q.pos; float x = Vector2.Dot(d, f), side = Mathf.Abs(d.x * f.y - d.y * f.x); if (x > 0 && x < sight + ext && side < (q.bus ? 1.3f : 1.05f) + r && x - q.L - r - ext < gap) { gap = x - q.L - r - ext; lead = v; } }
        See(me.pos, me.driving ? 2.2f : 0.5f, me.alt, me.riding ? me.speed * Mathf.Cos((me.yaw - q.yaw) * Mathf.Deg2Rad) : 0); foreach (var w in people) if ((w.pos - q.pos).sqrMagnitude < 900) See(w.pos, 0.5f, 0, 0);
        foreach (var o in cars) if (o != q && (o.pos - q.pos).sqrMagnitude < 3600) { float a = Mathf.Abs(Mathf.DeltaAngle(o.yaw, q.yaw)); if (q.jam > 9 && a > 35 && (o.jam < q.jam || o.jam == q.jam && cars.IndexOf(o) > cars.IndexOf(q))) continue; if (a > 140) continue; float ex = o.L - 2.4f; if (a > 45) See(o.pos, 1.7f + ex, o.y, o.v * Mathf.Cos(a * Mathf.Deg2Rad), -ex); else See(o.pos, o.bus ? 1.25f : 1.0f, o.y, o.v * Mathf.Cos(a * Mathf.Deg2Rad), ex); if (a <= 45 && lead < 99 && gap < 98 && gap > 1.4f && (o.pos - q.pos).magnitude < gap + 4 + ex + q.L - 2.4f) gap -= 1.4f; }
        float rest = q.dir > 0 ? q.r.len - q.at : q.at, cruise = q.r.cls == 0 ? 20 : q.r.cls == 1 ? 17 : q.r.cls == 2 ? 13 : q.r.cls == 3 ? 10.5f : 8; bool link = c.Link(q.r); int node = q.dir > 0 ? q.r.b : q.r.a;
        // 公交车：到站靠边停几秒
        if (q.bus && world != null && q.r.y == null)
        {
            if (q.dwell > 0) { q.dwell -= dt; gap = Mathf.Min(gap, 0.3f); lead = 0; q.jam = 0; q.blink = 1; }
            else foreach (var st in world.stations) { if (st.metro || (st.at - q.served).sqrMagnitude < 1) continue; var d = st.at - q.pos; float x = Vector2.Dot(d, f), side = Vector2.Dot(d, new Vector2(f.y, -f.x)); if (x < -3 || x > 45 || side < 1 || side > 6.5f || Vector2.Dot(st.n, new Vector2(f.y, -f.x)) > -0.8f) continue; float to2 = x - 1.5f; if (to2 < 1.2f && q.v < 1.2f || to2 < 0.3f) { q.dwell = Rnd(5, 9); q.served = st.at; stopsMade++; } else if (to2 + 1.8f < gap) { gap = to2 + 1.8f; lead = 0; } break; }
        }
        // 红灯停在停止线后；黄灯来得及就停
        if (rest < 80 && !link && q.r.y == null && c.signals.TryGetValue(node, out var g)) { float line = rest - g.trim - 7.8f; if (line > (q.v < 2.5f ? -7 : -2)) { On(q.r, q.dir > 0 ? q.r.len : 0, out var d); int st = g.State(d * q.dir, signalT); if (st == 2) q.pass = -1; else if (st == 1 && line <= q.v * q.v / 7 && q.v > 3) q.pass = g.id; if (st != 2 && q.pass != g.id && line + 1.8f < gap) { gap = Mathf.Max(0.3f, line + 1.8f); lead = 0; } } }
        else if (rest < 80 && q.r.y == null && q.nxt != null && q.nxt.y == null && !c.Link(q.nxt) && c.signals.TryGetValue(q.nd > 0 ? q.nxt.b : q.nxt.a, out var g3) && q.nxt.len < g3.trim + 12 && !(link && rest < q.r.len - 2))
        {
            float line = rest - q.r.half - 3; On(q.nxt, q.nd > 0 ? q.nxt.len : 0, out var d); int st = g3.State(d * q.nd, signalT); if (st == 2) q.pass = -1; else if (st == 1 && line <= q.v * q.v / 7 && q.v > 3) q.pass = g3.id; if (line > -2 && st != 2 && q.pass != g3.id && line + 1.8f < gap) { gap = Mathf.Max(0.3f, line + 1.8f); lead = 0; }
        }
        float A = Mathf.Abs(q.turn); if (rest < 26 && A > 28) cruise = Mathf.Min(cruise, Mathf.Max(A > 60 ? 5.2f : 7.5f, Mathf.Sqrt(27 + 3.5f * Mathf.Max(0, rest - 6))));
        // 前车慢就换到空着的车道；转弯前先靠过去
        q.cool -= dt; int want = q.lane; if (q.r.lanes > 1 && q.cool <= 0) { if (q.bus) want = q.r.lanes - 1; else if (rest < 90 && rest > 22 && A > 40) want = q.turn > 0 ? q.r.lanes - 1 : 0; else if (gap < 10 + q.v * 1.3f && lead < cruise * 0.6f && lead > 0.5f && rest > 60) want = q.lane > 0 && rng.Next(2) == 0 || q.lane >= q.r.lanes - 1 ? q.lane - 1 : q.lane + 1; want = Mathf.Clamp(q.lane + System.Math.Sign(want - q.lane), 0, q.r.lanes - 1); if (want != q.lane) { bool clear = !cars.Any(o => o != q && o.r == q.r && o.dir == q.dir && o.lane == want && Mathf.Abs(o.at - q.at) < 4.2f + q.L + o.L + q.v * 0.5f); if (clear) { q.blink = (want > q.lane ? 1 : -1) * 2.5f; q.lane = want; q.cool = 5; } else q.cool = 0.7f; } }
        if (q.off > 90) q.off = Offset(q.r, q.lane); q.off = Mathf.MoveTowards(q.off, Offset(q.r, q.lane), Mathf.Min(1.7f, q.v * 0.3f) * dt);
        var aim = Lane(q, (q.bus ? 5.2f : 3.6f) + q.v * 0.5f) - q.pos; float to = Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(q.yaw, to); if (Mathf.Abs(off) > 14) cruise = Mathf.Min(cruise, 5.5f);
        // 跟车：离得越近、比前车快得越多，刹得越重
        float space = 1.8f + q.v * 1.15f + q.v * (q.v - Mathf.Min(lead, 30)) / 6, acc = Mathf.Clamp(2.3f * (1 - Mathf.Pow(q.v / cruise, 4) - (gap < 98 ? Mathf.Pow(Mathf.Max(1.8f, space) / Mathf.Max(gap, 0.3f), 2) : 0)), -9, 2.3f); q.v = Mathf.Max(0, q.v + acc * dt); if (q.v < 0.15f && acc < 0) q.v = 0; q.jam = q.v < 0.3f ? q.jam + dt : 0;
        q.yaw += Mathf.Clamp(off, -70, 70) * Mathf.Min(1, q.v * 0.42f) * dt * 1.9f; q.pos += f * q.v * dt; q.at += q.v * dt * q.dir; { float s0 = Mathf.Clamp(q.at, 0, q.r.len); q.tilt = q.r.y == null ? 0 : Mathf.Atan((City.High(q.r, Mathf.Clamp(q.at + 2 * q.dir, 0, q.r.len)) - City.High(q.r, Mathf.Clamp(q.at - 2 * q.dir, 0, q.r.len))) / 4) * Mathf.Rad2Deg; q.y = Mathf.MoveTowards(q.y, City.High(q.r, s0), (1 + q.v * 0.2f) * dt); }
        // 灯：刹车、转向
        q.blink = Mathf.MoveTowards(q.blink, 0, dt); float bl = rest < 38 && A > 35 ? q.turn : q.blink; bool tick = Mathf.Repeat(clock, 0.7f) < 0.38f; Lamp(q, acc < -0.9f || q.v < 0.3f, bl < 0 && tick, bl > 0 && tick);
        if (q.dir > 0 ? q.at > q.r.len : q.at < 0)
        {
            if (q.nxt == null) { Drop(q, 90); return; } if (!link && c.signals.TryGetValue(node, out var g2) && q.r.y == null) { On(q.r, q.dir > 0 ? q.r.len : 0, out var d); if (g2.State(d * q.dir, signalT) == 0 && g2.State(d * q.dir, signalT - 5) == 0 && q.v > 4) { ranRed++; if (Tell) Debug.Log($"SHOT 红灯 路长{q.r.len:0} 级{q.r.cls} 停线边{g2.trim:0.0} 速{q.v:0.0} 下一条{q.nxt.len:0} 车道{q.r.lanes}"); } }
            float over = q.dir > 0 ? q.at - q.r.len : -q.at; var was = q.r; q.r = q.nxt; q.dir = q.nd; q.at = q.dir > 0 ? over : q.r.len - over; q.nxt = null; q.lane = Mathf.Min(q.lane, q.r.lanes - 1); q.off = Offset(q.r, q.lane);
        }
        if ((q.pos - me.pos).magnitude > 290 || q.jam > 50 && (q.pos - me.pos).magnitude > 60) Drop(q, 110);
    }
    // ───── 撞车 ─────
    static Vector2 F(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)); static float X(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x; const float M = 1450;
    public System.Action<Vector3, Vector3, float> dent; public System.Action<Vector3, float> sparks; public int crashes, falls;
    /// 两辆车最近的一对圆（每辆车前中后三个）
    static float Near(Vector2 a, float ya, Vector2 b, float yb, out Vector2 at) { float m = 99; at = a; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { Vector2 p = a + F(ya) * i * 1.4f, q = b + F(yb) * j * 1.4f; float d = (p - q).magnitude; if (d < m) { m = d; at = (p + q) / 2; } } return m; }
    /// 给车一个冲量：撞偏了就会打转
    void Shoved(Car q, Vector2 at, Vector2 j) { if (q.bus) j *= 0.14f; if (q.kick == Vector2.zero) q.kick = F(q.yaw) * q.v; q.v = 0; q.kick += j / M; q.spin = Mathf.Clamp(q.spin - X(at - q.pos, j) / (M * 1.9f) * Mathf.Rad2Deg, -260, 260); float hit = j.magnitude / M; q.harm = Mathf.Min(1, q.harm + Mathf.Max(0, hit - 1.5f) * 0.05f); Dents.Hit(q.t, new Vector3(at.x, q.y + 0.62f, at.y), new Vector3(j.x, 0, j.y).normalized, hit * 0.035f); q.daze = Mathf.Max(q.daze, 2.5f + hit * 0.6f); }
    void Smash()
    {
        if (me.smash == null) return; var v = me.smash.Value; var n = me.smashN; var at = me.smashAt; me.smash = null; float hit = -Vector2.Dot(v, n); Car who = null; float best = 2.3f; foreach (var q in cars) if (Mathf.Abs(q.y - me.alt) < 2.2f && Vector2.Dot(q.pos - me.pos, n) < 0) for (int e = q.bus ? -1 : 0; e <= (q.bus ? 1 : 0); e++) { float d = Near(me.pos, me.yaw, q.pos + F(q.yaw) * e * 2.9f, q.yaw, out var p) - (q.bus ? 0.25f : 0); if (d < best) { best = d; who = q; at = p; } }
        if (who != null)
        {
            var vq = who.kick != Vector2.zero ? who.kick : F(who.yaw) * who.v; float rel = Vector2.Dot(v - vq, -n); if (rel > 0.4f) { float J = 1.18f * rel / (1 / me.Weight + 1 / M); Shoved(who, at, -n * J); var mine = v + n * J / me.Weight; me.speed = Vector2.Dot(mine, F(me.yaw)); me.twist = Mathf.Clamp(me.twist - X(at - me.pos, n * J) / (me.Weight * 2.2f) * Mathf.Rad2Deg, -110, 110); hit = rel; crashes++; if (rel > 3) shout?.Invoke(who.pos, rel > 9 ? "我的车！全毁了！" : new[] { "侬哪能开车的！", "哎！撞到我了！", "下来下来，看看撞成啥样了" }[rng.Next(3)]); if (rel > 12 && me.wanted <= 0) { me.wanted = 1; lost = near = 0; grace = 5; me.say?.Invoke("撞得太重，有人报警了"); } }
        }
        else foreach (var q in cops) if (q.t.gameObject.activeSelf && Near(me.pos, me.yaw, q.pos, q.yaw, out var p) < 2.4f && Vector2.Dot(q.pos - me.pos, n) < 0) { q.kick = -n * hit * 0.6f; q.stun = 0.8f + hit * 0.08f; q.v = 0; Dents.Hit(q.t, new Vector3(p.x, 0.62f, p.y), new Vector3(-n.x, 0, -n.y), hit * 0.03f); at = p; break; }
        if (hit > 2) { dent?.Invoke(new Vector3(at.x, me.alt + 0.62f, at.y), new Vector3(n.x, 0, n.y), hit * 0.022f); sparks?.Invoke(new Vector3(at.x, me.alt + 0.6f, at.y), hit); } if (hit > 6) Panic(at, hit);
    }
    void Slide(Car q, float dt)
    {
        q.pos += q.kick * dt; q.yaw += q.spin * dt; float v = q.kick.magnitude, side = Mathf.Abs(X(F(q.yaw), q.kick)) / Mathf.Max(v, 0.1f); q.kick = Vector2.MoveTowards(q.kick, Vector2.zero, Mathf.Lerp(3.5f, 7.5f, side) * dt); q.spin = Mathf.MoveTowards(q.spin * Mathf.Exp(-1.1f * dt), 0, 40 * dt); Vector2 n = Vector2.zero; if (Mathf.Abs(q.y) > 0.6f) n = c.Rail(ref q.pos, q.y, 1); else for (int k = -1; k <= 1; k += 2) { var e = q.pos + F(q.yaw) * k * 1.4f; var e0 = e; var h = c.Push(ref e, 0.92f); if (h != Vector2.zero) { q.pos += e - e0; n = h; } }
        if (n != Vector2.zero) { float h = -Vector2.Dot(q.kick, n); if (h > 0) { if (h > 2.5f) { Dents.Hit(q.t, new Vector3(q.pos.x - n.x, q.y + 0.6f, q.pos.y - n.y), new Vector3(n.x, 0, n.y), h * 0.03f); sparks?.Invoke(new Vector3(q.pos.x - n.x, q.y + 0.6f, q.pos.y - n.y), h); q.harm = Mathf.Min(1, q.harm + h * 0.03f); } q.kick += n * h * 1.25f; q.spin *= 0.6f; } }
        // 连环撞
        foreach (var o in cars) if (o != q && Mathf.Abs(o.y - q.y) < 2 && (o.pos - q.pos).sqrMagnitude < 25 && Near(q.pos, q.yaw, o.pos, o.yaw, out var at) < 1.85f) { var to = (o.pos - q.pos).normalized; var vo = o.kick != Vector2.zero ? o.kick : F(o.yaw) * o.v; float rel = Vector2.Dot(q.kick - vo, to); if (rel > 0.5f) { float J = 1.15f * rel * M / 2; Shoved(o, at, to * J); q.kick -= to * J / M; if (rel > 3) sparks?.Invoke(new Vector3(at.x, q.y + 0.6f, at.y), rel); } q.pos -= to * 0.04f; }
        Lamp(q, true, false, false); if (q.kick.sqrMagnitude <= 0.05f && Mathf.Abs(q.spin) <= 4) { q.kick = Vector2.zero; q.spin = 0; q.v = 0; }
    }
    /// 缓过来以后重新开回自己的车道
    void Rejoin(Car q) { float best = 1e9f, at = q.at; for (float x = 0; x <= q.r.len; x += 1) { float d = (On(q.r, x, out _) - q.pos).sqrMagnitude; if (d < best) { best = d; at = x; } } q.at = at; var o = On(q.r, at, out var e); if (!q.r.one && Vector2.Dot(e * q.dir, F(q.yaw)) < -0.3f) q.dir = -q.dir; e *= q.dir; q.off = Mathf.Clamp(Vector2.Dot(q.pos - o, new Vector2(e.y, -e.x)), -q.r.half, q.r.half); q.nxt = null; q.jam = 0; if (best > 200) Drop(q, 60); }
    /// 出事了：近的人跑开，远一点的掏手机围观
    void Panic(Vector2 at, float hit) { foreach (var w in people) { var d = w.pos - at; float L = d.magnitude; if (w.down > 0 || L > 30) continue; w.path = null; if (L < 11) { w.flee = d.normalized; w.run = Rnd(2, 4); w.stop = Rnd(3, 6); } else { w.stop = Rnd(6, 14); w.p.phone = true; w.yaw = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg; } } }
    float honkT; public void Honk() { if (clock < honkT) return; honkT = clock + 0.8f; var f = F(me.yaw); foreach (var w in people) { var d = w.pos - me.pos; float a = Vector2.Dot(d, f), x = -X(f, d); if (w.down <= 0 && a > 0 && a < 16 && Mathf.Abs(x) < 3) { w.flee = new Vector2(f.y, -f.x) * (x >= 0 ? 1 : -1); w.run = Rnd(0.7f, 1.2f); w.stop = 0; } } }
    void Fall(Walker w, Vector2 v) { falls++; float s = v.magnitude; w.slide = v * 0.6f; w.down = 2.6f + s * 0.22f; w.run = 0; w.path = null; w.hurt = 5; w.yaw = Mathf.Atan2(-v.x, -v.y) * Mathf.Rad2Deg; shout?.Invoke(w.pos, new[] { "哎哟！我的腿！", "撞人啦！", "救命啊！" }[rng.Next(3)]); }
    /// 一辆开着的车对行人的威胁：来得及就躲，来不及就被撞倒
    void Threat(Walker w, Vector2 pos, Vector2 vel, bool car, bool mine)
    {
        float v = vel.magnitude; if (v < 2 || w.down > 0) return; var f = vel / v; var d = w.pos - pos; float a = Vector2.Dot(d, f), x = -X(f, d), nose = car ? 2.3f : 0.9f, wide = car ? 1.05f : 0.5f; if (a < -nose || a > nose + v * w.nerve + 1) return;
        if (Mathf.Abs(x) < wide + 0.12f && Mathf.Abs(a) < nose + 0.25f && (car || v > 4)) { Fall(w, vel * 0.8f + new Vector2(f.y, -f.x) * (x >= 0 ? 1.5f : -1.5f)); if (mine) { bool was = me.wanted > 0; me.Knock(v); if (car) me.speed *= 0.9f; else me.speed *= 0.45f; if (!was && me.wanted > 0) { lost = near = 0; grace = 5; } me.bump?.Invoke(Mathf.Min(6, v * 0.5f)); } if (v > 7) Panic(w.pos, v); return; }
        if (Mathf.Abs(x) < wide + 1.0f && w.run <= 0 && a > 0) { w.flee = new Vector2(f.y, -f.x) * (x >= 0 ? 1 : -1); w.run = Rnd(0.6f, 1.0f); w.path = null; if (w.hurt <= 0 && mine) { w.hurt = 4; shout?.Invoke(w.pos, new[] { "看路啊！", "吓死我了！", "开慢点呀！", "侬做啥啦！" }[rng.Next(4)]); } }
    }

    static Material red, amber; void Lamp(Car q, bool stop, bool left, bool right)
    {
        if (!q.stop)
        {
            red ??= Models.Mat("FF1608", 0.4f, 7); amber ??= Models.Mat("FF8A10", 0.4f, 6); var b = new Bounds(new Vector3(0, 0.7f, 0), Vector3.zero); foreach (var m in q.t.GetComponentsInChildren<MeshFilter>()) if (m.name != "Shade" && m.sharedMesh) { var e = m.sharedMesh.bounds; var o = q.t.InverseTransformPoint(m.transform.position); b.Encapsulate(o + e.min); b.Encapsulate(o + e.max); } float X = Mathf.Min(b.extents.x, 0.84f) - 0.2f, F = b.max.z, B = b.min.z;
            GameObject G(string n, params Vector3[] at) { var s = new Shape(); foreach (var p in at) s.Box(n == "Stop" ? red : amber, p, new Vector3(n == "Stop" ? 0.26f : 0.11f, 0.09f, 0.03f)); var g = s.Make(n, q.t); World.Layer(g.transform, 10); return g; }
            q.stop = G("Stop", new Vector3(-X, 0.80f, B), new Vector3(X, 0.80f, B)); q.left = G("Left", new Vector3(-X - 0.1f, 0.68f, B), new Vector3(-X, 0.62f, F)); q.right = G("Right", new Vector3(X + 0.1f, 0.68f, B), new Vector3(X, 0.62f, F));
        }
        void S(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); } S(q.stop, stop); S(q.left, left); S(q.right, right);
    }

    // ───── 路人 ─────
    bool Pick(Vector2 from, float min, float max, out Vector2 p) { for (int k = 0; k < 60; k++) { float a = Rnd(0, 6.283f), d = Rnd(min, max); p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; int i = City.Index(p); if (i >= 0 && c.cell[i] == 2) return true; } p = from; return false; }
    void Spawn(Walker w, float min)
    {
        if (!Pick(me.pos, min, 85, out var p)) return; void Put(Walker q, Vector2 o) { q.pos = o; q.path = null; q.stop = Rnd(0, 5); q.yaw = Rnd(0, 360); q.down = q.run = 0; q.p.fall = 0; q.slide = Vector2.zero; } Put(w, p);
        // 结伴的：面对面站着聊一会儿
        if (w.mate != null) { var m = w.mate; var d = F(w.yaw) * 0.95f; if (c.Free(p + d)) { Put(m, p + d); w.yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; m.yaw = w.yaw + 180; w.stop = m.stop = Rnd(20, 60); w.p.phone = m.p.phone = false; } }
    }
    bool Asphalt(Vector2 p) { int i = City.Index(p); return i >= 0 && c.cell[i] == 3; }
    void Go(Walker w, float dt)
    {
        w.hurt -= dt; float far = (w.pos - me.pos).magnitude; if (far > 110) { Spawn(w, 55); return; } float target = 0, turn = 220;
        if (w.down > 0 || w.p.fall > 0)
        {
            w.down -= dt; w.p.fall = Mathf.MoveTowards(w.p.fall, w.down > 0 ? 1 : 0, (w.down > 0 ? 3.4f : 0.8f) * dt); w.pos += w.slide * dt; w.slide = Vector2.MoveTowards(w.slide, Vector2.zero, 8 * dt); w.v = 0; c.Push(ref w.pos, 0.3f); if (w.p.fall <= 0) { var a = w.pos - me.pos; w.flee = a.normalized; w.run = me.riding && a.magnitude < 12 ? 3 : 0; w.stop = 2; } return;
        }
        if (me.riding && Mathf.Abs(me.alt) < 1) Threat(w, me.pos, F(me.yaw) * me.speed, me.driving, true); foreach (var q in cars) if (Mathf.Abs(q.y) < 1 && (q.pos - w.pos).sqrMagnitude < 200) { if (q.kick != Vector2.zero) Threat(w, q.pos, q.kick, true, false); }
        if (w.down > 0) return; Vector2 f;
        if (w.run > 0) { w.run -= dt; w.yaw = Mathf.MoveTowardsAngle(w.yaw, Mathf.Atan2(w.flee.x, w.flee.y) * Mathf.Rad2Deg, 620 * dt); target = 4.6f; }
        else if (w.stop > 0) w.stop -= dt;
        else if (w.path == null) { if (Pick(w.pos, 18, 55, out var g)) w.path = c.Path(w.pos, g); w.at = 1; if (w.path == null || w.path.Count < 2) { w.path = null; w.stop = 3; } }
        else
        {
            var to = w.path[w.at] - w.pos; if (to.magnitude < 0.6f && ++w.at >= w.path.Count) { w.path = null; w.stop = w.p.phone ? Rnd(5, 16) : Rnd(0, 4); }
            else
            {
                w.yaw = Mathf.MoveTowardsAngle(w.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, turn * dt); target = w.want; f = F(w.yaw); var m = me.pos - w.pos; if (m.magnitude < 1.5f && Vector2.Dot(m, f) > 0) target = 0;
                // 过马路先看车：路边等空档，走上去了就加快几步
                if (Asphalt(w.pos)) target = w.want * 1.35f; else if (Asphalt(w.pos + f * 1.1f) && w.wait < 12) { bool busy = me.driving && Mathf.Abs(me.speed) > 3 && Coming(w.pos, me.pos, F(me.yaw) * me.speed); foreach (var q in cars) if (!busy && Mathf.Abs(q.y) < 1 && q.v > 2 && Coming(w.pos, q.pos, F(q.yaw) * q.v)) busy = true; if (busy) { target = 0; w.wait += dt; } } else w.wait = 0;
            }
        }
        w.v = Mathf.MoveTowards(w.v, target, (target > 3 ? 14 : 3) * dt); w.pos += F(w.yaw) * w.v * dt; c.Push(ref w.pos, 0.3f);
    }
    static bool Coming(Vector2 p, Vector2 at, Vector2 v) { var d = p - at; float s = v.magnitude, a = Vector2.Dot(d, v) / s; return a > 0 && a < s * 3.2f && Mathf.Abs(X(v, d)) / s < 6; }

    public IEnumerable<Vector2> Cops => cops.Where(q => q.t.gameObject.activeSelf && me.wanted > 0).Select(q => q.pos);
    public Vector3? Probe() { var q = cars.Where(o => Mathf.Abs(o.y) < 0.1f && o.v > 3 && o.kick == Vector2.zero && c.Wall(o.pos - F(o.yaw) * 6.5f, 3) > 2).OrderBy(o => (o.pos - me.pos).sqrMagnitude).FirstOrDefault(); return q == null ? (Vector3?)null : new Vector3(q.pos.x, q.pos.y, q.yaw); }
    public Vector2 Victim() { var w = people.Where(o => o.down <= 0 && c.Wall(o.pos - new Vector2(0, 4), 3) > 2 && c.Wall(o.pos, 3) > 1.5f).OrderBy(o => (o.pos - me.pos).sqrMagnitude).FirstOrDefault() ?? people[0]; w.nerve = 0.1f; return w.pos; }
    public Vector2 Down => people.Where(w => w.p.fall > 0).OrderBy(w => (w.pos - me.pos).sqrMagnitude).Select(w => w.pos).DefaultIfEmpty(me.pos).First();
    public string Wreck() => $"被撞的车 {cars.Count(q => q.harm > 0)} 还在滑 {cars.Count(q => q.kick != Vector2.zero)} 停着缓 {cars.Count(q => q.daze > 0)} 坏数字 {cars.Count(q => float.IsNaN(q.pos.x + q.yaw + q.at))}";
    /// 检查用：把主角放到最近的一辆行驶中的车旁边
    public void ToCar() { var q = cars.OrderBy(o => (o.pos - me.pos).sqrMagnitude).First(); me.pos = q.pos + new Vector2(Mathf.Cos(q.yaw * Mathf.Deg2Rad), -Mathf.Sin(q.yaw * Mathf.Deg2Rad)) * 2; }

    public void Step(float dt)
    {
        signalT += dt; if (world != null) foreach (var g in world.signals) { int st = g.s.State(g.d, signalT); if (st != g.now) { g.now = st; for (int k = 0; k < 3; k++) g.on[k].SetActive(k == st); } }
        me.bodies.Clear(); if (Mathf.Abs(me.alt) < 1) foreach (var s in solids) if ((new Vector2(s.x, s.y) - me.pos).sqrMagnitude < 400) me.bodies.Add(s);
        Smash(); foreach (var q in cars) { Drive(q, dt); q.t.SetPositionAndRotation(new Vector3(q.pos.x, q.y, q.pos.y), Quaternion.Euler(-q.tilt, q.yaw, 0)); if ((q.pos - me.pos).sqrMagnitude < 400 && Mathf.Abs(q.y - me.alt) < 2.2f) { var f = new Vector2(Mathf.Sin(q.yaw * Mathf.Deg2Rad), Mathf.Cos(q.yaw * Mathf.Deg2Rad)); for (int k = q.bus ? -3 : -1; k <= (q.bus ? 3 : 1); k++) me.bodies.Add(new Vector3(q.pos.x + f.x * k * 1.4f, q.pos.y + f.y * k * 1.4f, q.bus ? 1.2f : 0.98f)); } }
        Chase(dt); foreach (var q in cops) if (q.t.gameObject.activeSelf && (q.pos - me.pos).sqrMagnitude < 400) for (int k = -1; k <= 1; k++) me.bodies.Add(new Vector3(q.pos.x + Mathf.Sin(q.yaw * Mathf.Deg2Rad) * k * 1.4f, q.pos.y + Mathf.Cos(q.yaw * Mathf.Deg2Rad) * k * 1.4f, 0.95f));
        foreach (var w in people) { Go(w, dt); w.p.speed = w.v; w.p.transform.SetPositionAndRotation(new Vector3(w.pos.x, 0, w.pos.y), Quaternion.Euler(0, w.yaw, 0)); if (Mathf.Abs(me.alt) < 1 && !me.riding && w.down <= 0 && (w.pos - me.pos).sqrMagnitude < 100) me.bodies.Add(new Vector3(w.pos.x, w.pos.y, 0.24f)); }
    }
}
