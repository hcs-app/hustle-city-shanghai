using System.Linq;
using UnityEngine;

/// 36 次自动送外卖，数有几次卡住、卡在哪。-noramp 关掉绕开匝道，用来对比
public static class StuckTest
{
    public static void Run()
    {
        var atlas = new Atlas(Resources.Load<TextAsset>("shanghai").bytes); foreach (bool dodge in new[] { false, true })
        {
            City.Dodge = dodge; var c = new City(atlas.Cut(Vector2.zero), new Vector2(-285, 0)); var res = new string[36]; float far = 0; int no = 0;
            System.Threading.Tasks.Parallel.For(0, 36, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, g => { var me = new Life(c, g + 1) { bike = 2 }; var bot = new Bot(me); float t = 0; me.Start(Work.Food); while (t < 1500 && me.done < 8 && (t < 1 || me.work != Work.None)) { me.clock = Life.Dusk; me.energy = Mathf.Max(me.energy, 30); me.Step(0.02f, bot.Think(0.02f)); t += 0.02f; } res[g] = me.done >= 8 ? null : $"{g + 1}号({me.pos.x:0},{me.pos.y:0})送完{me.done}"; });
            var r = new System.Random(5); for (int k = 0; k < 60; k++) { var p = c.Path(c.doors[r.Next(c.doors.Count)].at, c.doors[r.Next(c.doors.Count)].at); if (p == null) no++; else far += City.Length(p); }
            Debug.Log($"TEST 送餐 {(dodge ? "改后" : "改前")} 36 次卡住 {res.Count(x => x != null)} 次：{string.Join(" ", res.Where(x => x != null))} | 60 条路线总长 {far:0} 走不通 {no}");
        }
        City.Dodge = true; Debug.Log("TEST END"); UnityEditor.EditorApplication.Exit(0);
    }
}
