using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// 不开画面检查：四种活都干得完，钱、房子、车、睡觉的规则对。命令行 -executeMethod LifeTest.Run
public static class LifeTest
{
    public static void Run()
    {
        bool bad = false; void Check(string w, bool ok) { if (!ok) bad = true; Debug.Log($"TEST {(ok ? "通过" : "失败")} {w}"); }
        try
        {
            var c = new City(new Atlas(System.IO.File.ReadAllBytes("Assets/Resources/shanghai.bytes")).Cut(Vector2.zero), new Vector2(-285, 0)); Debug.Log($"TEST 数据 店 {c.shops.Count} 门牌 {c.doors.Count}；中介 {c.agent.at} 车行 {c.dealer.at} 便利店 {c.store.at} 批发 {c.market.at} 货堆 {c.pile}"); Check("店和门牌都能走到", c.shops.All(s => c.Free(s.at)) && c.doors.All(d => c.Free(d.at)));
            var res = new string[12]; var ok = new bool[12];
            System.Threading.Tasks.Parallel.For(0, 12, g =>
            {
                var w = (Work)(g % 4 + 1); var me = new Life(c, g + 1) { bike = 2 }; var home = me.Live.door; if (w == Work.Ride) { me.car = 2; me.carPos = c.RoadSpot(home.at, out me.carYaw); } var bot = new Bot(me); var trail = new System.Collections.Generic.Queue<string>(); int crash = 0, inside = 0; me.bump = v => crash++; float t = 0, dt = 0.02f; int want = w == Work.Food || w == Work.Ride ? 8 : 1, n = 0; me.Start(w);
                while (t < 2400) { me.clock = Life.Dusk; me.energy = Mathf.Max(me.energy, 30); me.Step(dt, bot.Think(dt)); t += dt; if ((int)(t * 2) != (int)((t - dt) * 2)) { trail.Enqueue($"({me.pos.x:0.0},{me.pos.y:0.0},{me.yaw:0},{me.speed:0.0})"); if (trail.Count > 24) trail.Dequeue(); } if (c.Wall(me.pos, 1) < 0.2f && c.houses.Any(q => { var l = q.Local(me.pos.x, me.pos.y); return Mathf.Max(Mathf.Abs(l.x) - q.w / 2, Mathf.Abs(l.y) - q.d / 2) < 0.2f; })) inside++; /* 只算楼：匝道自己的实体不算，车本来就在它上面 */ if (me.work == Work.None) { n++; break; } if (me.done >= want) { n = me.done; break; } }
                ok[g] = n >= want && inside == 0; res[g] = $"{w} 完成 {n}/{want} 用时 {t:0}s 挣 {me.today:0} = 每分钟 {me.today / t * 60:0} 元，超时 {me.late} 撞 {crash} 穿墙 {inside}" + (n >= want ? "" : $" 停在 {me.job} {me.veh} 人{me.pos} 车{me.carPos} 目标{me.Target} 路{(c.Path(me.pos, me.Target, me.driving)?.Count ?? -1)} 提示{me.Hint} 菜单{me.menu?.title} 朝{me.yaw:0} 速{me.speed:0.0} 墙{c.Wall(me.pos, 1):0.0} 路线 {string.Join(" ", (c.Path(me.pos, me.Target, me.driving) ?? new System.Collections.Generic.List<Vector2>()).Take(5))} 最近 {string.Join(" ", trail)}");
            });
            foreach (var r in res.OrderBy(x => x)) Debug.Log("TEST 数据 " + r); Check("四种活都干得完，没有穿墙", ok.All(x => x));
            // 日子
            var a = new Life(c, 9); Ctl Pick(int k) => new Ctl { pick = k }; void At(Vector2 p) { a.pos = p; a.Step(0.001f, new Ctl { use = true }); }
            a.Step(0.01f, new Ctl { phone = true }); a.Step(0.01f, Pick(3)); Check("没车不能送外卖", a.work == Work.None && a.menu != null); a.menu = null; At(c.dealer.at); a.Step(0.01f, Pick(3)); a.Step(0.01f, Pick(4)); Check("第一晚就租得起跑车", a.car == 1 && a.model == 3 && a.money == 312 - Life.Cars[3].rent); a.menu = null; float m = a.money; a.Sleep(); Check("睡觉扣房租、还掉租的车、进第二天", a.money == m - 60 && a.car == 0 && a.day == 2 && a.clock == Life.Dusk);
            a.money = 120000; At(c.dealer.at); a.Step(0.01f, Pick(2)); At(c.dealer.at); a.Step(0.01f, Pick(4)); a.Step(0.01f, Pick(3)); Check("买电瓶车和汽车", a.bike == 2 && a.car == 2); At(c.agent.at); a.Step(0.01f, Pick(4)); m = a.money; a.Sleep(); Check("开店每晚有钱进", a.money == m + Life.ShopNight - 60); foreach (int k in new[] { 1, 2, 3 }) { At(c.agent.at); a.Step(0.01f, Pick(k)); Check($"搬进{a.homes[k].name}", a.homeAt == k); }
            var b = new Life(c, 1); b.Unpack(a.Pack()); Check("存档读得回来", b.homeAt == 3 && b.car == 2 && b.model == 2 && Mathf.Abs(b.money - a.money) < 1); a.shopIncome = 0; a.money = 0; a.Sleep(); Check("还不起就搬回隔断间，游戏继续", a.homeAt == 0 && a.money >= -100); a.clock = Life.Night - 0.01f; a.Step(0.02f, new Ctl()); Check("熬到两点自动回家", a.clock < Life.Night);
            a.money = 500; a.hot = false; a.Steal(c.RoadSpot(a.pos, out float hy), hy, true); for (int k = 0; k < 200; k++) a.Step(0.02f, new Ctl { gas = 1 }); Check("抢来的车能开", a.veh == Veh.Hot && a.speed > 3 && (a.pos - a.hotPos).magnitude < 0.01f); a.Bust(); Check("被拦下罚款没收车", a.veh == Veh.None && !a.hot && a.money == 300 && a.wanted == 0 && c.Free(a.pos));
            a.car = 2; a.model = 3; a.mod = new Tune(); a.harm = 0; a.money = 50000; a.carPos = c.RoadSpot(c.dealer.at, out a.carYaw); foreach (int k in new[] { 1, 2, 3, 4, 5, 6, 7, 8 }) { At(c.dealer.at); a.Step(0.01f, Pick(5)); a.Step(0.01f, Pick(k)); a.Step(0.01f, Pick(3)); a.menu = null; } Check("八样都能改", a.mod.paint == 2 && a.mod.rim == 2 && a.mod.tint == 2 && a.mod.wing == 2 && a.mod.low == 2 && a.mod.power == 2 && a.mod.brake == 2 && a.mod.glow == 2 && a.money == 50000 - 400 - 500 - 350 - 1500 - 700 - 3500 - 2000 - 600); var z = new Life(c, 1); z.Unpack(a.Pack()); Check("改装存得住", z.mod.wing == 2 && z.mod.power == 2); a.harm = 0.5f; m = a.money; float fp = a.FixPrice; At(c.dealer.at); a.Step(0.01f, Pick(6)); Check("修车", a.harm == 0 && Mathf.Abs(m - fp - a.money) < 0.1f); z = new Life(c, 1); z.Unpack("{\"day\":3,\"money\":99}"); Check("旧存档能读", z.day == 3 && z.mod != null && z.mod.paint == 0); a.menu = null;
            a.money = 50; a.energy = 10; At(c.shops.First(s => s.food && s.open && (s.at - a.Live.door.at).magnitude > 5 && c.doors.All(d => (d.at - s.at).magnitude > 3)).at); a.Step(0.01f, Pick(2)); Check("吃面补体力", a.energy > 55 && a.money == 34);
        }
        catch (Exception x) { bad = true; Debug.Log("TEST 异常 " + x); }
        Debug.Log("TEST END bad=" + bad); EditorApplication.Exit(bad ? 1 : 0);
    }
}
