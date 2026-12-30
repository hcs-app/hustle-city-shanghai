using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public struct Ctl { public Vector2 move; public float gas, turn; public bool run, brake, use, phone; public int pick; }
public enum Work { None, Haul, Cash, Food, Ride }
/// None 没目标/等单，ToA 去第一个地方，ToB 去第二个地方，Done 刚结完账
public enum Job { None, ToA, ToB, Done }
/// Hot 是抢来的车
public enum Veh { None, Bike, Car, Hot }

public class Menu { public string title, note = ""; public bool locked, garage; public readonly List<(string text, string sub, bool ok, Action act)> items = new List<(string, string, bool, Action)>(); public Menu Add(string t, string s, bool ok, Action a) { items.Add((t, s, ok, a)); return this; } }
public class Home { public string name; public float price, night, rest; public bool own; public Door door; }

/// 在上海过日子：时间、体力、钱、房子、车、四种活。只有规则，没有画面。
public class Life
{
    public City city; public readonly Home[] homes; readonly System.Random rng;
    // 人和车
    public Vector2 pos, bikePos, carPos; public float yaw, bikeYaw, carYaw, speed, steer, lean, walk; public Veh veh; public bool riding => veh != Veh.None; public bool driving => veh == Veh.Car || veh == Veh.Hot;
    /// 0 没有，1 租一晚，2 自己的
    public int bike, car, model;
    /// 改装和车损；looks 变了就要重新装一遍车
    public Tune mod = new Tune(); public float harm, hotHarm, twist; public int looks; float Harm { get => veh == Veh.Hot ? hotHarm : harm; set { value = Mathf.Clamp(value, 0, 0.95f); if (veh == Veh.Hot) hotHarm = value; else harm = value; } } public float Broken => driving ? Harm : 0; Tune Mod => veh == Veh.Car ? mod : Stock; static readonly Tune Stock = new Tune(); public static readonly float[] Mass = { 1350, 1750, 2250, 1500, 2200, 2400, 2380, 2360, 1735, 2600, 1760, 1990, 2100, 2450, 3000, 2000, 2830, 1405, 665, 2075, 2490, 1640, 1450, 1435, 1560, 1772, 2273, 2560 }; public float Weight => driving ? Mass[kindNow] : 160;
    /// 刚撞上的那一下：速度、撞击面朝向、位置。街道那边拿去算谁被撞飞
    public Vector2? smash; public Vector2 smashN, smashAt;
    /// 撞到人：赔医药费，撞得重还会有人报警
    public void Knock(float v) { float f = v > 8 ? 160 : 60; money -= f; bool call = v > 8 && wanted <= 0; if (call) wanted = 1; say?.Invoke($"撞到人了，赔了 ¥{f:0} 医药费" + (call ? "，有人报了警" : "")); }
    /// 江鸥是游戏里虚构的牌子
    public static readonly (string name, float rent, float price, float top, float pull)[] Cars = { ("二手老轿车", 90, 2400, 17, 4.4f), ("江鸥 3 轿车", 130, 6000, 24, 6.8f), ("江鸥 7 SUV", 160, 9000, 22, 6.2f), ("江鸥 R 跑车", 240, 22000, 33, 10.5f), ("小米 SU7 Max", 210, 19000, 32, 10.8f), ("小米 YU7", 200, 17000, 29, 9.2f), ("蔚来 ET7", 220, 20000, 28, 9.4f), ("蔚来 ES7", 210, 18000, 27, 9.0f), ("蔚来 EP9", 480, 88000, 42, 15), ("问界 M9", 230, 21000, 26, 8.2f), ("特斯拉 Model 3", 190, 16000, 30, 9.6f), ("特斯拉 Model Y", 200, 17500, 28, 8.8f), ("特斯拉 Model S", 240, 24000, 35, 12), ("特斯拉 Model X", 260, 27000, 32, 11.4f), ("特斯拉 Cybertruck", 290, 30000, 28, 9), ("特斯拉 Roadster", 460, 80000, 44, 15.5f), ("极氪 009", 230, 22000, 26, 8.6f), ("比亚迪海豚", 110, 5200, 22, 5.6f), ("五菱宏光 MINI", 60, 1900, 15, 3.6f), ("奥迪 RS6 Avant", 380, 52000, 38, 12.5f), ("劳斯莱斯古思特", 900, 190000, 34, 9.2f), ("保时捷 911 Turbo S", 520, 98000, 43, 15), ("保时捷 911 GT3 RS", 560, 110000, 41, 14), ("法拉利 F8", 620, 125000, 44, 14.6f), ("法拉利 SF90 XX", 980, 230000, 46, 16), ("兰博基尼 Revuelto", 850, 180000, 47, 15.8f), ("宾利欧陆 GT", 580, 105000, 40, 12), ("奔驰 G63", 420, 72000, 31, 10) };
    /// 每辆车的脾气：抓地、打方向的快慢、悬挂软硬（越大越晃）、刹车、油门反应、松油门时的拖拽（电车有能量回收）
    public struct Feel { public float grip, quick, soft, stop, bite, coast; public Feel(float g, float q, float s, float b, float t, float c) { grip = g; quick = q; soft = s; stop = b; bite = t; coast = c; } }
    static readonly Feel[] Feels = { new Feel(5.8f, 2.3f, 1.6f, 8.2f, 1.7f, 0.6f), new Feel(7.2f, 3.2f, 1.0f, 11, 5, 1.5f), new Feel(6.4f, 2.7f, 1.35f, 10, 4.5f, 1.5f), new Feel(9.6f, 4.3f, 0.5f, 13.5f, 8, 1.6f), new Feel(8.8f, 3.9f, 0.6f, 13, 7.5f, 1.7f), new Feel(7.8f, 3.3f, 0.9f, 12, 6, 1.6f), new Feel(7.9f, 3.1f, 0.75f, 12, 6, 1.5f), new Feel(7.2f, 2.9f, 1.05f, 11.5f, 5.5f, 1.5f), new Feel(12, 4.7f, 0.25f, 16, 10, 1.9f), new Feel(6.7f, 2.6f, 1.2f, 11, 5, 1.5f),
        new Feel(8.4f, 3.8f, 0.65f, 12.5f, 7.5f, 2.6f), new Feel(7.7f, 3.4f, 0.85f, 12, 6.5f, 2.6f), new Feel(8.6f, 3.6f, 0.7f, 13, 8.5f, 2.5f), new Feel(7.6f, 3.1f, 0.95f, 12.5f, 8, 2.5f), new Feel(6.6f, 2.9f, 1.2f, 11, 6, 2.6f), new Feel(11, 4.6f, 0.35f, 15, 10, 2.3f),
        new Feel(6.6f, 2.5f, 1.3f, 11, 5, 1.6f), new Feel(6.9f, 3.3f, 1.1f, 10.5f, 5, 1.6f), new Feel(5.6f, 3.6f, 1.4f, 9, 4, 1.4f), new Feel(9.4f, 3.7f, 0.55f, 14, 7, 0.7f),
        new Feel(6.6f, 2.4f, 1.5f, 11, 4.5f, 0.6f), new Feel(10.8f, 4.5f, 0.4f, 15, 9.5f, 0.8f), new Feel(11.8f, 4.8f, 0.25f, 16, 9, 0.9f), new Feel(10.8f, 4.7f, 0.35f, 15, 9, 0.8f), new Feel(11.8f, 4.9f, 0.28f, 16, 10, 0.9f), new Feel(11.2f, 4.6f, 0.35f, 15.5f, 10, 0.9f), new Feel(9.0f, 3.5f, 0.7f, 13, 7, 0.7f), new Feel(6.6f, 2.8f, 1.6f, 11, 6, 0.7f) };
    public Feel Now => Feels[Mathf.Min(kindNow, Feels.Length - 1)];
    /// 侧滑角（度）、车身侧倾和点头（度）、轮胎叫得多响
    public float slip, roll, dip, squeal; float thr, rollV, dipV, was0;
    /// 只有二手老轿车烧油，其余都是电车
    public bool Fuel => kindNow == 0 || kindNow == More + 3 || kindNow >= Lux;
    /// 前四款是游戏自带的；后面的真车模型只在自己电脑上有，没有就不显示
    public const int Base = 4; public static readonly string[] RealFile = { "su7", "yu7", "et7", "es7", "ep9", "m9", "m3", "my", "ms", "mx", "ct", "rs", "z009", "dolphin", "mini", "rs6", "ghost", "tur", "gt3", "f8", "sf90", "rev", "bent", "g63" }; public const int Tesla = Base + 6, More = Base + 12, Lux = Base + 16; public static bool Has(int k) => k >= 0 && k < Cars.Length && (k < Base || CarKit.HasReal(RealFile[k - Base]));
    // 抢来的车和追兵
    public bool hot; public Vector2 hotPos; public float hotYaw, wanted, hold; public Func<bool> canTake; public Action take; public Action busted; public const float Fine = 200;
    Vector2 CarAt { get => veh == Veh.Hot ? hotPos : carPos; set { if (veh == Veh.Hot) hotPos = value; else carPos = value; } } float CarYaw { get => veh == Veh.Hot ? hotYaw : carYaw; set { if (veh == Veh.Hot) hotYaw = value; else carYaw = value; } }
    public bool NearHot => !riding && Mathf.Abs(alt - hotAlt) < 1.5f && hot && (pos - hotPos).magnitude < 3.3f;
    /// 坐进一辆别人的车。seen 表示有人看见，会被追
    public void Steal(Vector2 p, float y, bool seen, float hurt = 0) { if (work != Work.None) Quit(false); Mount(pos, p, y, true); hot = true; hotAlt = alt; hotGrade = 0; hotHarm = Mathf.Clamp(hurt, 0, 0.95f); hotPos = pos = p; hotYaw = yaw = y; veh = Veh.Hot; speed = 0; steer = 0; walk = 0; if (seen) { wanted = 1; say?.Invoke("有人报警了，巡逻车在路上，快走"); } else say?.Invoke("没人看见，悄悄开走"); }
    public void Lose() { if (wanted <= 0) return; wanted = 0; say?.Invoke("甩掉了"); }
    public void Bust() { board = 0; alt = grade = 0; float f = Fine; money -= f; wanted = 0; bool taken = hot; if (veh == Veh.Hot) { veh = Veh.None; } else if (riding) veh = Veh.None; hot = false; speed = 0; Quit(false); nav = null; menu = null; clock = Mathf.Min(clock + 60, Night - 1); var p = pos; for (int k = 0; k < 40 && !city.Free(p); k++) p = pos + Dir(k * 47) * (k * 0.4f); pos = p; say?.Invoke($"被拦下了，罚款 ¥{f:0}" + (taken ? "，车也没收了" : "")); busted?.Invoke(); }
    // 日子
    public int day = 1, homeAt; public float clock = Dusk, energy = 100, money = 312, today, shopIncome; public const float Dusk = 15 * 60, Night = 26 * 60; public Home Live => homes[homeAt];
    // 干活
    public Work work; public Job job; public Vector2 a, b; public string aName = "", bName = "", note = ""; public float left, limit, pay, lastPay, care = 100, wait; public int count, done, late; public bool carrying => job == Job.ToB && (work == Work.Food || work == Work.Haul); public int answer; float ask;
    public Vector2? nav; public string navName = ""; public Menu menu;
    /// 路人和汽车：x、z、半径
    public readonly List<Vector3> bodies = new List<Vector3>(); public Action<string> say; public Action<float> bump; public Action<string> ding; public Action slept; float quiet;

    public const float BikeRent = 30, BikePrice = 600, ShopPrice = 6000, ShopNight = 300;

    public Life(City c, int seed)
    {
        city = c; rng = new System.Random(seed); var free = c.doors.Where(q => c.Free(q.at + q.n * 1.5f)).ToList(); Door Near(float x, float z) { var d = free.OrderBy(q => (q.at - new Vector2(x, z)).sqrMagnitude).First(); free.Remove(d); return new Door { at = d.at, n = d.n, wall = d.wall, addr = d.addr }; }
        homes = new[] {
            new Home { name = "弄堂隔断间", price = 0, night = 60, rest = 65, door = Near(-285, 0) }, new Home { name = "一室户", price = 800, night = 110, rest = 85, door = Near(-150, 40) },
            new Home { name = "两室小房子", price = 12000, night = 160, rest = 100, own = true, door = Near(20, 60) }, new Home { name = "江景房", price = 80000, night = 500, rest = 100, own = true, door = Near(9999, 40) } };
        Wake();
    }
    /// 换到相邻的一块：所有位置一起平移，人在上海的绝对位置不变
    public void Shift(City c, Vector2 d) { city = c; pos -= d; bikePos -= d; carPos -= d; hotPos -= d; for (int i = 0; i < way.Count; i++) way[i] -= d; a -= d; b -= d; if (nav != null) nav -= d; smash = null; foreach (var h in homes) { h.door.at -= d; h.door.wall -= d; } bodies.Clear(); }
    /// 坐地铁去别的地方，给的是在上海的绝对位置
    public Action<Vector2, string> travel; public bool woke; public void Settle() { woke = false; Park(Live.door.at, Live.door.n); }
    public static readonly (string n, float x, float z)[] Stops = { ("外滩", 0, 0), ("人民广场", -1323, -311), ("陆家嘴", 1380, 277), ("静安寺", -3894, -1198), ("徐家汇", -4712, -4325), ("五角场", 2618, 7153), ("虹桥", -15184, -4159), ("川沙", 20325, -4935) };
    /// 地图上点了哪个站，就能直接坐过去
    public (string n, float x, float z)? station;
    /// 身边的地铁口叫什么站，不在地铁口就是空
    public Func<Vector2, string> mouth; string Mouth => riding || !Low || mouth == null ? null : mouth(pos);
    Menu Metro(string here = null) { var m = new Menu { title = here == null ? "坐地铁" : here + (here.EndsWith("站") ? "" : "站") + " · 坐地铁", note = "¥5，二十分钟。想去别的站：先在地图上点那个站" }; if (station is (string, float, float) w && (new Vector2(w.x, w.z) - city.org - pos).magnitude >= 400) m.Add("地图上选的：" + w.n, $"{(new Vector2(w.x, w.z) - city.org - pos).magnitude / 1000:0.0} 公里", money >= 5, () => { money -= 5; clock += 20; travel?.Invoke(new Vector2(w.x, w.z), w.n); }); foreach (var s in Stops) { var q = s; float d = (new Vector2(q.x, q.z) - city.org - pos).magnitude; m.Add(q.n, d < 400 ? "就在这附近" : $"{d / 1000:0.0} 公里", d >= 400 && money >= 5, () => { money -= 5; clock += 20; travel?.Invoke(new Vector2(q.x, q.z), q.n); }); } return m.Add("算了", "", true, () => { }); }
    void Wake() { board = 0; woke = true; alt = grade = 0; var d = Live.door; veh = Veh.None; speed = 0; pos = d.at; yaw = Mathf.Atan2(d.n.x, d.n.y) * Mathf.Rad2Deg; Park(d.at, d.n); }
    /// 把自己的车停到某处旁边
    void Park(Vector2 at, Vector2 n) { ParkBike(at, n); if (car > 0) { carAlt = carGrade = 0; carPos = city.RoadSpot(at, out carYaw); } }
    void ParkBike(Vector2 at, Vector2 n) { var s = new Vector2(-n.y, n.x); bikePos = new[] { 2.5f, -2.5f, 3.5f, -3.5f }.Select(k => at + s * k).Where(city.Free).DefaultIfEmpty(at + n).First(); bikeYaw = Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg; }

    static Vector2 Dir(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
    public bool Active => job == Job.ToA || job == Job.ToB; public bool HasTarget => Active || nav != null; public Vector2 Target => job == Job.ToA ? a : job == Job.ToB ? b : nav ?? pos; public string TargetName => job == Job.ToA ? aName : job == Job.ToB ? bName : navName;
    public bool AtTarget => Active && !riding && Low && (pos - Target).magnitude < 2.2f; public bool NearBike => !riding && Low && bike > 0 && (pos - bikePos).magnitude < 2.4f; public bool NearCar => !riding && car > 0 && Mathf.Abs(alt - carAlt) < 1.5f && (pos - carPos).magnitude < 3.3f;
    bool At(Vector2 p) => !riding && Low && (pos - p).magnitude < 2.4f; Shop Eat => riding ? null : city.shops.FirstOrDefault(s => s.food && s.open && At(s.at));
    public string Clock { get { int m = (int)clock; return $"{m / 60 % 24:00}:{m % 60:00}"; } }

    public string Goal => bike < 2 ? $"下一步：攒 {BikePrice:0}，去车行买辆二手电瓶车" : homeAt < 1 ? $"下一步：攒 {homes[1].price:0}，搬出隔断间" : car < 2 ? $"下一步：攒 {Cars[0].price:0}，买辆二手车" : shopIncome <= 0 ? $"下一步：攒 {ShopPrice:0}，盘下一间小店" : homeAt < 2 ? $"下一步：攒 {homes[2].price:0} 首付，买套两室" : homeAt < 3 ? $"下一步：攒 {homes[3].price:0} 首付，住进江景房" : "你在上海站稳了。日子还长，随便过";
    /// 现在按 E 会发生什么
    public string Hint
    {
        get
        {
            if (menu != null) return ""; if (riding) return work == Work.Ride && Active && (pos - Target).magnitude < 9 ? (job == Job.ToA ? "停稳，等乘客上车" : "停稳，让乘客下车") : HasTarget && work != Work.Ride && (pos - Target).magnitude < 9 ? "E  停车，走过去" : "";
            if (AtTarget && work != Work.Ride) return work == Work.Haul ? job == Job.ToA ? "E  搬一箱" : "E  放下" : work == Work.Cash ? "E  开始收银" : job == Job.ToA ? "E  取餐" : "E  把餐交给顾客";
            if (At(Live.door.at)) return "E  回家"; if (At(city.agent.at)) return "E  看房子"; if (At(city.dealer.at)) return "E  看车"; if (NearCar) return "E  开车"; if (NearBike) return "E  骑车"; if (NearHot) return "E  上车"; if (Eat != null) return "E  吃点东西"; if (Mouth is string ms) return $"E  进站坐地铁（{ms}）"; if (canTake != null && canTake()) return "E  抢车"; return "";
        }
    }

    // ───── 上下车的动作 ─────
    /// 还剩几秒做完动作（这时按键不起作用）；way 是上车前绕到驾驶座门边的路
    public float board, boardAll; public bool boardIn; public readonly List<Vector2> way = new List<Vector2>(); public float sitT = 1; public const float Stride = 3.4f;
    void Mount(Vector2 from, Vector2 p, float y, bool isCar)
    {
        var f = Dir(y); var r = new Vector2(f.y, -f.x); float x = Vector2.Dot(from - p, r), z = Vector2.Dot(from - p, f), e = z > 0 ? 1 : -1; way.Clear(); way.Add(from);
        if (isCar && x > -0.9f) { if (Mathf.Abs(z) < 2.7f) way.Add(p + r * 1.3f + f * e * 2.8f); way.Add(p - r * 1.3f + f * e * 2.8f); } way.Add(p - r * (isCar ? 1.3f : 0.55f) + f * (isCar ? 0.1f : -0.25f));
        float len = 0; for (int i = 1; i < way.Count; i++) len += (way[i] - way[i - 1]).magnitude; if (len > 12) { way.RemoveRange(0, way.Count - 1); len = 0; } boardIn = true; sitT = isCar ? 1.7f : 0.7f; board = boardAll = len / Stride + sitT;
    }
    // ───── 每一刻 ─────
    public void Step(float dt, Ctl c)
    {
        if (City.Index(pos) < 0) return; // 等新的一块搭好
        if (board > 0) { board -= dt; c = new Ctl { brake = true }; } quiet -= dt; float was = clock; clock += dt; if (was < Night - 30 && clock >= Night - 30) say?.Invoke("一点半了，再晚就要在外面困倒了"); if (clock >= Night) { say?.Invoke("困得睁不开眼，打车回了家"); money -= 20; Sleep(); return; }
        if (work == Work.Cash && menu != null && menu.locked && (ask -= dt) <= 0) Reply(false);
        if (c.phone && (menu == null || !menu.locked)) menu = menu == null ? Phone() : null; else if (menu != null) { if (c.pick > 0 && c.pick <= menu.items.Count) { var i = menu.items[c.pick - 1]; if (i.ok) { menu = null; i.act(); } else say?.Invoke(i.sub == "" ? "现在不行" : i.sub); } else if (c.use && !menu.locked) menu = null; c = new Ctl { brake = true }; } else if (c.use) Use();
        if (riding) Drive(dt, c); else Walk(dt, c);
        if (nav != null && (pos - nav.Value).magnitude < (riding ? 8 : 2.4f)) nav = null; if (work == Work.None) return;
        if (Active && limit > 0) { float l = left; left -= dt; if (l > 0 && left <= 0) say?.Invoke("超时了，这单只能拿一半钱"); }
        if (work == Work.Ride && Active && veh == Veh.Car && Mathf.Abs(alt) < 1 && Mathf.Abs(speed) < 0.7f && (pos - Target).magnitude < 8) { if (job == Job.ToA) { job = Job.ToB; care = 100; ding?.Invoke("coin"); say?.Invoke($"乘客上车，去{bName}"); } else Finish(3); }
        if (job == Job.None && (wait -= dt) <= 0) NewOrder(); if (job == Job.Done && (wait -= dt) <= 0) { job = Job.None; wait = 1.5f; }
    }

    void Tired(float e) { float was = energy; energy = Mathf.Max(0, energy - e); if (was >= 20 && energy < 20) say?.Invoke("饿得没力气了，找家店吃点东西"); }

    void Walk(float dt, Ctl c)
    {
        var m = Vector2.ClampMagnitude(c.move, 1); bool heavy = work == Work.Haul && job == Job.ToB; float want = m.magnitude * (c.run && energy > 5 && !heavy ? 5.2f : heavy ? 1.9f : 1.75f) * (energy < 20 ? 0.75f : 1); if (heavy && c.run) want *= 1.35f; walk = Mathf.MoveTowards(walk, want, 12 * dt); speed = 0; lean = 0; Tired((walk > 3 ? 0.16f : 0.03f) * dt);
        if (m.magnitude > 0.05f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(m.x, m.y) * Mathf.Rad2Deg, 540 * dt);
        var from = pos; pos += Dir(yaw) * walk * dt; if (Mathf.Abs(alt) > 0.05f || city.Ramp(from) && city.Deck(pos, 0, 0.6f, out var h0) && Mathf.Abs(h0) > 0.05f) { if (city.Deck(pos, alt, 1.2f, out var h)) alt = h; else if (Mathf.Abs(alt) < 0.9f) alt = 0; if (Mathf.Abs(alt) >= 0.6f) city.Rail(ref pos, alt, 0.35f); city.Hem(ref pos, from, alt, 0.35f); } else alt = 0; if (Mathf.Abs(alt) < 0.3f) { city.Push(ref pos, 0.35f); Barred(ref pos, from); } foreach (var o in bodies) Bounce(ref pos, o, 0.35f); if (bike > 0 && Low) Bounce(ref pos, new Vector3(bikePos.x, bikePos.y, 0.2f), 0.35f); for (int k = -1; k <= 1; k++) { if (car > 0 && Mathf.Abs(alt - carAlt) < 1.5f) { var q = carPos + Dir(carYaw) * k * 1.4f; Bounce(ref pos, new Vector3(q.x, q.y, 0.95f), 0.35f); } if (hot && Mathf.Abs(alt - hotAlt) < 1.5f) { var q = hotPos + Dir(hotYaw) * k * 1.4f; Bounce(ref pos, new Vector3(q.x, q.y, 0.95f), 0.35f); } }
    }

    static Vector2 Bounce(ref Vector2 p, Vector3 o, float r) { var d = p - new Vector2(o.x, o.y); float R = o.z + r, m = d.magnitude; if (m >= R || m < 0.001f) return Vector2.zero; d /= m; p += d * (R - m); return d; }

    public int kindNow => veh == Veh.Hot ? hotModel : model; public int hotModel;
    void Drive(float dt, Ctl c)
    {
        bool C = driving; float y = C ? CarYaw : bikeYaw, gas = c.gas, worn = C ? 1 - 0.42f * Mathf.Max(0, Harm - 0.15f) : 1, top = C ? Cars[kindNow].top * Mod.Top * worn : 12.5f, pull = C ? Cars[kindNow].pull * Mod.Pull * worn : 3.6f; var p = C ? CarAt : bikePos; var F = Now; bool slide = C && c.brake && Mathf.Abs(c.turn) > 0.3f && speed > 8; steer = Mathf.MoveTowards(steer, c.turn, (C ? F.quick : 4.5f) * dt); thr = C && gas > 0 ? Mathf.MoveTowards(thr, gas, F.bite * dt) : 0; if (C && gas > 0) gas = Mathf.Max(0.15f, thr); if (!C) Tired(0.02f * dt);
        if (c.brake) speed = Mathf.MoveTowards(speed, 0, (C ? F.stop * Mod.Stop / 11 * (slide ? 0.45f : 1) : 9) * dt); else if (gas > 0) speed += (speed < 0 ? 8 : pull * (C && !Fuel ? Mathf.Min(1, 1.35f * (1 - Mathf.Clamp01(speed / top))) : 1 - Mathf.Clamp01(speed / top) * Mathf.Clamp01(speed / top))) * gas * dt; else if (gas < 0) speed += (speed > 0 ? C ? 9 : 7.5f : speed > (C ? -4 : -2) ? 2.6f : 0) * gas * dt; else speed = Mathf.MoveTowards(speed, 0, (C ? F.coast : 0.9f) * dt);
        float v = Mathf.Abs(speed), rate = Mathf.Min(v * (C ? 0.24f : 0.62f), (C ? F.grip * Mod.Grip / 7 * (slide ? 1.25f : 1) * (1 - 0.18f * Weather.Wet) : 6.2f) / Mathf.Max(v, 0.5f)) * steer * Mathf.Sign(speed); if (C) { y += twist * dt; twist *= Mathf.Exp(-3.2f * dt); } else twist = 0; y += rate * Mathf.Rad2Deg * dt; lean = C ? 0 : Mathf.Lerp(lean, Mathf.Atan(v * rate / 9.8f) * Mathf.Rad2Deg, 1 - Mathf.Exp(-8 * dt)); 
        if (C)
        {
            // 拉着手刹打方向，车尾甩出去；平时只有很小的侧滑。车身按加速度前后点头、左右侧倾
            float side = v * rate, want = slide ? Mathf.Sign(steer) * Mathf.Min(34, v * 1.9f) : side / Mathf.Max(1, F.grip) * 2.2f; slip = Mathf.Lerp(slip, want, 1 - Mathf.Exp((slide ? -3.5f : -5) * dt)); if (slide) speed = Mathf.MoveTowards(speed, 0, Mathf.Abs(slip) * 0.06f * dt);
            float acc = dt > 0 ? Mathf.Clamp((speed - was0) / dt, -14, 14) : 0; float k = 90 - 28 * F.soft, dmp = 13 - 3 * F.soft; rollV += ((side * F.soft * 0.34f - roll) * k - rollV * dmp) * dt; roll = Mathf.Clamp(roll + rollV * dt, -6, 6); dipV += ((-acc * F.soft * 0.24f - dip) * k - dipV * dmp) * dt; dip = Mathf.Clamp(dip + dipV * dt, -4, 4);
            squeal = Mathf.Lerp(squeal, Mathf.Clamp01((Mathf.Abs(slip) - 5) / 18) + (c.brake && v > 9 ? 0.35f : 0) + Mathf.Clamp01((Mathf.Abs(side) / (F.grip + 0.1f) - 0.93f) * 6) * 0.25f, 9 * dt);
        }
        else { slip = squeal = 0; } was0 = speed;
        p += Dir(y - (C ? slip * Mathf.Sign(speed) : 0)) * speed * dt; var n = Vector2.zero;
        bool deck = C && Climb(ref p, ref n, dt); if (!C) Barred(ref p, bikePos);
        if (!C) { n = city.Push(ref p, 0.5f); foreach (var o in bodies) { var q = Bounce(ref p, o, 0.5f); if (q != Vector2.zero) n = q; } }
        else for (int k = -1; k <= 1; k += 2) { var e = p + Dir(y) * k * 1.4f; var e0 = e; var h = deck ? alt < -0.6f || alt > 0.6f ? city.Rail(ref e, alt, 0.9f) : Vector2.zero : city.Push(ref e, 0.92f); { var hb = city.Hem(ref e, p, alt, 0.92f); if (hb != Vector2.zero) h = hb; } foreach (var o in bodies) { var q = Bounce(ref e, o, 0.92f); if (q != Vector2.zero) h = q; } if (h != Vector2.zero) { p += e - e0; if (n == Vector2.zero || k == Mathf.Sign(speed)) n = h; } }
        if (n != Vector2.zero)
        {
            float hit = -Vector2.Dot(Dir(y) * speed, n); if (hit > 0)
            {
                if (C && hit > 1 && smash == null) { smash = Dir(y) * speed; smashN = n; smashAt = p + Dir(y) * Mathf.Sign(speed) * 2.1f; }
                speed *= 1 - Mathf.Clamp01(hit / Mathf.Max(0.1f, v)) * 0.85f; if (hit > 2.2f && quiet <= 0) Crash(hit);
                // 蹭到东西时车头顺着滑开，不会顶死在墙上
                var t = new Vector2(-n.y, n.x); var f = Dir(y); if (Vector2.Dot(t, f) < 0) t = -t; if (Mathf.Abs(c.turn) > 0.1f && Mathf.Abs(Vector2.Dot(t, f)) < 0.5f) { var r = new Vector2(f.y, -f.x) * Mathf.Sign(c.turn); if (Vector2.Dot(t, r) < 0) t = -t; }
                if (speed > 0 && gas > 0) { y = Mathf.MoveTowardsAngle(y, Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg, (C ? 45 : 95) * dt); speed = Mathf.Max(speed, 0.9f); }
            }
        }
        if (C) { CarYaw = y; CarAt = p; } else { bikeYaw = y; bikePos = p; } pos = p; yaw = y; walk = 0;
    }

    /// 车离地多高、坡多陡（度）
    public float alt, grade; float nag; /// 车停在多高的地方、停在多陡的坡上
    public float carAlt, carGrade, hotAlt, hotGrade; bool Low => Mathf.Abs(alt) < 1;
    /// 上下高架。返回真表示现在在桥上，不用管地面的墙
    bool Climb(ref Vector2 p, ref Vector2 n, float dt)
    {
        float was = alt; if (Mathf.Abs(alt) > 0.05f) { if (city.Deck(p, alt, 1.2f, out var h)) alt = h; else if (Mathf.Abs(alt) < 0.9f) alt = 0; if (Mathf.Abs(alt) >= 0.6f) n = city.Rail(ref p, alt, 1.0f); } else if (city.Mouth(p, Dir(CarYaw), out var g) && Mathf.Abs(g) > 0.06f) alt = g; else alt = 0;
        float step = Mathf.Abs(speed) * dt; grade = Mathf.Lerp(grade, step > 0.001f ? Mathf.Atan((alt - was) / step) * Mathf.Rad2Deg * Mathf.Sign(speed) : grade, 1 - Mathf.Exp(-6 * dt)); return Mathf.Abs(alt) > 0.12f;
    }
    /// 电瓶车和人不能上高架
    void Barred(ref Vector2 p, Vector2 from) { nag -= 0.012f; if (!city.Ramp(p) || city.Ramp(from)) return; p = from; speed = 0; if (nag <= 0) { nag = 3; say?.Invoke(riding ? "电瓶车不能上高架、进隧道" : "这里只能走汽车"); } }

    void Crash(float hit)
    {
        quiet = 0.8f; bump?.Invoke(hit); if (driving) { float w = Harm; Harm += Mathf.Max(0, hit - 3) * 0.016f; if (w < 0.6f && Harm >= 0.6f) say?.Invoke("车冒烟了，去车行修一修"); } if (job != Job.ToB) return; float was = care; care = Mathf.Max(0, care - (hit - 1.2f) * 6.5f);
        if (work == Work.Food) say?.Invoke(care < 40 ? "完了，汤洒了一箱" : was > 85 && care <= 85 ? "汤洒了一点" : "又颠了一下，汤快没了"); else if (work == Work.Ride) say?.Invoke(care < 40 ? "乘客：我要投诉！" : "乘客：师傅，稳一点呀");
    }

    // ───── 按 E ─────
    void Use()
    {
        if (riding) { if (Mathf.Abs(speed) > 3) { say?.Invoke("先刹车再下来"); return; } bool C = driving; boardIn = false; board = boardAll = sitT = C ? 1.7f : 0.7f; if (C) { if (veh == Veh.Hot) { hotAlt = alt; hotGrade = grade; } else { carAlt = alt; carGrade = grade; } } float y = C ? CarYaw : bikeYaw, w = C ? 1.6f : 0.85f; veh = Veh.None; speed = 0; var o = pos; var s = new Vector2(-Dir(y).y, Dir(y).x); var p = o + s * w - (C ? Dir(y) * 0.4f : Vector2.zero); if (C && Mathf.Abs(alt) > 0.3f) { var p2 = o - s * w; foreach (int k in new[] { 0, 1 }) { ref var e = ref (k == 0 ? ref p : ref p2); city.Rail(ref e, alt, 0.35f); city.Hem(ref e, o, alt, 0.35f); } if ((p2 - o).sqrMagnitude > (p - o).sqrMagnitude + 0.05f) p = p2; pos = p; say?.Invoke(alt > 0 ? "高架上有车，当心点" : "隧道里有车，当心点"); return; } alt = grade = 0; city.Push(ref p, 0.35f); if (!city.Free(p)) { p = o - s * w; city.Push(ref p, 0.35f); } pos = p; return; }
        if (AtTarget && work != Work.Ride)
        {
            if (work == Work.Cash) { count = 0; say?.Invoke("站进收银台，顾客来了"); Customer(); }
            else if (work == Work.Haul) { if (job == Job.ToA) { job = Job.ToB; Tired(3); } else { Tired(3); Earn(8); count++; ding?.Invoke("coin"); if (count >= 8) { note = "8 箱全搬完了"; lastPay = 64; Quit(false); say?.Invoke("货搬完了，工钱 64。还想搬就再接一次"); } else job = Job.ToA; } }
            else if (job == Job.ToA) { job = Job.ToB; care = 100; ding?.Invoke("pick"); say?.Invoke($"拿到餐了，送去{bName}"); } else Finish(3); return;
        }
        if (At(Live.door.at)) menu = AtHome(); else if (At(city.agent.at)) menu = Agent(); else if (At(city.dealer.at)) menu = Dealer(); else if (NearCar) { Mount(pos, carPos, carYaw, true); veh = Veh.Car; pos = carPos; alt = carAlt; grade = carGrade; steer = 0; } else if (NearBike) { Mount(pos, bikePos, bikeYaw, false); veh = Veh.Bike; pos = bikePos; alt = grade = 0; steer = 0; } else if (NearHot) { Mount(pos, hotPos, hotYaw, true); veh = Veh.Hot; pos = hotPos; alt = hotAlt; grade = hotGrade; steer = 0; } else if (Eat != null) menu = Food(); else if (Mouth is string ms) { if (work != Work.None) say?.Invoke("先把手上的活干完，或者在手机里收工"); else menu = Metro(ms); } else if (canTake != null && canTake()) take();
    }

    void Earn(float m) { money += m; today += m; }
    void Finish(float tired)
    {
        bool ok = left > 0; float q = care / 100; lastPay = Mathf.Round(pay * (ok ? 1 : 0.5f) * (0.4f + 0.6f * q)); bool tip = ok && left > limit * 0.25f && q > 0.9f; if (tip) lastPay += 5; Earn(lastPay); Tired(tired); done++; if (!ok) late++; bool f = work == Work.Food;
        note = !ok ? "送晚了，扣了一半" : q < 0.5f ? f ? "汤洒了大半，顾客不高兴" : "乘客晕车，给了差评" : tip ? "又快又稳，多给了 5 块" : f ? "准时送到" : "平安送到"; job = Job.Done; wait = 4; ding?.Invoke("cash");
    }

    // ───── 四种活 ─────
    public void Start(Work w)
    {
        Quit(false); work = w; nav = null; count = 0; limit = 0; wait = 2;
        if (w == Work.Haul) { a = city.pile; b = city.market.at; aName = "货堆"; bName = city.market.name; job = Job.ToA; say?.Invoke("把 8 箱水果从货堆搬进批发店，一箱 8 块"); }
        else if (w == Work.Cash) { a = city.store.at; aName = city.store.name; job = Job.ToA; say?.Invoke("去便利店顶个班，收银找零，别算错"); }
        else say?.Invoke(w == Work.Food ? "上线了，等外卖单" : "上线了，等乘客叫车");
    }
    public void Quit(bool tell = true) { if (tell && work != Work.None) say?.Invoke("收工"); work = Work.None; job = Job.None; limit = 0; }

    void Customer()
    {
        int cost = rng.Next(3, 60), give = new[] { 10, 20, 50, 100 }.First(k => k > cost); int right = give - cost; var o = new List<int> { right, right + new[] { 10, -10, 2, -2 }.First(k => right + k > 0 && rng.Next(3) == 0 || k == 2), right + new[] { 1, 5, 9 }[rng.Next(3)] }; if (o[1] == o[2]) o[2] += 3; answer = rng.Next(3) + 1; (o[0], o[answer - 1]) = (o[answer - 1], o[0]); ask = 12;
        menu = new Menu { title = $"第 {count + 1}/6 位顾客：东西 ¥{cost}，给你 ¥{give}", note = "找多少钱？", locked = true }; for (int k = 0; k < 3; k++) { bool ok = k + 1 == answer; menu.Add($"找 ¥{o[k]}", "", true, () => Reply(ok)); }
    }
    void Reply(bool ok) { if (ok) { Earn(8); ding?.Invoke("coin"); } else say?.Invoke("算错了，这单白干"); Tired(1.5f); menu = null; if (++count >= 6) { Quit(false); say?.Invoke("下班了，便利店的班结束"); } else Customer(); }

    void NewOrder()
    {
        for (int k = 0; k < 80; k++)
        {
            if (work == Work.Food) { var food = city.shops.Where(q => q.food && q.open).ToList(); if (food.Count == 0 || city.doors.Count == 0) break; var s = food[rng.Next(food.Count)]; var d = city.doors[rng.Next(city.doors.Count)]; float x = (s.at - pos).magnitude, z = (d.at - s.at).magnitude; if (x < 30 || x > 260 || z < 90 || z > 380) continue; a = s.at; b = d.at; aName = s.name; bName = d.addr; }
            else { if (city.shops.Count == 0 || city.doors.Count == 0) break; var s = city.shops[rng.Next(city.shops.Count)]; var d = city.doors[rng.Next(city.doors.Count)]; a = city.RoadSpot(s.at, out _); b = city.RoadSpot(d.at, out _); float x = (a - pos).magnitude, z = (b - a).magnitude; if (x < 25 || x > 260 || z < 160 || z > 620 || (a - s.at).magnitude > 30 || (b - d.at).magnitude > 60) continue; aName = s.name + "门口"; bName = d.addr; }
            bool R = work == Work.Ride; var p = city.Path(R ? carPos : pos, a, R); var g = city.Path(a, b, R); if (p == null || g == null) continue; float L = City.Length(p) + City.Length(g); limit = left = Mathf.Round((L / (R ? 5.5f : 5.2f) + 50) / 5) * 5; pay = Mathf.Round(R ? 70 + City.Length(g) / 4 : 45 + L / 12); job = Job.ToA; ding?.Invoke(R ? "call" : "order"); say?.Invoke(R ? $"有人叫车：{aName} → {bName}" : $"新订单：{aName} → {bName}"); return;
        }
        wait = 6; say?.Invoke("这一带没什么单，换个热闹地方试试");
    }

    // ───── 菜单 ─────
    Menu Phone()
    {
        var m = new Menu { title = "手机", note = "按数字选，Tab 收起" }; m.Add("搬货", city.full ? "¥8 一箱，谁都能干，费体力" : "这附近没有批发店", city.full && work != Work.Haul, () => Start(Work.Haul)).Add("便利店收银", city.full ? "找对一次 ¥8，考心算" : "这附近没有便利店", city.full && work != Work.Cash, () => Start(Work.Cash)).Add("送外卖", bike > 0 ? "按路程算钱，别洒汤" : "先去车行租或买一辆电瓶车", bike > 0 && work != Work.Food, () => Start(Work.Food)).Add("跑网约车", car > 0 ? "单价最高，开稳一点" : "先去车行租或买一辆汽车", car > 0 && work != Work.Ride, () => Start(Work.Ride));
        if (work != Work.None) m.Add("收工", "", true, () => Quit()); else m.Add("坐地铁", riding ? "先下车" : "去上海别的地方", !riding, () => menu = Metro());
        void Go(string n, Vector2 p) => m.Add("去" + n, (p - pos).magnitude > 9000 && n != "家" ? "附近没有" : $"{(p - pos).magnitude:0} 米", !Active && ((p - pos).magnitude < 9000 || n == "家"), () => { nav = p; navName = n; }); Go(city.dealer.name, city.dealer.at); Go(city.agent.name, city.agent.at); var e = city.shops.Where(s => s.food && s.open).OrderBy(s => (s.at - pos).sqrMagnitude).FirstOrDefault(); Go("吃饭", e != null ? e.at : Vector2.one * 99999); Go("家", Live.door.at); return m;
    }
    Menu AtHome() => new Menu { title = Live.name, note = $"{(Live.own ? "月供" : "房租")}每晚 ¥{Live.night:0}" }.Add("睡觉，到明天傍晚", $"恢复到体力 {Live.rest:0}", true, Sleep).Add("算了", "", true, () => { });
    Menu Food() { var m = new Menu { title = Eat.name, note = $"体力 {energy:0}/100" }; void E(string n, float p, float e) => m.Add($"{n}  ¥{p:0}", money >= p ? $"体力 +{e:0}" : "钱不够", money >= p, () => { money -= p; energy = Mathf.Min(100, energy + e); ding?.Invoke("coin"); say?.Invoke("吃饱了，舒服"); }); E("饭团", 8, 25); E("一碗热汤面", 16, 50); E("好好吃一顿", 38, 100); return m.Add("算了", "", true, () => { }); }
    void Buy(Menu m, string n, float p, bool ok, Action x) => m.Add($"{n}  ¥{p:0}", !ok ? "已经有了" : money < p ? $"还差 ¥{p - money:0}" : "", ok && money >= p, () => { money -= p; x(); ding?.Invoke("cash"); say?.Invoke($"{n}到手，就停在旁边"); });
    void GetCar(int kind, int own) { model = kind; car = own; mod = new Tune(); harm = 0; looks++; carAlt = carGrade = 0; carPos = city.RoadSpot(city.dealer.at, out carYaw); }
    Menu Dealer()
    {
        var s = city.dealer; var m = new Menu { title = s.name, note = "租的车睡一觉就还了" }; Buy(m, "租电瓶车一晚", BikeRent, bike == 0, () => { bike = 1; ParkBike(s.at, s.n); }); Buy(m, "买二手电瓶车", BikePrice, bike < 2, () => { bike = 2; ParkBike(s.at, s.n); });
        return m.Add("租汽车", "江鸥、小米、蔚来、问界、特斯拉，一晚起租", car < 2, () => menu = CarList(false)).Add("买汽车", car == 2 ? $"换掉现在的{Cars[model].name}，旧车按半价抵" : "买了就一直是你的", true, () => menu = CarList(true))
            .Add("改装我的车", car != 2 ? "要先有自己的车" : !AtShop ? "先把车开到车行门口" : "漆、轮毂、尾翼、动力……", car == 2 && AtShop, () => menu = Mods()).Add($"修车  ¥{FixPrice:0}", car == 0 || harm < 0.02f ? "车好好的" : !AtShop ? "先把车开到车行门口" : money < FixPrice ? $"还差 ¥{FixPrice - money:0}" : $"车损 {harm * 100:0}%", car > 0 && harm >= 0.02f && AtShop && money >= FixPrice, () => { money -= FixPrice; harm = 0; looks++; ding?.Invoke("cash"); say?.Invoke("修好了，跟新的一样"); }).Add("算了", "", true, () => { });
    }
    bool AtShop => (carPos - city.dealer.at).magnitude < 60; public float FixPrice => Mathf.Ceil(harm * (120 + Cars[model].price * 0.07f));
    Menu Mods()
    {
        var m = new Menu { title = "改装 " + Cars[model].name, note = $"手上 ¥{money:0}，装上就一直在", garage = true }; void P(string n, string now, string[] opt, Func<int, float> price, int cur, Action<int> set) => m.Add(n, now, true, () => menu = Parts(n, opt, price, cur, set)); string[] N((string name, string hex)[] a) => a.Select(q => q.name).ToArray();
        P("车漆", Tune.Paints[mod.paint].name, N(Tune.Paints), k => 400, mod.paint, k => mod.paint = k); P("轮毂", Tune.Rims[mod.rim].name, N(Tune.Rims), k => 500, mod.rim, k => mod.rim = k); P("车窗膜", Tune.Tints[mod.tint], Tune.Tints, k => Tune.TintP[k], mod.tint, k => mod.tint = k); P("尾翼", Tune.Wings[mod.wing], Tune.Wings, k => Tune.WingP[k], mod.wing, k => mod.wing = k); P("车身高度", Tune.Lows[mod.low], Tune.Lows, k => Tune.LowP[k], mod.low, k => mod.low = k); P("动力", Tune.Powers[mod.power], Tune.Powers, k => Tune.PowerP[k], mod.power, k => mod.power = k); P("刹车", Tune.Brakes[mod.brake], Tune.Brakes, k => Tune.BrakeP[k], mod.brake, k => mod.brake = k); P("底盘灯", Tune.Glows[mod.glow].name, N(Tune.Glows), k => 600, mod.glow, k => mod.glow = k);
        return m.Add("好了，开走", "", true, () => { });
    }
    Menu Parts(string n, string[] opt, Func<int, float> price, int cur, Action<int> set)
    {
        var m = new Menu { title = n, note = $"手上 ¥{money:0}，换回原厂不要钱", garage = true }; for (int k = 0; k < opt.Length; k++) { int i = k; float p = i == 0 ? 0 : price(i); m.Add(opt[i] + (p > 0 ? $"  ¥{p:0}" : ""), i == cur ? "现在就是这个" : money < p ? $"还差 ¥{p - money:0}" : "", i != cur && money >= p, () => { money -= p; set(i); looks++; ding?.Invoke("cash"); say?.Invoke(opt[i] + "，装好了"); menu = Mods(); }); }
        return m.Add("返回", "", true, () => menu = Mods());
    }
    Menu CarList(bool own, int page = 0) { bool real = page > 0; int[] edge = { 0, Base, Tesla, More, Lux, Cars.Length }; int lo = edge[page], hi = edge[page + 1]; var m = new Menu { title = own ? "买汽车" : "租汽车一晚", note = real ? "真车，外形是原样" : "江鸥是纯电车，起步快" }; for (int k = lo; k < hi; k++) { if (!Has(k)) continue; int i = k; var q = Cars[k]; float p = own ? Mathf.Max(0, q.price - (car == 2 ? Cars[model].price / 2 : 0)) : q.rent; Buy(m, q.name, p, car == 0 || model != i || own && car == 1, () => GetCar(i, own ? 2 : 1)); } if (!real && Enumerable.Range(Base, Tesla - Base).Any(Has)) m.Add("小米 / 蔚来 / 问界", "六款真车", true, () => menu = CarList(own, 1)); if (!real && Enumerable.Range(Tesla, More - Tesla).Any(Has)) m.Add("特斯拉", "六款真车", true, () => menu = CarList(own, 2)); if (!real && Enumerable.Range(More, Lux - More).Any(Has)) m.Add("极氪 / 比亚迪 / 五菱 / 奥迪", "四款真车", true, () => menu = CarList(own, 3)); if (!real && Enumerable.Range(Lux, Cars.Length - Lux).Any(Has)) m.Add("豪车 / 跑车", "劳斯莱斯、保时捷、法拉利等八款", true, () => menu = CarList(own, 4)); return m.Add("算了", "", true, () => { }); }
    Menu Agent()
    {
        var m = new Menu { title = city.agent.name, note = $"现在住：{Live.name}" }; for (int k = 1; k < homes.Length; k++) { int i = k; var h = homes[k]; bool ok = homeAt < k; m.Add($"{(h.own ? "买" : "租")}{h.name}  {(h.own ? "首付" : "押金")} ¥{h.price:0}", !ok ? "住过了" : money < h.price ? $"还差 ¥{h.price - money:0}" : $"每晚 ¥{h.night:0}", ok && money >= h.price, () => { money -= h.price; homeAt = i; nav = h.door.at; navName = "新家"; ding?.Invoke("cash"); say?.Invoke($"钥匙拿到了，新家在{h.door.addr}"); }); }
        bool c = shopIncome <= 0; return m.Add($"盘下一间小店  ¥{ShopPrice:0}", !c ? $"已经开着，每晚赚 ¥{ShopNight:0}" : money < ShopPrice ? $"还差 ¥{ShopPrice - money:0}" : $"雇人看店，每晚赚 ¥{ShopNight:0}", c && money >= ShopPrice, () => { money -= ShopPrice; shopIncome = ShopNight; ding?.Invoke("cash"); say?.Invoke("你有自己的店了，雇了人看着"); }).Add("算了", "", true, () => { });
    }

    public void Sleep()
    {
        string s = $"第 {day} 天挣了 ¥{today:0}，{(Live.own ? "月供" : "房租")} ¥{Live.night:0}"; money += shopIncome - Live.night; if (shopIncome > 0) s += $"，店里赚了 ¥{shopIncome:0}"; Quit(false); menu = null; nav = null; energy = Mathf.Max(energy, Live.rest); day++; clock = Dusk; today = 0; if (bike == 1) bike = 0; if (car == 1) { if (harm > 0.05f) { float f = Mathf.Ceil(harm * 200); money -= f; s += $"，租的车撞坏了，赔 ¥{f:0}"; } car = 0; harm = 0; } hot = false; wanted = 0;
        if (money < -200) { s = homeAt > 0 ? "欠太多了，只好搬回隔断间，从头再来" : "房东宽限了几天，先去挣钱吧"; homeAt = 0; money = Mathf.Max(money, -100); } Wake(); say?.Invoke(s); slept?.Invoke();
    }

    // ───── 存档 ─────
    [Serializable] class Save { public Tune mod; public float harm; public int day, homeAt, bike, car, model; public float money, energy, clock, today, shop; }
    public string Pack() => JsonUtility.ToJson(new Save { mod = mod, harm = harm, day = day, homeAt = homeAt, bike = bike, car = car, model = model, money = money, energy = energy, clock = clock, today = today, shop = shopIncome });
    public void Unpack(string j) { var s = JsonUtility.FromJson<Save>(j); if (s == null || s.day < 1) return; day = s.day; homeAt = Mathf.Clamp(s.homeAt, 0, 3); bike = s.bike; car = s.car; model = Has(s.model) ? s.model : 1; money = s.money; energy = s.energy; clock = s.clock; today = s.today; shopIncome = s.shop; mod = s.mod ?? new Tune(); int L(int v, int n) => Mathf.Clamp(v, 0, n - 1); mod.paint = L(mod.paint, Tune.Paints.Length); mod.rim = L(mod.rim, Tune.Rims.Length); mod.tint = L(mod.tint, 3); mod.wing = L(mod.wing, 3); mod.low = L(mod.low, 3); mod.power = L(mod.power, 4); mod.brake = L(mod.brake, 3); mod.glow = L(mod.glow, Tune.Glows.Length); harm = Mathf.Clamp(s.harm, 0, 0.95f); looks++; Wake(); }
}

/// 自动玩家：检查和拍照用，和真人用同样的操作
public class Bot
{
    readonly Life me; List<Vector2> path; int at; Vector2 goal; float stuck, back, hold, away, near, orbit; int nearAt; int fails; Vector2 last, clean; public Bot(Life l) { me = l; }
    public Ctl Think(float dt)
    {
        var c = new Ctl(); hold -= dt; if (me.menu != null) { if (hold <= 0) { c.pick = me.work == Work.Cash ? me.answer : me.menu.items.Count; hold = 0.6f; } return c; }
        if (!me.HasTarget || hold > 0) { c.brake = true; return c; } bool R = me.work == Work.Ride; var T = me.Target; float d = (me.pos - T).magnitude; Vector2 v = R ? me.carPos : me.bikePos; bool want = !me.riding && (R || me.bike > 0 && d > 14 && me.work != Work.Haul); void E(float w) { c.use = true; hold = w; path = null; }
        if (me.AtTarget && !R && d < 1.6f) { E(0.4f); return c; } if (want && (R ? me.NearCar : me.NearBike) && !(me.Hint.StartsWith("E  回") || me.Hint.StartsWith("E  看"))) { E(0.4f); return c; } if (me.riding && d < (R ? 5.5f : 5)) { c.brake = true; if (!R && Mathf.Abs(me.speed) < 0.6f) E(0.4f); return c; }
        var g = want ? v : T; bool road = me.driving; if (path == null || (g - goal).magnitude > 0.5f) { goal = g; path = me.city.Path(me.pos, g, road); if (path == null && road) path = me.city.Path(me.pos, me.city.RoadSpot(me.pos, out _)); at = 1; stuck = 0; if (path == null) { hold = 1; return c; } }
        while (at < path.Count - 1 && ((me.pos - path[at]).magnitude < (road ? me.city.Clear(me.pos, path[at + 1], true) ? 5 : 3 : me.riding ? 3.2f : 0.8f) || me.riding && !road && me.city.Clear(me.pos, path[at + 1]))) at++;
        var to = path[at] - me.pos; float w2 = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg; if ((me.pos - last).magnitude > 0.6f) { last = me.pos; stuck = 0; } else stuck += dt; if (at != nearAt || to.magnitude < near - 0.5f) { nearAt = at; near = to.magnitude; orbit = 0; } else if (me.riding && (orbit += dt) > 7) { orbit = 0; near = 1e9f; stuck = 9; }
        if (!me.riding) { c.move = to.normalized; c.run = true; if (stuck > 1) { c.move = new Vector2(-to.y, to.x).normalized; if (stuck > 2) { stuck = 0; path = null; } } return c; }
        float off = Mathf.DeltaAngle(me.yaw, w2); if (back > 0) { back -= dt; c.gas = -1; c.turn = away; if (back <= 0) path = null; return c; } if (stuck > 1.6f) { stuck = 0; if ((me.pos - clean).magnitude > 12) fails = 0; clean = fails == 0 ? me.pos : clean; back = 1.6f + 0.7f * (fails % 4); away = -Mathf.Sign(off) * (fails % 3 == 1 ? -1 : fails % 3 == 2 ? 0 : 1); fails++; }
        float A = Mathf.Abs(off), vmax = A > 60 ? road ? 2.6f : 1.6f : A > 25 ? 3.4f : Mathf.Min(road ? 12 : 10.5f, 2.5f + to.magnitude * 0.42f); c.turn = Mathf.Clamp(off / 22, -1, 1); c.gas = me.speed < vmax ? 1 : me.speed > vmax + 1 ? -1 : 0; return c;
    }
}
