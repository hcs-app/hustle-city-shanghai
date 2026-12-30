using System.Linq;
using UnityEditor;
using UnityEngine;
/// 外滩老楼、创新港的占地，和一处网约车卡住的地方
public static class BundTest
{
    public static void Run()
    {
        var a = new Atlas(System.IO.File.ReadAllBytes("Assets/Resources/shanghai.bytes")); var b = a.Cut(Vector2.zero); foreach (var q in b.near.Where(q => q.v[6] == 8)) if (false) Debug.Log($"TEST 行 {Landmark.At(q.v[0], q.v[1])?.no} {string.Join(" ", q.v.Select(v => v.ToString("0.0")))}");
        var c = new City(a.Cut(Vector2.zero), new Vector2(-285, 0)); foreach (var h in c.houses.Where(h => h.kind == 8)) Debug.Log($"TEST 楼 {Landmark.At(h.x, h.z)?.no} 位置 {h.x:0.0},{h.z:0.0} 宽深 {h.w:0.0}x{h.d:0.0} 高 {h.h:0}");
        for (int z = -334; z >= -354; z--) { var s = ""; for (int x = -140; x <= -112; x++) { var e = new Vector2(x, z); s += c.Hem(ref e, new Vector2(x, z - 1), 0, 0.92f) != Vector2.zero ? "#" : "."; } Debug.Log("TEST 护栏 " + z + " " + s); }
        foreach (var r in c.decks) { bool say = false; City.Along(r, 3, (q, d, t) => { if (!say && (q - new Vector2(-126, -345)).magnitude < 12) { say = true; Debug.Log($"TEST 桥 级{r.cls} 半宽{r.half:0.0} 高 {r.y.Min():0.0}~{r.y.Max():0.0} 点 {q}"); } }); }
        var P = c.Path(new Vector2(-126.7f, -347.6f), new Vector2(-245.57f, -144.42f), true); Debug.Log("TEST 路线 " + string.Join(" ", P.Take(6)));
        var m = Port.Out(-175, -10); var k2 = new City(a.Cut(m), new Vector2(-285, 0)); Debug.Log($"TEST 园区 楼 {k2.houses.Count(h => h.kind == 9)} 栋"); foreach (var (n, x, z) in new[] { ("南门", -180f, -44f), ("东门", -4f, 205f), ("20号楼门厅", 106.6f, 178f), ("中间院子", -56f, -2f), ("23号楼", 90f, -150f), ("塔楼门前", -157f, -12f), ("沿河路北端", 156f, -180f), ("沿河路南端", 156f, 180f) }) { var q = Port.Out(x, z) - m; var w = k2.Path(Vector2.zero, q, false); Debug.Log($"TEST {(w != null && w.Count > 0 ? "通过" : "失败")} 走得到 {n} {(w == null ? 0 : w.Count)} 步"); }
        int lit = 0; foreach (var r in k2.roads) if (!r.over) foreach (var (id, q) in new[] { (r.a, r.p[0]), (r.b, r.p[r.p.Count - 1]) }) { var w = Port.In(q.x + m.x, q.y + m.y); if (k2.signals.ContainsKey(id) && w.x > -176 && w.x < 166 && w.y > -203 && w.y < 200) lit++; } Debug.Log($"TEST {(lit == 0 ? "通过" : "失败")} 园区里没有红绿灯 {lit}");
        int blocked = 0; foreach (var (x, z0, z1) in new[] { (-157.1f, -42f, 20f), (156f, -193f, 185f) }) for (float z = z0; z < z1; z += 1) { var q = Port.Out(x, z) - m; int i = City.Index(q); if (i < 0 || k2.cell[i] < 2 || k2.Wall(q, 3) < 1.2f) blocked++; } Debug.Log($"TEST {(blocked == 0 ? "通过" : "失败")} 园区里新加的两条路没被挡住 {blocked}");
        { int i = City.Index(Port.Out(187, 0) - m), j = City.Index(Port.Out(187, 209) - m); Debug.Log($"TEST {(i >= 0 && k2.Wet(i) && (j < 0 || k2.cell[j] == 3) ? "通过" : "失败")} 园区里看得到河，桥能走 水{(i >= 0 ? k2.Wet(i).ToString() : "界外")} 桥{(j >= 0 ? k2.cell[j].ToString() : "界外")}"); }
        int two = 0, kept = 0; foreach (var r in k2.roads) { if (r.over) continue; bool inn = false; City.Along(r, 2, (q, d, t) => { var w = Port.In(q.x + m.x, q.y + m.y); if (w.x > -170 && w.x < 160 && w.y > -198 && w.y < 196) { two++; inn = true; } }); if (inn) kept++; } Debug.Log($"TEST {(two == 0 ? "通过" : "失败")} 园区里没有重复的路 {kept} 条 {two} 处");
        Debug.Log("TEST END"); EditorApplication.Exit(0);
    }
}
