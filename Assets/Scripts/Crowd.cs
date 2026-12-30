using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 把东西按 12 米一格记下来，找附近的只看几格，不用每次把所有人和车翻一遍
public class Grid
{
    const int N = 64; const float S = 12; readonly int[] head = new int[N * N]; int[] next = new int[128];
    static int K(int x, int z) => (x & (N - 1)) + (z & (N - 1)) * N;
    public void Clear() { for (int i = 0; i < head.Length; i++) head[i] = -1; }
    public void Add(int i, Vector2 p) { if (i >= next.Length) System.Array.Resize(ref next, i * 2 + 1); int k = K(Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(p.y / S)); next[i] = head[k]; head[k] = i; }
    /// 半径 r 以内的格子里都有谁（会多给一点，用的时候再量距离）
    public void Find(Vector2 p, float r, List<int> o) { o.Clear(); int x0 = Mathf.FloorToInt((p.x - r) / S), x1 = Mathf.FloorToInt((p.x + r) / S), z0 = Mathf.FloorToInt((p.y - r) / S), z1 = Mathf.FloorToInt((p.y + r) / S); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int i = head[K(x, z)]; i >= 0; i = next[i]) o.Add(i); }
}

/// 路人：每个人同一时间只处于一种状态，状态之间怎么切换都写在这里
public partial class Street
{
    /// 闲逛、看橱窗、聊天、玩手机、围观、躲车、逃跑、追车、报警、倒地
    enum Mood { Stroll, Shop, Chat, Phone, Gawk, Dodge, Flee, Chase, Report, Down }
    class Walker { public Person p; public Mood mood; public List<Vector2> path; public int at, skip; public Vector2 pos, look, flee, slide; public float yaw, v, aim, want, t, hurt, nerve = 1, wait, lag; public Walker mate, lead; public Shop shop; public bool off; public System.Threading.Tasks.Task<List<Vector2>> job; }
    /// 街上最多多少人
    public static int Most = 150; readonly List<Walker> people = new List<Walker>(); readonly List<int> found = new List<int>(), found2 = new List<int>(); readonly List<Car> loose = new List<Car>(); readonly Grid folkAt = new Grid(), carAt = new Grid(); int tick, paths, waits; public Camera cam;

    void People(Transform root)
    {
        string[] who = { "Male_Adult_01", "Female_Adult_03", "Male_Adult_02", "Female_Adult_12", "Female_Adult_05" }; var pb = new MaterialPropertyBlock();
        for (int k = 0; k < Most; k++)
        {
            var w = new Walker { p = Person.Make(who[k % who.Length], root), want = Rnd(0.95f, 1.45f), nerve = Rnd(0.35f, 1.1f) }; if (k % 6 == 5) w.mate = people[k - 1]; else if (k % 12 == 1) w.lead = people[k - 1];
            // 同一个模型换衣服颜色和身高，不会满街双胞胎
            w.p.transform.localScale = Vector3.one * Rnd(0.94f, 1.05f); if (k >= who.Length) foreach (var r in w.p.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = false; for (int i = 0; i < r.sharedMaterials.Length; i++) if (r.sharedMaterials[i].name.Contains("body")) { r.GetPropertyBlock(pb, i); pb.SetFloat("_Hue", Rnd(0.6f, 5.7f)); pb.SetFloat("_Tone", Rnd(0.62f, 1.35f)); r.SetPropertyBlock(pb, i); } }
            World.Blob(w.p.transform, 0.5f, 0.5f, 0.22f); World.Layer(w.p.transform, 11); people.Add(w); if (k < Wanted) Spawn(w, 8); else Off(w, true);
        }
    }
    /// 这个钟点该有多少人：白天和傍晚最多，深夜少，下雨也少
    int Wanted { get { float h = Mathf.Repeat(Weather.Hour ?? me.clock / 60, 24), k = h < 5 ? 0.25f : h < 8 ? Mathf.Lerp(0.25f, 1, (h - 5) / 3) : h < 21 ? 1 : Mathf.Lerp(1, 0.35f, (h - 21) / 3); return Mathf.RoundToInt(Most * k * (1 - 0.45f * Weather.Rain)); } }
    void Off(Walker w, bool off) { if (w.off == off && w.p.gameObject.activeSelf == !off) return; w.off = off; w.p.gameObject.SetActive(!off); }
    void Set(Walker w, Mood m, float t = 0) { w.mood = m; w.t = t; w.wait = 0; w.p.phone = m == Mood.Phone || m == Mood.Report; if (m != Mood.Stroll) { w.path = null; w.job = null; } }
    void Face(Walker w, Vector2 d, float dt, float turn = 300) { if (d.sqrMagnitude > 0.01f) w.yaw = Mathf.MoveTowardsAngle(w.yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, turn * dt); }

    bool Pick(Vector2 from, float min, float max, out Vector2 p) { for (int k = 0; k < 60; k++) { float a = Rnd(0, 6.283f), d = Rnd(min, max); p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; int i = City.Index(p); if (i >= 0 && c.cell[i] == 2) return true; } p = from; return false; }
    /// 沿街的人行道：旁边几米内就是车道；八成的人在这里活动，其余散在小区里
    bool Kerbside(Vector2 p) { for (float d = 2; d <= 8; d += 2) for (int k = 0; k < 4; k++) if (Asphalt(p + F(k * 90) * d)) return true; return false; }
    bool Walkway(Vector2 from, float min, float max, out Vector2 p) { for (int k = 0; k < 10; k++) if (Pick(from, min, max, out p) && Kerbside(p)) return true; return Pick(from, min, max, out p); }
    readonly List<Shop> fronts = new List<Shop>(); City frontsOf;
    Shop Front(Vector2 p, float min, float max) { if (frontsOf != c) { frontsOf = c; fronts.Clear(); foreach (var s in c.shops) if (s.open && s.street) fronts.Add(s); } if (fronts.Count > 0) for (int k = 0; k < 40; k++) { var s = fronts[rng.Next(fronts.Count)]; float d = (s.at - p).magnitude; if (d > min && d < max) return s; } return null; }
    bool Seen(Vector2 p) { if (!cam) return false; var e = new Vector3(p.x, 1, p.y) - cam.transform.position; float d = e.magnitude; return d < 70 && Vector3.Dot(e, cam.transform.forward) > 0.62f * d; }
    void Spawn(Walker w, float min)
    {
        Vector2 p = me.pos; bool ok = false; for (int k = 0; k < 12 && !ok; k++) { var s = rng.Next(10) < 4 ? Front(me.pos, min, 90) : null; if (s != null) { p = s.at + s.n * Rnd(0.3f, 2.5f) + new Vector2(-s.n.y, s.n.x) * Rnd(-0.5f, 0.5f) * s.width; ok = c.Free(p); } else ok = rng.Next(10) < 8 ? Walkway(me.pos, min, 90, out p) : Pick(me.pos, min, 90, out p); if (ok && min > 20 && Seen(p)) ok = false; } if (!ok) { if (!w.off && (w.pos - me.pos).magnitude > 200) Off(w, true); return; } Off(w, false); void Put(Walker q, Vector2 o) { q.pos = o; Set(q, rng.Next(5) == 0 ? Mood.Phone : Mood.Stroll, Rnd(3, 12)); q.yaw = Rnd(0, 360); q.p.fall = 0; q.v = q.aim = 0; q.slide = Vector2.zero; } Put(w, p);
        // 结伴的：面对面站着聊一会儿
        if (w.mate != null && !w.mate.off && w.mate.mood < Mood.Gawk) { var m = w.mate; var d = F(w.yaw) * 0.95f; if (c.Free(p + d)) { Put(m, p + d); w.yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; m.yaw = w.yaw + 180; float t = Rnd(20, 60); Set(w, Mood.Chat, t); Set(m, Mood.Chat, t); } }
        if (w.lead != null && !w.lead.off && (w.lead.pos - me.pos).magnitude > min) { var o = w.lead.pos + F(w.lead.yaw + 90) * 0.7f; if (c.Free(o)) w.pos = o; Set(w, Mood.Stroll); }
    }
    bool Asphalt(Vector2 p) { int i = City.Index(p); return i >= 0 && c.cell[i] == 3; }

    /// 挑下一个去处：三成去看橱窗，其余随便走走
    public bool Sync; void Head(Walker w)
    {
        if (paths <= 0) { w.aim = 0; return; } paths--; Vector2 g = w.pos; w.shop = null; if (rng.Next(10) < 4) { w.shop = Front(w.pos, 4, 60); if (w.shop != null) { var q = w.shop; g = q.at + new Vector2(-q.n.y, q.n.x) * Rnd(-0.35f, 0.35f) * q.width; if (!c.Free(g)) g = q.at; } }
        if (w.shop != null || Walkway(w.pos, 15, 50, out g)) { var on = c; var from = w.pos; w.job = System.Threading.Tasks.Task.Run(() => on.Path(from, g, false, true)); if (Sync) w.job.Wait(); } else Set(w, Mood.Phone, Rnd(2, 5));
    }

    void Think(Walker w, float dt)
    {
        w.hurt -= dt; w.t -= dt; float far = (w.pos - me.pos).magnitude; if (far > 105) { Spawn(w, 45); return; }
        if (w.mood == Mood.Down)
        {
            w.p.fall = Mathf.MoveTowards(w.p.fall, w.t > 0 ? 1 : 0, (w.t > 0 ? 3.4f : 0.8f) * dt); w.pos += w.slide * dt; w.slide = Vector2.MoveTowards(w.slide, Vector2.zero, 8 * dt); w.v = w.aim = 0; c.Push(ref w.pos, 0.3f);
            if (w.p.fall <= 0 && w.t <= 0) { if (me.riding && far < 12) Run(w, me.pos, 3); else Set(w, Mood.Phone, 4); } return;
        }
        if (me.riding && Mathf.Abs(me.alt) < 1) Threat(w, me.pos, F(me.yaw) * me.speed, me.driving, true); foreach (var q in loose) if ((q.pos - w.pos).sqrMagnitude < 200) Threat(w, q.pos, q.kick, true, false); if (w.mood == Mood.Down) return;
        w.aim = 0;
        switch (w.mood)
        {
            case Mood.Dodge: Face(w, w.flee, dt, 620); w.aim = 4.6f; if (w.t <= 0) Set(w, Mood.Stroll); break;
            case Mood.Flee: if (!c.Free(w.pos + F(w.yaw) * 1.5f)) w.flee = Open(w.pos, w.flee); Face(w, w.flee, dt, 620); w.aim = 4.6f; if (w.t <= 0) Set(w, Mood.Gawk, Rnd(4, 9)); break;
            // 围观：走近到十米左右站住看，有的人举着手机拍
            case Mood.Gawk: { var d = w.look - w.pos; Face(w, d, dt); if (d.magnitude > 11 && c.Free(w.pos + F(w.yaw)) && !Asphalt(w.pos + F(w.yaw))) w.aim = w.want * 1.2f; else w.p.phone = w.nerve > 0.7f; if (w.t <= 0) Set(w, Mood.Stroll); break; }
            // 车主追几步，追不上就停下来打电话
            case Mood.Chase: { var d = me.pos - w.pos; Face(w, d, dt, 500); w.aim = d.magnitude < 1.6f ? 0 : 5; if (w.t <= 0 || d.magnitude > 26) Set(w, Mood.Report, 3); break; }
            case Mood.Report: Face(w, me.pos - w.pos, dt); if (w.t <= 0) { Set(w, Mood.Gawk, 8); w.look = me.pos; Alarm("有人报警了，巡逻车在路上，快走"); } break;
            case Mood.Shop: if (w.shop != null) Face(w, -w.shop.n, dt); if (w.t <= 0) Set(w, Mood.Stroll); break;
            case Mood.Chat: case Mood.Phone: if (w.t <= 0) Set(w, Mood.Stroll); break;
            default: Stroll(w, dt); break;
        }
    }
    void Stroll(Walker w, float dt)
    {
        // 结伴走的跟在旁边
        var L = w.lead; if (L != null && !L.off && L.mood < Mood.Gawk && (L.pos - w.pos).sqrMagnitude < 400) { var to = L.pos + F(L.yaw + 90) * 0.7f - w.pos; float d = to.magnitude; w.path = null; if (d > 0.9f) { Face(w, to, dt); w.aim = Mathf.Min(L.v + d * 0.8f, 2.2f); } else { Face(w, L.v > 0.3f ? F(L.yaw) + to * 0.6f : L.pos - w.pos, dt); w.aim = L.v > 0.3f ? L.v : 0; } return; }
        if (w.job != null) { if (!w.job.IsCompleted) return; w.path = w.job.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? w.job.Result : null; w.job = null; w.at = 1; if (w.path == null || w.path.Count < 2) { Set(w, Mood.Phone, Rnd(2, 5)); return; } }
        if (w.path == null) { Head(w); return; }
        var go = w.path[w.at] - w.pos; if (go.magnitude < 0.6f && ++w.at >= w.path.Count) { int k = rng.Next(10); if (w.shop != null) Set(w, Mood.Shop, Rnd(5, 14)); else if (k < 3) Set(w, Mood.Phone, Rnd(5, 16)); else w.path = null; return; }
        Face(w, go, dt, 220); w.aim = w.want; var f = F(w.yaw); var m = me.pos - w.pos; if (m.magnitude < 1.7f && Vector2.Dot(m, f) > 0) { float sd = X(f, m) > 0 ? 1 : -1; var by = F(w.yaw + sd * 65); if (!c.Free(w.pos + by)) by = F(w.yaw - sd * 65); if (c.Free(w.pos + by)) { Face(w, by, dt, 420); w.aim = w.want * 0.8f; } else w.aim = 0; }
        // 过马路先看车：路边等空档，走上去了就加快几步
        if (Asphalt(w.pos)) w.aim = w.want * 1.35f; else if (c.Zebra.TryGetValue(City.Index(w.pos + f * 1.1f), out var z) && z.g != null) { bool go2 = z.g.State(z.d, signalT) == 0 && z.g.Left(z.d, signalT) > 5; if (go2 || w.wait > 70) w.wait = 0; else { w.aim = 0; w.wait += dt; waits++; } } else if (Asphalt(w.pos + f * 1.1f) && w.wait < 12) { bool busy = me.driving && Mathf.Abs(me.speed) > 3 && Coming(w.pos, me.pos, F(me.yaw) * me.speed); if (!busy) { carAt.Find(w.pos, 50, found2); foreach (int i in found2) { var q = cars[i]; if (Mathf.Abs(q.y) < 1 && q.v > 2 && Coming(w.pos, q.pos, F(q.yaw) * q.v)) { busy = true; break; } } } if (busy) { w.aim = 0; w.wait += dt; } } else w.wait = 0;
    }
    /// 朝哪边跑：尽量背对危险，又不往墙上撞
    Vector2 Open(Vector2 p, Vector2 away) { var best = away; float s = -9; for (int k = 0; k < 12; k++) { var d = F(k * 30); float v = Vector2.Dot(d, away) + (c.Free(p + d * 2) ? 1 : -1) + (c.Free(p + d * 5) ? 1 : 0); if (v > s) { s = v; best = d; } } return best; }
    void Run(Walker w, Vector2 from, float t) { Set(w, Mood.Flee, t); w.look = from; w.flee = Open(w.pos, (w.pos - from).normalized); }
    void Alarm(string s) { if (me.wanted > 0) return; me.wanted = 1; lost = near = 0; grace = 5; me.say?.Invoke(s); }
    /// 有人看见你偷车：近处一两个人掏手机报警，几秒后才算数；把他吓跑就报不成
    int Witness(Vector2 at) { int n = 0; foreach (var w in people.Where(w => !w.off && w.mood < Mood.Dodge && (w.pos - at).magnitude < 24 && c.Clear(w.pos, at) ).OrderBy(w => (w.pos - at).sqrMagnitude).Take(2)) { Set(w, Mood.Report, Rnd(4, 7)); if (n++ == 0) shout?.Invoke(w.pos, new[] { "哎！那个是不是偷车的？", "喂，110 吗？", "有人撬车！" }[rng.Next(3)]); } return n; }
    /// 被抢的司机下车来追
    void Robbed(Vector2 at, float yaw) { var w = people.Where(o => o.off).FirstOrDefault() ?? people.OrderByDescending(o => (o.pos - me.pos).sqrMagnitude).First(); Off(w, false); w.p.fall = 0; w.slide = Vector2.zero; w.v = 0; w.pos = at; c.Push(ref w.pos, 0.3f); w.hurt = 4; w.yaw = yaw + 90; Set(w, Mood.Chase, 7); shout?.Invoke(w.pos, new[] { "抢车啦！来人啊！", "我的车！你给我下来！", "报警！快报警！" }[rng.Next(3)]); foreach (var o in people) if (!o.off && o != w && o.mood < Mood.Gawk && (o.pos - at).magnitude < 25) { o.look = at; Set(o, Mood.Gawk, Rnd(5, 10)); } }

    /// 出事了：近的人跑开，远一点的围观
    void Panic(Vector2 at, float hit) { foreach (var w in people) { float L = (w.pos - at).magnitude; if (w.off || w.mood >= Mood.Chase || L > 32) continue; if (L < 11) Run(w, at, Rnd(2, 4)); else { w.look = at; Set(w, Mood.Gawk, Rnd(7, 16)); } } }
    /// 给声音用：附近有几个人
    public int Folk(Vector2 p, float r) { int n = 0; foreach (var w in people) if (!w.off && (w.pos - p).sqrMagnitude < r * r) n++; return n; }
    float honkT; public void Honk() { if (clock < honkT) return; honkT = clock + 0.8f; var f = F(me.yaw); foreach (var w in people) { var d = w.pos - me.pos; float a = Vector2.Dot(d, f), x = -X(f, d); if (!w.off && w.mood != Mood.Down && a > 0 && a < 16 && Mathf.Abs(x) < 3) { w.flee = new Vector2(f.y, -f.x) * (x >= 0 ? 1 : -1); Set(w, Mood.Dodge, Rnd(0.7f, 1.2f)); } } }
    void Fall(Walker w, Vector2 v) { falls++; float s = v.magnitude; w.slide = v * 0.6f; Set(w, Mood.Down, 2.6f + s * 0.22f); w.hurt = 5; w.yaw = Mathf.Atan2(-v.x, -v.y) * Mathf.Rad2Deg; shout?.Invoke(w.pos, new[] { "哎哟！我的腿！", "撞人啦！", "救命啊！" }[rng.Next(3)]); }
    /// 一辆开着的车对行人的威胁：来得及就躲，来不及就被撞倒
    void Threat(Walker w, Vector2 pos, Vector2 vel, bool car, bool mine)
    {
        float v = vel.magnitude; if (v < 2 || w.mood == Mood.Down) return; var f = vel / v; var d = w.pos - pos; float a = Vector2.Dot(d, f), x = -X(f, d), nose = car ? 2.3f : 0.9f, wide = car ? 1.05f : 0.5f; if (a < -nose || a > nose + v * w.nerve + 1) return;
        if (Mathf.Abs(x) < wide + 0.12f && Mathf.Abs(a) < nose + 0.25f && (car || v > 4)) { Fall(w, vel * 0.8f + new Vector2(f.y, -f.x) * (x >= 0 ? 1.5f : -1.5f)); if (mine) { bool was = me.wanted > 0; me.Knock(v); if (car) me.speed *= 0.9f; else me.speed *= 0.45f; if (!was && me.wanted > 0) { lost = near = 0; grace = 5; } me.bump?.Invoke(Mathf.Min(6, v * 0.5f)); } if (v > 7) Panic(w.pos, v); return; }
        if (Mathf.Abs(x) < wide + 1.0f && w.mood != Mood.Dodge && w.mood != Mood.Flee && a > 0) { w.flee = new Vector2(f.y, -f.x) * (x >= 0 ? 1 : -1); Set(w, Mood.Dodge, Rnd(0.6f, 1.0f)); if (w.hurt <= 0 && mine) { w.hurt = 4; shout?.Invoke(w.pos, new[] { "看路啊！", "吓死我了！", "开慢点呀！", "侬做啥啦！" }[rng.Next(4)]); } }
    }

    /// 每帧把人和车记进格子，车流和行人都用
    void Sort() { carAt.Clear(); loose.Clear(); for (int i = 0; i < cars.Count; i++) { carAt.Add(i, cars[i].pos); if (cars[i].kick != Vector2.zero && Mathf.Abs(cars[i].y) < 1) loose.Add(cars[i]); } folkAt.Clear(); for (int i = 0; i < people.Count; i++) if (!people[i].off) folkAt.Add(i, people[i].pos); }
    void Crowd(float dt)
    {
        tick++; paths = 3; waits = 0; int on = 0; foreach (var w in people) if (!w.off) on++; int want = Wanted; if (on < want && tick % 4 == 0) { foreach (var w in people) if (w.off) { Spawn(w, 45); break; } } else if (on > want && tick % 20 == 0) foreach (var w in people) if (!w.off && w.mood < Mood.Gawk && (w.pos - me.pos).sqrMagnitude > 2500) { Off(w, true); break; }
        Vector3 eye = cam ? cam.transform.position : new Vector3(me.pos.x, 2, me.pos.y), fw = cam ? cam.transform.forward : Vector3.forward; float cone = cam ? Mathf.Cos(Mathf.Min(1.5f, Mathf.Atan(Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Sqrt(1 + cam.aspect * cam.aspect)) + 0.1f)) : -1;
        for (int i = 0; i < people.Count; i++)
        {
            var w = people[i]; if (w.off) continue; float d2 = (w.pos - me.pos).sqrMagnitude; int every = d2 < 1225 ? 1 : d2 < 4900 ? 3 : 8; w.lag += dt; if ((tick + i) % every == 0) { Think(w, w.lag); if (w.mood != Mood.Down) c.Push(ref w.pos, 0.3f); w.lag = 0; if (w.off) continue; }
            if (w.mood != Mood.Down) { w.v = Mathf.MoveTowards(w.v, w.aim, (w.aim > 3 ? 14 : 3) * dt); w.pos += F(w.yaw) * w.v * dt; }
            // 近处的人互相让开，不叠在一起
            if (every == 1 && w.mood != Mood.Down) { folkAt.Find(w.pos, 0.6f, found); foreach (int j in found) if (j != i) { var o = w.pos - people[j].pos; float d = o.magnitude; if (d < 0.55f && people[j].mood != Mood.Down) w.pos += (d > 0.01f ? o / d : F(i * 77)) * Mathf.Min(0.55f - d, 1.2f * dt); } }
            w.p.speed = w.v; w.p.transform.SetPositionAndRotation(new Vector3(w.pos.x, 0, w.pos.y), Quaternion.Euler(0, w.yaw, 0)); if (every == 1 && Mathf.Abs(me.alt) < 1 && !me.riding && w.mood != Mood.Down && d2 < 100) me.bodies.Add(new Vector3(w.pos.x, w.pos.y, 0.24f));
            // 镜头看不见的人不算动作也不画；远处的不投影子（脚下还有一小块）
            var e = new Vector3(w.pos.x, 1, w.pos.y) - eye; float dist = e.magnitude; w.p.Doze(dist > 12 && Vector3.Dot(e, fw) < cone * dist); w.p.Far(dist > 42);
        }
    }
    public Vector2 Victim() { var w = people.Where(o => !o.off && o.mood != Mood.Down && c.Wall(o.pos - new Vector2(0, 4), 3) > 2 && c.Wall(o.pos, 3) > 1.5f).OrderBy(o => (o.pos - me.pos).sqrMagnitude).FirstOrDefault() ?? people[0]; w.nerve = 0.1f; return w.pos; }
    public Vector2 Down => people.Where(w => !w.off && w.p.fall > 0).OrderBy(w => (w.pos - me.pos).sqrMagnitude).Select(w => w.pos).DefaultIfEmpty(me.pos).First();
    /// 检查用：每种状态几个人，有没有卡在墙里、叠在一起
    public string Folks() { var a = people.Where(w => !w.off).ToList(); int hit = 0, wall = 0; string odd = ""; foreach (var w in a) if (!c.Free(w.pos) && odd.Length < 60) odd += $"[{w.mood} 离墙{c.Wall(w.pos, 3):0.0} 速{w.v:0.0}]"; for (int i = 0; i < a.Count; i++) { if (!c.Free(a[i].pos)) wall++; for (int j = i + 1; j < a.Count; j++) if ((a[i].pos - a[j].pos).magnitude < 0.3f) hit++; } return $"人{a.Count}/{Wanted} 看得见{a.Count(w => !w.p.Dozing)} {string.Join(" ", a.GroupBy(w => w.mood).OrderBy(g => g.Key).Select(g => $"{g.Key}{g.Count()}"))} 叠着{hit} 贴着东西{wall}{odd} 等灯{waits} 走斑马线{a.Count(w => c.Zebra.ContainsKey(City.Index(w.pos)))} 横穿{a.Count(w => Asphalt(w.pos) && !c.Zebra.ContainsKey(City.Index(w.pos)))}"; }
    public void Scene(float hit) { Panic(me.pos + F(me.yaw) * 6, hit); }
}
