using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 嘉定安亭 汽车·创新港。楼位来自 OpenStreetMap；各地块的平面、层数、立面和材料对照四家建筑师公开的图纸和照片：
/// A 维思平、C 致正、D 大舍、E 刘宇扬。B 地块没找到图纸，立面是估的
/// 园区自己的坐标：x 朝东北沿安研路，z 朝东南沿安拓路，原点在园区中部，单位米
public static class Port
{
    public const float X = -27868.5f, Z = 4956.9f, R = 0.8287f; static readonly float C = Mathf.Cos(R), S = Mathf.Sin(R);
    public static Vector2 Out(float x, float z) => new Vector2(X + x * C + z * S, Z + x * S - z * C);
    public static Vector2 In(float px, float pz) { px -= X; pz -= Z; return new Vector2(px * C + pz * S, px * S - pz * C); }
    public static bool Near(Vector2 o) => (o - new Vector2(X, Z)).sqrMagnitude < 1500 * 1500;
    public static bool Covers(float px, float pz) { if (Mathf.Abs(px - X) > 330 || Mathf.Abs(pz - Z) > 330) return false; var q = In(px, pz); return q.x > -176 && q.x < 166 && q.y > -203 && q.y < 200; }

    // A 地块的方块院落：0 院子，P 底层架空，数字是层数
    public static readonly string[][] Maps = { new[] { "23432", "P0P02", "320P3", "4P023", "2030P", "23232" }, new[] { "23223", "3P0P2", "P0402", "2P023", "3202P", "22P23" }, new[] { "32324", "20P0P", "3P023", "20P42", "P0203", "23322" }, new[] { "22P32", "3P023", "204P2", "P0202", "32P03", "23242" } };
    public static readonly (float x, float z, int v, string no)[] Yards = { (-120, -159, 0, "5"), (-54.5f, -155.5f, 1, null), (-52, -77.5f, 2, null), (-122, -81, 3, null) };
    // C 地块：两组四排的长条楼，和 15 号楼八个错开的方块（x0 z0 x1 z1 层数 底层往里收的边：1 南 2 北 4 东 8 西）
    public const float Gap = 4.4f; public static readonly (float x0, float z0, float x1, float z1)[] Bars = { (17, -192, 73, -125), (93, -119.5f, 149, -52.5f) };
    public static readonly float[][] Pin = { new[] { 8, -108, 28.5f, -94.6f, 4, 8 }, new[] { 38.7f, -101.5f, 52, -83.9f, 4, 1 }, new[] { 58.6f, -108, 78, -92.4f, 4, 6 }, new[] { 16.8f, -88.1f, 32.7f, -74.8f, 4, 8 }, new[] { 58.6f, -81.6f, 74.8f, -68.2f, 3, 4 }, new[] { 12.5f, -64.5f, 32.7f, -48.4f, 4, 1 }, new[] { 38.7f, -68.8f, 52, -52.6f, 3, 2 }, new[] { 62, -62, 78, -47.8f, 4, 5 } };
    public static float[] Foot(float[] q) { int k = (int)q[5]; const float i = 2.4f; return new[] { q[0] + ((k & 8) > 0 ? i : 0), q[1] + ((k & 2) > 0 ? i : 0), q[2] - ((k & 4) > 0 ? i : 0), q[3] - ((k & 1) > 0 ? i : 0) }; }
    /// 停车位：x、z、车头朝 x 还是朝 z、停没停车
    static List<(float x, float z, bool ax, bool full)> bays; public static List<(float x, float z, bool ax, bool full)> Bays { get { if (bays != null) return bays; var l = new List<(float, float, bool, bool)>(); var r = new System.Random(7); void Row(float x, float z, float dx, float dz, int n, bool ax, double p) { for (int i = 0; i < n; i++) l.Add((x + dx * i, z + dz * i, ax, r.NextDouble() < p)); }
for (int i = 0; i < 24; i++) { float z = -186 + i * 2.5f; Row(-154 + (-121 - z) / 76 * 4.5f - 5.8f, z, 0, 0, 1, true, 0.62); }
        Row(90, -183, 0, 2.5f, 20, true, 0.6); Row(17, 179, 2.45f, 0, 17, false, 0.7); Row(-147, 178.8f, 2.45f, 0, 23, false, 0.6); Row(90, 108, 0, 6, 9, false, 0.7); return bays = l; } }
    /// 瑞仕华庭小区的范围（世界坐标）
    public static bool Estate(Vector2 w) { if (Mathf.Abs(w.x - X) > 900 || Mathf.Abs(w.y - Z) > 900) return false; var q = In(w.x, w.y); return q.x < -195 && q.x > -690 && q.y > -209 && q.y < 198 && !(q.x > -301 && q.y > -32); }
    /// 地图自带的园区内部路：园区自己铺了路，这些就不要了，免得同一条路铺两遍
    public static bool Inner(Vector2[] p) { var m = Vector2.zero; foreach (var v in p) { if (Mathf.Abs(v.x - X) > 600 || Mathf.Abs(v.y - Z) > 600) return false; var q = In(v.x, v.y); if (q.x < -190 || q.x > 178 || q.y < -222 || q.y > 214) return false; m += new Vector2(q.x, q.y); } m /= p.Length; return m.x > -180 && m.x < 164 && m.y > -211 && m.y < 200; }
    /// 横河港：地图数据里漏了，中线照 OpenStreetMap，宽约 18 米。安研路、安虹路的桥正好从上面过
    public static Vector2[] River()
    {
        var m = new[] { (162f, -437f), (174, -401), (186, -348), (189, -302), (186, -268), (185, -228), (185.5f, -68), (187, 25), (188, 197), (197, 254), (212, 328), (227, 416) }; int n = m.Length; var o = new Vector2[n * 2];
        for (int i = 0; i < n; i++) { Vector2 a = new Vector2(m[Mathf.Max(0, i - 1)].Item1, m[Mathf.Max(0, i - 1)].Item2), b = new Vector2(m[Mathf.Min(n - 1, i + 1)].Item1, m[Mathf.Min(n - 1, i + 1)].Item2), d = (b - a).normalized * 9; o[i] = Out(m[i].Item1 - d.y, m[i].Item2 + d.x); o[2 * n - 1 - i] = Out(m[i].Item1 + d.y, m[i].Item2 - d.x); } return o;
    }
    static List<float[]> solid;
    /// 走不进去的地方：x0 z0 x1 z1
    public static List<float[]> Solid { get { if (solid != null) return solid; var l = new List<float[]>(); foreach (var y in Yards) for (int r = 0; r < 6; r++) for (int k = 0; k < 5; k++) { char q = Maps[y.v][r][k]; if (q == '0' || q == 'P') continue; float a = y.x + (k - 2.5f) * 9.4f, b = y.z + (r - 3) * 9.4f; l.Add(new[] { a, b, a + 9.4f, b + 9.4f }); }
        void B(float a, float b, float c, float d) => l.Add(new[] { a, b, c, d });
        foreach (var (a, b, c, d) in Bars) { float D = (d - b - 3 * Gap) / 4; for (int k = 0; k < 4; k++) B(a, b + k * (D + Gap), c, b + k * (D + Gap) + D); } foreach (var q in Pin) { var w = Foot(q); B(w[0], w[1], w[2], w[3]); }
        B(98, -185, 149, -134); B(91.2f, 20, 152.2f, 94); B(91.5f, 103, 152.5f, 160.5f); B(91.5f, 160.5f, 101.4f, 175); B(111.8f, 160.5f, 152.5f, 175); B(13.5f, 91, 75.5f, 157);
        B(-150, -38, -137, 12); B(-136.9f, -36, -100, 13); B(-80, -36, -32, -25); B(-32, -36, -18, 13); B(-143, 27, -88, 86); B(-69, 34, -26, 86); B(-74, 105, -24, 161); B(-144, 105, -88, 169); B(22, 34, 53, 83); B(16, -36, 73, 22); B(88.9f, -36, 148, 15); return solid = l; } }
}

public partial class World
{
    class Frame { public float x, z; public int turn; }
    readonly Frame kit = new Frame(); System.Random port;
    Vector3 PL(float x, float y, float z) { for (int k = 0; k < kit.turn; k++) (x, z) = (z, -x); var q = Port.Out(x + kit.x, z + kit.z); return Abs(q.x, q.y) + Vector3.up * y; }
    static void Plate4(Shape s, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) >= 0) s.Poly(m, a, b, c, d); else s.Poly(m, d, c, b, a); }
    void Cube(Shape s, Material m, float x0, float y0, float z0, float x1, float y1, float z1, bool under = false)
    {
        Vector3 a = PL(x0, y0, z0), b = PL(x1, y0, z0), c2 = PL(x1, y0, z1), d = PL(x0, y0, z1), h = Vector3.up * (y1 - y0), X = b - a, Zv = d - a;
        Plate4(s, m, a, b, b + h, a + h, -Zv); Plate4(s, m, d, c2, c2 + h, d + h, Zv); Plate4(s, m, a, d, d + h, a + h, -X); Plate4(s, m, b, c2, c2 + h, b + h, X); Plate4(s, m, a + h, b + h, c2 + h, d + h, Vector3.up); if (under) Plate4(s, m, a, b, c2, d, Vector3.down);
    }
    /// 一面墙：0 南 1 北 2 东 3 西。P 左下角，T 往右，N 朝外
    struct Facet { public Vector3 P, T, N; public float L; public Vector3 At(float a, float y, float o) => P + T * a + Vector3.up * y + N * o; }
    Facet Wing(float x0, float z0, float x1, float z1, int k) { Vector3 a, b, o = PL((x0 + x1) / 2, 0, (z0 + z1) / 2); if (k == 0) { a = PL(x0, 0, z1); b = PL(x1, 0, z1); } else if (k == 1) { a = PL(x1, 0, z0); b = PL(x0, 0, z0); } else if (k == 2) { a = PL(x1, 0, z1); b = PL(x1, 0, z0); } else { a = PL(x0, 0, z0); b = PL(x0, 0, z1); } var t = (b - a).normalized; var n = Vector3.Cross(Vector3.up, t); if (Vector3.Dot(n, (a + b) / 2 - o) < 0) n = -n; return new Facet { P = a, T = t, N = n, L = (b - a).magnitude }; }
    static void Pane(Shape s, Material m, Facet w, float a, float b, float y0, float y1, float o) => Plate4(s, m, w.At(a, y0, o), w.At(b, y0, o), w.At(b, y1, o), w.At(a, y1, o), w.N);
    static readonly float[][] Small = { new[] { 1.4f, 1.4f }, new[] { 2.2f, 1.8f }, new[] { 0.75f, 2.2f }, new[] { 0.9f, 0.9f }, new[] { 1.7f, 1.7f }, new[] { 1.6f, 2f } }, Big = { new[] { 2.8f, 2.4f }, new[] { 2.3f, 2.3f }, new[] { 0.8f, 2.5f }, new[] { 1.9f, 2.4f }, new[] { 3.4f, 2.4f } }, Mixed = { new[] { 0.85f, 0.85f }, new[] { 2.5f, 2.3f }, new[] { 1.5f, 1.4f }, new[] { 0.85f, 0.85f }, new[] { 1.5f, 1.5f }, new[] { 2.4f, 2.4f } };
    const float Storey = 3.95f; Material pWhite, pDark, pGrey, pLight, pTile, pRib, pBlue, pGrass, pLeaf, pStone, pCobble, pGravel, pRail, pGold, pSlate, pLamp, pRed, pMesh, pSun, pDeck, pCap, pRoof, pPaint, pSteel, pTar, pCurb, pYellow, pSoffit, pLawnPave;
    float Pr(float a, float b) => a + (float)port.NextDouble() * (b - a);

    // ── 材质：都按世界位置铺贴图 ──
    static readonly Dictionary<string, Material> kms = new Dictionary<string, Material>();
    Material Km(string name, int kind, string hex, float gloss, float metal = 0, string tex = "concrete_wall_008", float scale = 0.4f, float mean = 0.238f, float amount = 0.5f, float bump = 0.5f) => Yard.Get(() => { if (kms.TryGetValue(name, out var m) && m) return m; m = new Material(Resources.Load<Shader>("Campus")) { color = Models.Hex(hex), mainTexture = Tex(tex + "_diff_1k") }; m.SetTexture("_BumpMap", Tex(tex + "_nor_gl_1k")); foreach (var (k, v) in new[] { ("_Kind", (float)kind), ("_Scale", scale), ("_Mean", mean), ("_Tex", amount), ("_Bump", bump), ("_Gloss", gloss), ("_Metal", metal) }) m.SetFloat(k, v); return kms[name] = m; });

    // ── 玻璃：一扇窗一个面，窗洞、窗框和屋里都在着色器里算 ──
    class Glaze { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(); public readonly List<int> t = new List<int>(); }
    Glaze glaze = new Glaze(); static Material glassM; readonly List<(Vector3 p, float r)> quiet = new List<(Vector3, float)>();
    /// kind：0 普通窗 1 大堂店面 2 凹阳台 3 幕墙
    void Win(Facet w, float x0, float x1, float y0, float y1, float o, float deep, float pitch = 0, int kind = 0)
    {
        var R = Vector3.Cross(Vector3.up, w.N); var l = w.At(Vector3.Dot(R, w.T) > 0 ? x0 : x1, 0, o); float W = x1 - x0; int k = glaze.v.Count; var e = new Vector4(deep, (float)port.NextDouble(), pitch, kind);
        for (int i = 0; i < 4; i++) { float u = i == 1 || i == 2 ? W : 0, y = i > 1 ? y1 : y0; glaze.v.Add(l + R * u + Vector3.up * y); glaze.n.Add(w.N); glaze.a.Add(new Vector4(u, y - y0, W, y1 - y0)); glaze.b.Add(e); } glaze.t.Add(k); glaze.t.Add(k + 1); glaze.t.Add(k + 2); glaze.t.Add(k); glaze.t.Add(k + 2); glaze.t.Add(k + 3);
    }
    void Finish(Shape s, string name)
    {
        var g = glaze; glaze = new Glaze(); Yard.Do(() => { Own(s.Make(name, root)); if (g.v.Count == 0) return; if (!glassM) glassM = new Material(Resources.Load<Shader>("CampusGlass")); var o = new GameObject(name + "Glass"); o.transform.SetParent(root, false); var q = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; q.SetVertices(g.v); q.SetNormals(g.n); q.SetUVs(0, g.a); q.SetUVs(1, g.b); q.SetTriangles(g.t, 0); o.AddComponent<MeshFilter>().sharedMesh = q; o.AddComponent<MeshRenderer>().sharedMaterial = glassM; Own(o); });
    }
    /// 这一片不开窗：给楼号、门和招牌留位置
    void Hush(float x, float y, float z, float r) => quiet.Add((PL(x, y, z), r));
    bool Quiet(Vector3 p, float r) { foreach (var q in quiet) if ((q.p - p).sqrMagnitude < (q.r + r) * (q.r + r)) return true; return false; }

    /// 错落的方窗；log 是凹阳台的比例
    void Holes(Shape s, Facet w, float y0, float y1, float dens, float[][] sizes = null, float log = 0)
    {
        sizes ??= Small; for (int f = Mathf.CeilToInt((y0 - 0.5f) / Storey); (f + 1) * Storey - 0.8f < y1; f++) for (float x = Pr(0.6f, 1.8f); x < w.L - 1.2f;)
            {
                bool open = f > 0 && port.NextDouble() < log; float W = open ? Pr(2.4f, 4.4f) : 0, H = open ? 2.7f : 0; if (!open) { var q = sizes[port.Next(sizes.Length)]; W = q[0]; H = q[1]; } if (x + W > w.L - 0.6f) break;
                if (open || port.NextDouble() < dens) { float y = f * Storey + (open ? 0.5f : H > 2 ? 0.55f : Pr(0.8f, 1.5f)); if (y > y0 + 0.1f && y + H < y1 - 0.2f && !Quiet(w.At(x + W / 2, y + H / 2, 0), W / 2)) Win(w, x, x + W, y, y + H, 0.02f, open ? 1.9f : 0.2f, 0, open ? 2 : 0); }
                x += W + Pr(0.8f, 2.8f);
            }
    }
    /// 一个体块：四面墙、女儿墙、深色压顶、往下沉的屋面。flat 是当露台用的平顶
    void Body(Shape s, Material m, float x0, float z0, float x1, float z1, float y0, float y1, bool under = false, bool flat = false, Material top = null)
    {
        for (int k = 0; k < 4; k++) { var w = Wing(x0, z0, x1, z1, k); Pane(s, m, w, 0, w.L, y0, y1, 0); if (!flat) { const float i = 0.24f; Plate4(s, m, w.At(i, y1 - 0.75f, -i), w.At(w.L - i, y1 - 0.75f, -i), w.At(w.L - i, y1, -i), w.At(i, y1, -i), -w.N); } }
        void Level(Material q, float y, float i, Vector3 n) => Plate4(s, q, PL(x0 + i, y, z0 + i), PL(x1 - i, y, z0 + i), PL(x1 - i, y, z1 - i), PL(x0 + i, y, z1 - i), n);
        if (under) Level(pSoffit, y0, 0, Vector3.down); if (flat) { Level(top ? top : pLight, y1, 0, Vector3.up); return; } Level(top ? top : pRoof, y1 - 0.7f, 0.2f, Vector3.up);
        const float e = 0.04f, t = 0.28f; Cube(s, pCap, x0 - e, y1, z0 - e, x1 + e, y1 + 0.07f, z0 + t); Cube(s, pCap, x0 - e, y1, z1 - t, x1 + e, y1 + 0.07f, z1 + e); Cube(s, pCap, x0 - e, y1, z0 + t, x0 + t, y1 + 0.07f, z1 - t); Cube(s, pCap, x1 - t, y1, z0 + t, x1 + e, y1 + 0.07f, z1 - t);
    }
    void Vol(Shape s, float x0, float x1, float y0, float y1, float z0, float z1, float dens, string blank = "", float[][] sizes = null, bool flat = false, float log = 0, Material top = null) { Body(s, pWhite, x0, z0, x1, z1, y0, y1, y0 > 0.5f, flat, top); for (int k = 0; k < 4; k++) if (!blank.Contains("snew"[k])) Holes(s, Wing(x0, z0, x1, z1, k), y0, y1 - (flat ? 0.3f : 0.8f), dens, sizes, log); }
    /// 细栏杆：不要两头的盖子，省一半面
    static void Bar(Shape s, Material m, Vector3 a, Vector3 b, float r) { var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * r; var y = Vector3.Cross(d, x); Vector3 p = x, q = -0.5f * x + 0.87f * y, t = -0.5f * x - 0.87f * y; Plate4(s, m, a + p, a + q, b + q, b + p, p + q); Plate4(s, m, a + q, a + t, b + t, b + q, q + t); Plate4(s, m, a + t, a + p, b + p, b + t, t + p); }
    void Rails(Shape s, Material m, Vector3 a, Vector3 b, float gap = 0.17f) { var h = Vector3.up; Bar(s, m, a + h * 1.08f, b + h * 1.08f, 0.032f); Bar(s, m, a + h * 0.1f, b + h * 0.1f, 0.02f); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / gap)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); Bar(s, m, p, p + h * 1.08f, i % 8 == 0 ? 0.024f : 0.011f); } }
    void Railing(Shape s, float x0, float z0, float x1, float z1, float y, Material m = null) => Rails(s, m ? m : pPaint, PL(x0, y, z0), PL(x1, y, z1));
    /// 玻璃栏板
    void Screen4(Shape s, float x0, float z0, float x1, float z1, float y) { Vector3 a = PL(x0, y, z0), b = PL(x1, y, z1), h = Vector3.up; Bar(s, pRail, a + h * 1.1f, b + h * 1.1f, 0.03f); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.4f)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); Bar(s, pRail, p, p + h * 1.1f, 0.022f); } Bar(s, pRail, a + h * 0.12f, b + h * 0.12f, 0.02f); Bar(s, pRail, a + h * 0.6f, b + h * 0.6f, 0.012f); }
    /// 室外楼梯：dir 0 往 +x 1 往 -x 2 往 +z 3 往 -z；w 往那个方向的侧面铺开
    void Flight(Shape s, float x, float y, float z, int dir, float rise, float run, float w, Material m, Material rail)
    {
        Vector2 D = dir == 0 ? Vector2.right : dir == 1 ? Vector2.left : dir == 2 ? Vector2.up : Vector2.down, E = dir < 2 ? Vector2.up : Vector2.right; Vector3 P(float u, float v, float h) => PL(x + D.x * u + E.x * v, y + h, z + D.y * u + E.y * v); int n = Mathf.Max(2, Mathf.RoundToInt(rise / 0.165f)); float dr = rise / n, du = run / n; Vector3 up = Vector3.up, back = P(0, 0, 0) - P(1, 0, 0), side = P(0, 1, 0) - P(0, 0, 0);
        for (int i = 0; i < n; i++) { float u = i * du, h = i * dr; Plate4(s, m, P(u, 0, h), P(u, w, h), P(u, w, h + dr), P(u, 0, h + dr), back); Plate4(s, m, P(u, 0, h + dr), P(u, w, h + dr), P(u + du, w, h + dr), P(u + du, 0, h + dr), up); }
        Plate4(s, m, P(0, 0, -0.18f), P(0, w, -0.18f), P(run, w, rise - 0.3f), P(run, 0, rise - 0.3f), -up + back * 0.3f); foreach (float v in new[] { 0f, w }) { var o = v > 0 ? side : -side; float q = v > 0 ? w + 0.02f : -0.02f; Plate4(s, m, P(0, q, -0.18f), P(run, q, rise - 0.3f), P(run, q, rise + 0.08f), P(0, q, dr + 0.08f), o); Rails(s, rail, P(0, v, dr), P(run, v, rise), 0.16f); }
    }
    /// 一层层的窗带，前面立竖墙
    void Skin(Shape s, Facet w, float y0, float y1, Material m, float pitch, float pier, float sill, float head, bool stag, Material foot = null)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 4)); float fh = (y1 - y0) / n; for (int f = 0; f < n; f++)
        {
            float y = y0 + f * fh; var k = f == 0 && y0 == 0 && foot ? foot : m; float off = stag && f % 2 == 1 ? pitch / 2 : 0; for (float a = 0.5f; a < w.L - 0.5f; a += 8.4f) Win(w, a, Mathf.Min(a + 8.4f, w.L - 0.5f), y + sill, y + head, 0.02f, 0.05f, pier < 0.3f ? 1.4f : pitch / 2);
            Pane(s, k, w, 0, w.L, y, y + sill, 0.32f); Pane(s, k, w, 0, w.L, y + head, y + fh, 0.32f); Plate4(s, k, w.At(0, y + sill, 0), w.At(w.L, y + sill, 0), w.At(w.L, y + sill, 0.32f), w.At(0, y + sill, 0.32f), Vector3.up); Plate4(s, k, w.At(0, y + head, 0), w.At(w.L, y + head, 0), w.At(w.L, y + head, 0.32f), w.At(0, y + head, 0.32f), Vector3.down);
            Pane(s, k, w, 0, 0.6f, y + sill, y + head, 0.32f); Pane(s, k, w, w.L - 0.6f, w.L, y + sill, y + head, 0.32f);
            for (float a = 0.6f + off; a < w.L - 0.6f; a += pitch) { float b = Mathf.Min(a + pier, w.L - 0.6f); Pane(s, k, w, a, b, y + sill, y + head, 0.31f); Plate4(s, k, w.At(a, y + sill, 0), w.At(a, y + sill, 0.31f), w.At(a, y + head, 0.31f), w.At(a, y + head, 0), -w.T); Plate4(s, k, w.At(b, y + sill, 0), w.At(b, y + sill, 0.31f), w.At(b, y + head, 0.31f), w.At(b, y + head, 0), w.T); }
        }
        Plate4(s, m, w.At(0, y1, 0), w.At(w.L, y1, 0), w.At(w.L, y1, 0.32f), w.At(0, y1, 0.32f), Vector3.up); foreach (float e in new[] { 0, w.L }) Plate4(s, m, w.At(e, y0, 0), w.At(e, y0, 0.32f), w.At(e, y1, 0.32f), w.At(e, y1, 0), e > 0 ? w.T : -w.T);
    }
    /// 一根根立着的金属片
    void Fins(Shape s, Material m, Facet w, float a, float b, float y0, float y1, float gap = 0.55f, float d = 0.35f) { for (float u = a; u <= b; u += gap) { Plate4(s, m, w.At(u, y0, 0), w.At(u, y0, d), w.At(u, y1, d), w.At(u, y1, 0), -w.T); Plate4(s, m, w.At(u + 0.06f, y0, 0), w.At(u + 0.06f, y0, d), w.At(u + 0.06f, y1, d), w.At(u + 0.06f, y1, 0), w.T); Pane(s, m, w, u, u + 0.06f, y0, y1, d); } }
    /// 黄色陶管帘子
    void Tubes(Shape s, Facet w, float a, float b, float y0, float y1) { for (float u = a; u < b; u += 0.42f) { float o = 0.55f + Pr(-0.06f, 0.06f), at = y0 + Pr(0, 1.2f); bool lit = port.NextDouble() < 0.62; while (at < y1) { float to = Mathf.Min(y1, at + Pr(1.6f, 3.4f)); s.Rod(lit ? pYellow : pGold, w.At(u, at, o), w.At(u, to - 0.05f, o), 0.12f, -1, 6); at = to; lit = !lit || port.NextDouble() < 0.4; } } foreach (float y in new[] { y0 + 0.5f, (y0 + y1) / 2, y1 - 0.5f }) Bar(s, pSteel, w.At(a, y, 0.4f), w.At(b, y, 0.4f), 0.04f); }
    void Bulk(Shape s, float x0, float z0, float x1, float z1, float y0, float y1, string style, string s2 = null, string n2 = null, string e2 = null, string w2 = null, Material roof = null)
    {
        Cube(s, pGrey, x0, y0, z0, x1, y1 - 0.5f, z1, y0 > 1); Cube(s, roof ? roof : pRoof, x0 + 0.3f, y1 - 0.5f, z0 + 0.3f, x1 - 0.3f, y1 - 0.45f, z1 - 0.3f);
        var st = new[] { s2, n2, e2, w2 }; for (int k = 0; k < 4; k++)
        {
            var w = Wing(x0, z0, x1, z1, k); switch (st[k] ?? style)
            {
                case "fins": Skin(s, w, y0, y1, pLight, 2.1f, 1.05f, 0.45f, 3.35f, true, pGrey); break; case "finsW": Skin(s, w, y0, y1, pWhite, 2.1f, 1.05f, 0.45f, 3.35f, true); break; case "wide": Skin(s, w, y0, y1, pLight, 3, 1.2f, 0.45f, 3.35f, true, pGrey); break;
                case "gold": Skin(s, w, y0, y1, pGold, 5.4f, 0.16f, 1.35f, 3, false); break; case "blue": Skin(s, w, y0, y1, pBlue, 2.4f, 0.12f, 0.9f, 3.2f, false); break; case "panel": Skin(s, w, y0, y1, pLight, 4.8f, 0.5f, 1.05f, 3.1f, false); break;
                case "wb": Skin(s, w, y0, y1, pLight, 1.5f, 0.1f, 1, 3.1f, false); break; case "slate": Skin(s, w, y0, y1, pSlate, 2.7f, 0.14f, 1.1f, 3, false); break; case "mesh": Pane(s, pMesh, w, 0, w.L, y0, y1, 0.32f); break; case "blank": Pane(s, pLight, w, 0, w.L, y0, y1, 0.32f); break;
                case "glass": for (float a = 0.2f; a < w.L - 0.4f; a += 6) Win(w, a, Mathf.Min(a + 6, w.L - 0.2f), y0 + 0.1f, y1 - 0.5f, 0.03f, 0.05f, 1.5f, 1); break;
                // 白墙上一格格的方窗，中间挖一块黄
                case "punch": Pane(s, pWhite, w, 0, w.L, y0, y1, 0.32f); { int rows = Mathf.RoundToInt((y1 - y0) / 4), cols = 7; float dx = (w.L - 5) / cols, dy = (y1 - y0 - 1.5f) / rows; for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { float a = 2.5f + i * dx + (dx - 2.1f) / 2, b = y0 + 0.9f + j * dy; if ((j == 6 || j == 7) && (i == 3 || i == 4)) continue; Win(w, a, a + 2.1f, b, b + 2.3f, 0.34f, 0.35f, 0.7f); } float h0 = y0 + 0.9f + 6 * dy, a0 = 2.5f + 3 * dx; Pane(s, pYellow, w, a0, a0 + 2 * dx, h0, h0 + dy + 2.3f, 0.35f); Win(w, a0 + 0.4f, a0 + 2 * dx - 0.4f, h0 + 0.4f, h0 + dy + 1.9f, 0.37f, 0.9f, 1.3f); } break;
            }
        }
        if (x1 - x0 > 12 && !roof) for (int i = 0; i < 6; i++) { float x = Pr(x0 + 1.5f, x1 - 5), z = Pr(z0 + 2, z1 - 6); Cube(s, i % 3 > 0 ? pRib : pLight, x, y1 - 0.5f, z, x + Pr(2, 3.6f), y1 + Pr(0.6f, 1.8f), z + Pr(2, 4)); }
    }
    /// 圆角平面的玻璃砖底层
    void Rounded(Shape s, Material m, float x0, float z0, float x1, float z1, float r, float h)
    {
        var p = new List<Vector3>(); foreach (var (cx, cz, q) in new[] { (x1 - r, z1 - r, 0), (x1 - r, z0 + r, 1), (x0 + r, z0 + r, 2), (x0 + r, z1 - r, 3) }) for (int i = 0; i <= 12; i++) { float a = Mathf.PI / 2 - (q + i / 12f) * Mathf.PI / 2; p.Add(PL(cx + Mathf.Cos(a) * r, 0, cz + Mathf.Sin(a) * r)); }
        var o = PL((x0 + x1) / 2, 0, (z0 + z1) / 2); for (int i = 0; i < p.Count; i++) { Vector3 a = p[i], b = p[(i + 1) % p.Count], u = Vector3.up * h; if ((a - b).sqrMagnitude < 1e-4f) continue; Plate4(s, m, a, b, b + u, a + u, (a + b) / 2 - o); } for (int k = 0; k < 2; k++) { var w = Wing(x0, z0, x1, z1, k); float c0 = w.L * 0.5f + (k > 0 ? 2 : -2); if (w.L > 9) Win(w, c0 - 1.1f, c0 + 1.1f, 0.1f, 2.7f, 0.05f, 0.4f, 1.1f, 1); }
    }
    /// 楼的入口：凹进去的玻璃门、雨棚、通到路边的小路。要在开窗之前叫
    void Entry(Shape s, float x0, float z0, float x1, float z1, int k, float at, float wide = 2.6f)
    {
        var w = Wing(x0, z0, x1, z1, k); at *= w.L; var p = w.At(at, 1.4f, 0); quiet.Add((p, wide / 2 + 0.9f)); Win(w, at - wide / 2, at + wide / 2, 0.08f, 2.85f, 0.03f, 0.9f, 1.3f, 1); Vector3 a = w.At(at - wide / 2 - 0.3f, 3, 0), b = w.At(at + wide / 2 + 0.3f, 3, 0), d = w.N * 1.3f, h = Vector3.up * 0.12f; Plate4(s, pCap, a + h, b + h, b + h + d, a + h + d, Vector3.up); Plate4(s, pSoffit, a, b, b + d, a + d, Vector3.down); Plate4(s, pCap, a + d, b + d, b + d + h, a + d + h, w.N); Plate4(s, pCap, a, a + d, a + d + h, a + h, -w.T); Plate4(s, pCap, b, b + d, b + d + h, b + h, w.T);
        float o = 0; for (; o < 12; o += 0.5f) { var g = w.At(at, 0, o); var l = Port.In(g.x + c.org.x, g.z + c.org.y); if (OnLane(l.x, l.y, 0.1f)) break; } if (o >= 12) o = 3; Vector3 q0 = w.At(at - wide / 2 - 0.2f, 0.075f, 0), q1 = w.At(at + wide / 2 + 0.2f, 0.075f, 0); Plate4(s, pStone, q0, q1, q1 + w.N * o, q0 + w.N * o, Vector3.up); var gl = w.At(at, 0, 1.6f); Glow(new Vector2(gl.x, gl.z), new Color(1, 0.9f, 0.74f), 0.7f, 6);
        for (float u = 0; u < o; u++) paths.Add(w.At(at, 0, u));
    }
    readonly List<Vector3> paths = new List<Vector3>();
    void Pad(Shape s, Material m, float x0, float z0, float x1, float z1, float y) => Plate4(s, m, PL(x0, y, z0), PL(x1, y, z0), PL(x1, y, z1), PL(x0, y, z1), Vector3.up);
    /// 园区路口：城市的路缘石、路灯、行道树让开
    bool Mouth(Vector2 p, float more) { if (!Port.Near(c.org)) return false; var q = Port.In(p.x + c.org.x, p.y + c.org.y); return Mathf.Abs(q.x) < 200 && Mathf.Abs(q.y) < 230 && OnLane(q.x, q.y, more); }
    static bool OnLane(float x, float z, float more) { foreach (var w in Lanes) if (Off(w, x, z) < w.wide / 2 + more) return true; return false; }
    void PText(string t, float x, float y, float z, int side, float size, Color col, float boost = 0.8f) { Vector3 at = PL(x, y, z), n = side == 0 ? PL(0, 0, 1) - PL(0, 0, 0) : side == 1 ? PL(0, 0, -1) - PL(0, 0, 0) : side == 2 ? PL(1, 0, 0) - PL(0, 0, 0) : PL(-1, 0, 0) - PL(0, 0, 0); Yard.Do(() => { var q = Signs.Text(t, size, col, boost, root); q.position = at + n * 0.12f; q.rotation = Quaternion.LookRotation(-n); }); }

    // D 地块三栋（16、18、20 号楼）：底层圆角玻璃砖，二层平台广场，两侧逐层退台
    void PlotD(Shape s, float cx, float cz, int turn, float L, float Wd, bool tag, bool plain)
    {
        kit.x = cx; kit.z = cz; kit.turn = turn; float X = L / 2, Z = Wd / 2, y1 = 4.4f, y2 = 8.4f, y3 = 12.3f, y4 = 16.3f, hx = 17, hz = 5.2f, dk = y1 + 0.56f;
        foreach (int g in new[] { -1, 1 })
        {
            (float, float) D(float a, float b) => g > 0 ? (a, b) : (-b, -a); void V3(float a, float b, float l0, float l1, float d0, float d1, bool top = false) { var (p, q) = D(d0, d1); Vol(s, a, b, l0, l1, p, q, 0.8f, tag ? "we" : plain && a == -X ? "w" : "", null, !top, top ? 0.1f : 0.05f, pRoof); }
            { var (a, b) = D(Z - 23, Z - 0.9f); if (tag && g > 0) { Rounded(s, pTile, -11, a, 15, b, 3, y1); } else Rounded(s, pTile, -15, a, 15, b, 3, y1); foreach (int t in new[] { -1, 1 }) Rounded(s, tag || t * g > 0 ? pTile : pRib, t > 0 ? X - 10.6f : -X + 0.7f, a + 1, t > 0 ? X - 0.7f : -X + 10.6f, b, 2.6f, y1); } Rounded(s, pRib, g > 0 ? X - 9.5f : -X + 1.2f, -6.4f, g > 0 ? X - 1.2f : -X + 9.5f, 6.4f, 2.6f, y1);
            { var (a, b) = D(hz, Z); Cube(s, pWhite, -X, y1, a, X, y1 + 0.5f, b); Pad(s, pDeck, -X + 0.3f, g > 0 ? hz : -13, X - 0.3f, g > 0 ? 13 : -hz, dk); Plate4(s, pSoffit, PL(-X, y1, a), PL(X, y1, a), PL(X, y1, b), PL(-X, y1, b), Vector3.down); } { float a = g > 0 ? hx : -X, b = g > 0 ? X : -hx; Cube(s, pWhite, a, y1, -hz, b, y1 + 0.5f, hz, true); Pad(s, pDeck, a, -hz, b, hz, dk); }
            Body(s, pWhite, g > 0 ? X - 0.3f : -X, -11, g > 0 ? X : -X + 0.3f, 11, y1, y1 + 3.4f);
            V3(-X, -13, y1, y2, 11, Z); V3(-13, 13, y1, y2, 13, Z); V3(13, X, y1, y2, 11, Z); V3(-X, -21, y2, y3, 14, tag && g > 0 ? Z - 2.7f : Z); V3(-21, 21, y2, y3, 16.5f, Z - (tag ? 0.01f : 1.4f)); V3(21, X, y2, y3, 14, tag && g > 0 ? Z - 2.7f : Z);
            V3(-X, -X + 9, y3, y4, 16, Z, true); V3(-12.5f, 13, y3, y4 + (g > 0 ? 0.5f : 0), 17.5f, Z - 2.2f, true); V3(X - 9, X, y3, y4 - 0.6f, 16, Z, true); void R(float a, float b, float y, float d) => Railing(s, a, g * d, b, g * d, y);
            R(-X, -13, y2, 11.15f); R(13, X, y2, 11.15f); R(-13, 13, y2, 13.15f); R(-X, -21, y3, 14.15f); R(-21, 21, y3, 16.65f); R(21, X, y3, 14.15f); R(-X + 9, -12.5f, y3, Z - (tag ? 0.2f : 1.6f)); R(13, X - 9, y3, Z - (tag ? 0.2f : 1.6f)); if (!tag) R(-21, 21, y2, Z - 0.1f); if (tag && g > 0) { R(-X, -X + 8.5f, y2, Z - 0.1f); R(X - 8.5f, X, y2, Z - 0.1f); }
            // 院子里的大楼梯：地面到平台、平台到三层、三层到四层的露台
            float q = g > 0 ? -hz : hz - 1.8f; Flight(s, g > 0 ? 6.4f : -6.4f, 0.1f, q, g > 0 ? 0 : 1, dk - 0.1f, 10.6f, 1.8f, pPaint, pPaint);
            var (e0, _) = D(11.25f, 12.75f); Flight(s, -4.5f, dk, e0, 1, y2 - dk, 8.5f, 1.5f, pPaint, pPaint); Flight(s, 4.5f, dk, e0, 0, y2 - dk, 8.5f, 1.5f, pPaint, pPaint); var (e1, _) = D(14.7f, 16.2f); Flight(s, 12.4f, y2, e1, 0, y3 - y2, 8.6f, 1.5f, pPaint, pPaint);
            Railing(s, -hx, g * hz, hx, g * hz, dk); if (g > 0) { Railing(s, hx, -hz + 2, hx, hz, dk); Railing(s, -hx, -hz, -hx, hz - 2, dk); }
            // 架空层顶上的筒灯
            for (float x = -X + 13; x < X - 12; x += 5.5f) { Cube(s, pLamp, x, y1 - 0.03f, g * 6.4f - 0.1f, x + 0.2f, y1 - 0.01f, g * 6.4f + 0.1f, true); var o = PL(x, 0, g * 6.4f); Glow(new Vector2(o.x, o.z), new Color(1, 0.94f, 0.84f), 0.35f, 6); }
        }
        // 小方石地面、草坪、一圈碎石
        Pad(s, pCobble, -X - 1.2f, -Z - 1.2f, X + 1.2f, Z + 1.2f, 0.06f); Pad(s, pGravel, -hx + 0.4f, -hz + 2, hx - 7.5f, 3.4f, 0.075f); Pad(s, pGrass, -hx + 1, -hz + 2.5f, hx - 8, 2.9f, 0.09f); kit.x = kit.z = 0; kit.turn = 0;
    }
    // A 地块：5×6 的方块院落
    void PlotA(Shape s, float cx, float cz, string[] map, string no)
    {
        const float K = 9.4f; float x0 = cx - K * 2.5f, zz = cz - K * 3; char Cell(int r, int k) => r < 0 || k < 0 || r > 5 || k > 4 ? '0' : map[r][k]; float Top(char q) => q == '0' ? 0 : q == 'P' ? 2 * Storey : (q - '0') * Storey; bool In5(int r, int k) => r >= 0 && k >= 0 && r < 6 && k < 5;
        if (no != null) { char q = Cell(5, 4); Hush(x0 + 5 * K, Top(q) - 1.2f, zz + 6 * K - 3, 1.4f); PText(no, x0 + 5 * K, Top(q) - 1.2f, zz + 6 * K - 3, 2, 1.7f, ink); }
        for (int k = 0; k < 5; k += 2) foreach (int e in new[] { 0, 1 }) { int r = e == 0 ? 5 : 0; if (Cell(r, k) > '0' && Cell(r, k) != 'P') Entry(s, x0 + k * K, zz + r * K, x0 + k * K + K, zz + r * K + K, e, 0.5f); }
        for (int r = 0; r < 6; r++) for (int k = 0; k < 5; k++)
        {
            char q = Cell(r, k); float a = x0 + k * K, b = a + K, z0 = zz + r * K, z1 = z0 + K, H = Top(q) + 0.8f;
            if (q == '0' || q == 'P')
            {
                // 草地上的踏步石；门框墙脚下一条带孔的排水板
                Pad(s, q == '0' ? pGrass : pStone, a, z0, b, z1, 0.06f); for (int i = 0; i < 11; i++) { float u = i * 0.85f + 0.2f, j = Pr(-0.1f, 0.1f); Cube(s, pStone, a + u, 0.05f, z0 + 4.1f + j, a + u + 0.42f, 0.10f, z0 + 5.3f + j); } if (r > 0 && Cell(r - 1, k) == '0' || r < 5 && Cell(r + 1, k) == '0') for (int i = 0; i < 11; i++) { float u = i * 0.85f + 0.2f, j = Pr(-0.1f, 0.1f); Cube(s, pStone, a + 6.2f + j, 0.05f, z0 + u, a + 7.4f + j, 0.10f, z0 + u + 0.42f); }
                if (q == '0')
                {
                    foreach (bool ns in new[] { true, false })
                    {
                        char o = ns ? Cell(r + 1, k) : Cell(r, k + 1); if (!In5(ns ? r + 1 : r, ns ? k : k + 1) || o != '0' && o != 'P') continue; const float t = 0.2f, h = 3.9f; Pad(s, pStone, ns ? a : b - 0.5f, ns ? z1 - 0.5f : z0, ns ? b : b + 0.5f, ns ? z1 + 0.5f : z1, 0.08f);
                        void Wall3(float u0, float u1, float y0, float y1) { if (ns) Cube(s, pWhite, a + u0, y0, z1 - t, a + u1, y1, z1 + t, y0 > 0); else Cube(s, pWhite, b - t, y0, z0 + u0, b + t, y1, z0 + u1, y0 > 0); } Wall3(0, 2.2f, 0, h); Wall3(7.2f, K, 0, h); Wall3(2.2f, 7.2f, 3.1f, h); if (ns) Cube(s, pCap, a, h, z1 - t - 0.03f, b, h + 0.05f, z1 + t + 0.03f); else Cube(s, pCap, b - t - 0.03f, h, z0, b + t + 0.03f, h + 0.05f, z1);
                    }
                    // 贴着两层屋顶爬上去的白楼梯
                    if (Cell(r, k + 1) == '2' && In5(r, k + 1)) Flight(s, b - 1.45f, 0.08f, z0 + 0.6f, 2, 2 * Storey + 0.7f - 0.08f, 8.4f, 1.35f, pPaint, pPaint); if (port.NextDouble() < 0.7) { var tr = PL(a + 2.4f, 0, z0 + 2.2f); sprouts.Add(new Vector2(tr.x, tr.z)); }
                    continue;
                }
            }
            float low = q == 'P' ? Storey : 0; Body(s, pWhite, a, z0, b, z1, low, H, low > 0); if (low > 0) { foreach (float u in new[] { a, b - 0.5f }) foreach (float v in new[] { z0, z1 - 0.5f }) Cube(s, pWhite, u, 0, v, u + 0.5f, low, v + 0.5f); Cube(s, pLamp, a + 4.5f, Storey - 0.05f, z0 + 4.5f, a + 4.9f, Storey - 0.02f, z0 + 4.9f, true); var gl = PL(a + 4.7f, 0, z0 + 4.7f); Glow(new Vector2(gl.x, gl.z), new Color(1, 0.92f, 0.78f), 0.5f, 7); }
            for (int e = 0; e < 4; e++) { float n = Top(e == 0 ? Cell(r + 1, k) : e == 1 ? Cell(r - 1, k) : e == 2 ? Cell(r, k + 1) : Cell(r, k - 1)); if (n + 0.8f < H - 1) Holes(s, Wing(a, z0, b, z1, e), Mathf.Max(low, n == 0 ? 0 : n + 0.8f), H - 0.8f, 0.8f, null, 0.09f); }
        }
    }
    readonly List<Vector2> sprouts = new List<Vector2>();
    // C 地块的长条楼：四排，一半四层一半三层；排和排之间是草地窄巷，两头用玻璃连廊接起来
    void PlotC(Shape s, float x0, float z0, float x1, float z1, string no)
    {
        const float G = Port.Gap; float D = (z1 - z0 - G * 3) / 4, H3 = 3 * Storey + 1, H4 = 4 * Storey + 1; if (no != null) { Hush(x1, 9.6f, z1 - 3, 2.2f); Hush(x1 - 3, 9.6f, z1, 2.2f); PText(no, x1, 9.6f, z1 - 3, 2, 2.1f, ink); PText(no, x1 - 3, 9.6f, z1, 0, 2.1f, ink); }
        for (int b = 0; b < 4; b++)
        {
            float a = z0 + b * (D + G), e = a + D, m = x0 + (x1 - x0) * (b % 2 == 0 ? 0.54f : 0.46f); bool west = b % 2 == 0; foreach (int k in new[] { 2, 3 }) { var w = Wing(x0, a, x1, e, k); quiet.Add((w.At(w.L * 0.3f, 1.8f, 0), 2.6f)); Win(w, w.L * 0.3f - 2.3f, w.L * 0.3f + 2.3f, 0.15f, 3.2f, 0.03f, 0.5f, 1.5f, 1); } if (b == 0) { Entry(s, x0, a, x1, e, 1, 0.27f); Entry(s, x0, a, x1, e, 1, 0.75f); } if (b == 3) { Entry(s, x0, a, x1, e, 0, 0.3f); Entry(s, x0, a, x1, e, 0, 0.72f, 4.2f); }
            Vol(s, x0, m, 0, west ? H4 : H3, a, e, 0.62f, "e", null, false, 0.10f); Vol(s, m, x1, 0, west ? H3 : H4, a, e, 0.62f, "w", null, false, 0.10f); Holes(s, Wing(m - 0.1f, a, m, e, west ? 2 : 3), H3 + 0.2f, H4 - 0.6f, 1, Big); float lx = west ? m + 2 : x0 + 2; Pad(s, pDeck, lx, a + 1, lx + (x1 - x0) * 0.4f, e - 1, H3 - 0.65f); Cube(s, pLight, lx + 4, H3 - 0.7f, a + 3, lx + 9, H3 + 1.9f, a + 7);
            if (b == 3) continue; Pad(s, pGrass, x0, e, x1, e + G, 0.06f); for (float x = x0 + 0.4f; x < x1; x += 1.05f) Cube(s, pStone, x, 0.05f, e + 1.7f, x + 0.5f, 0.1f, e + 2.8f);
            if (b == 1) { Tie(s, (x0 + x1) / 2 - 2.4f, (x0 + x1) / 2 + 2.4f, e, e + G, 2, 2); continue; } Tie(s, x0 + 2.6f, x0 + 8.6f, e, e + G, 1, 3); Tie(s, x1 - 8.6f, x1 - 2.6f, e, e + G, 1, 3); Flight(s, x0 + 9, 0.08f, e + 0.1f, 0, Storey, 8, 1.4f, pPaint, pRail);
        }
    }
    /// 排与排之间的连廊：一层层白楼板，外沿栏杆，里面整面玻璃
    void Tie(Shape s, float x0, float x1, float z0, float z1, int f0, int f1) { for (int f = f0; f <= f1; f++) { float y = f * Storey; Cube(s, pWhite, x0, y - 0.25f, z0, x1, y + 0.12f, z1, true); foreach (int k in new[] { 2, 3 }) { var w = Wing(x0 + 1.1f, z0, x1 - 1.1f, z1, k); if (f < f1 || f0 == f1) Win(w, 0, w.L, y + 0.12f, y + Storey - 0.25f, 0, 0.05f, 1.1f, 1); } foreach (float x in new[] { x0 + 0.06f, x1 - 0.06f }) Screen4(s, x, z0, x, z1, y + 0.12f); } if (f0 == f1) Cube(s, pWhite, x0, (f1 + 1) * Storey - 0.25f, z0, x1, (f1 + 1) * Storey, z1, true); }
    // 15 号楼：八个方块围着一块草地，底层往里收，上面挑出来，空中用波纹板连廊串起来
    void Pinwheel(Shape s)
    {
        Pad(s, pGrass, 8, -108, 78, -48, 0.06f); foreach (var (a, b, c2, d) in new[] { (28.5f, -98f, 38.7f, -95.5f), (52, -99f, 60, -96.5f), (33, -76f, 58, -73.5f), (54.2f, -92f, 56.6f, -48f), (34.4f, -108f, 36.8f, -48f), (8f, -71.5f, 36, -69f) }) Pad(s, pStone, a, b, c2, d, 0.08f);
        const float y0 = 4.7f; { Hush(78, 9.4f, -50.4f, 2); Hush(75.4f, 9.4f, -47.8f, 2); PText("15", 78, 9.4f, -50.4f, 2, 2.1f, ink); PText("15", 75.4f, 9.4f, -47.8f, 0, 2.1f, ink); }
        foreach (var q in Port.Pin)
        {
            var f = Port.Foot(q); float H = q[4] * Storey + 1; bool near = q[0] < 40; Entry(s, f[0], f[1], f[2], f[3], q[3] > -60 ? 0 : q[1] < -100 ? 1 : near ? 3 : 2, 0.5f, 3); Vol(s, f[0], f[2], 0, y0 + 0.02f, f[1], f[3], 0.7f, "", null, true, 0);
            // 顶上一层往里缩，留出露台
            float cutX = q[4] > 3 ? 3.6f : 0; bool l = q[0] < 30; float a = q[0] + (cutX > 0 && l ? cutX : 0), b = q[2] - (cutX > 0 && !l ? cutX : 0); float H1 = cutX > 0 ? H - Storey : H; Vol(s, q[0], q[2], y0, H1, q[1], q[3], 0.85f, "", Mixed, false, 0.12f, pDeck); if (cutX > 0) Vol(s, a, b, H1 - 0.7f, H, q[1], q[3], 0.8f, "", Mixed, false, 0.22f); if (q[4] > 3) Cube(s, pLight, (a + b) / 2 - 2, H - 0.7f, q[1] + 3, (a + b) / 2 + 2, H + 1.7f, q[1] + 6.5f);
        }
        foreach (var (a, z0, b, z1, f) in new[] { (28.5f, -101.5f, 38.7f, -95f, 2), (52f, -101.4f, 58.6f, -94.9f, 2), (19.5f, -94.6f, 25.5f, -88.1f, 1), (59f, -92.4f, 65.5f, -81.6f, 2), (25.5f, -74.8f, 31.5f, -64.5f, 2), (32.7f, -62f, 38.7f, -55.5f, 2), (52f, -62f, 62f, -55.5f, 1), (65.5f, -68.2f, 72f, -62f, 2) }) { float y = f * Storey + 0.8f, y1 = y + 3.6f; Cube(s, pRib, a, y, z0, b, y1, z1, true); Pad(s, pDeck, a, z0, b, z1, y1 + 0.02f); bool ax = Mathf.Min(Mathf.Abs(a - 28.5f), Mathf.Abs(a - 52), Mathf.Abs(a - 32.7f)) < 0.1f; if (ax) { Screen4(s, a, z0 + 0.05f, b, z0 + 0.05f, y1); Screen4(s, a, z1 - 0.05f, b, z1 - 0.05f, y1); } else { Screen4(s, a + 0.05f, z0, a + 0.05f, z1, y1); Screen4(s, b - 0.05f, z0, b - 0.05f, z1, y1); } }
        foreach (var (x, z) in new[] { (44f, -78f), (48f, -74f), (36f, -90f), (55f, -88f), (56f, -65f), (35f, -52f) }) { var t = PL(x, 0, z); sprouts.Add(new Vector2(t.x, t.z)); }
    }
    // 23 号楼：两层基座，屋顶花园上架着五个高低不同的玻璃盒
    void Block23(Shape s)
    {
        const float x0 = 98, z0 = -185, x1 = 149, z1 = -134, H = 8.9f; Hush(x0 + 2.6f, 7, z1, 2.4f); Hush(x0, 7, z1 - 2.6f, 2.4f); PText("23", x0 + 2.6f, 7, z1, 0, 1.9f, ink); PText("23", x0, 7, z1 - 2.6f, 3, 1.9f, ink); foreach (float u in new[] { 0.28f, 0.72f }) { Entry(s, x0, z0, x1, z1, 0, u, 3); Entry(s, x0, z0, x1, z1, 3, u, 3); } Entry(s, x0, z0, x1, z1, 2, 0.5f);
        // 二层西面和南面各有一段通长的玻璃
        { var w = Wing(x0, z0, x1, z1, 0); float L = w.L; float a = Vector3.Dot(PL(130, 0, z1) - w.P, w.T); Win(w, a - 9, a + 9, 4.7f, 7.9f, 0.03f, 0.3f, 1.5f); for (float u = -8; u < 9; u += 2) quiet.Add((w.At(a + u, 6.2f, 0), 2)); w = Wing(x0, z0, x1, z1, 3); a = Vector3.Dot(PL(x0, 0, -168) - w.P, w.T); Win(w, a - 7, a + 7, 4.7f, 7.9f, 0.03f, 0.3f, 1.5f); for (float u = -6; u < 7; u += 2) quiet.Add((w.At(a + u, 6.2f, 0), 2)); }
        Vol(s, x0, x1, 0, H, z0, z1, 0.62f, "", null, false, 0.03f, pDeck); float roof = H - 0.68f;
        // 屋顶花园：抬高的种植池、草、玻璃栏板和小楼梯
        foreach (var (a, b, c2, d, h) in new[] { (100f, -168f, 108f, -160f, 1f), (118f, -183f, 125f, -172f, 1.6f), (117f, -166f, 128f, -160f, 2.4f), (109.5f, -157f, 115f, -149f, 1.6f), (131f, -146f, 139f, -136f, 1.2f), (132f, -168f, 135f, -150f, 0.8f), (101f, -141f, 112f, -136f, 0.9f) }) { Body(s, pWhite, a, b, c2, d, roof, H + h, false, false, pGrass); Screen4(s, a, b, c2, b, H + h); Screen4(s, a, d, c2, d, H + h); for (int i = 0; i < 4; i++) Bush(s, Pr(a + 1, c2 - 1), H + h - 0.7f, Pr(b + 1, d - 1), Pr(0.4f, 0.7f)); if (h > 1.1f) Roofed(s, (a + c2) / 2, H + h - 0.7f, (b + d) / 2); }
        Flight(s, 128.3f, roof, -165, 0, 3, 5, 1.2f, pPaint, pRail); Flight(s, 109, roof, -147.5f, 1, 2, 4, 1.2f, pPaint, pRail);
        foreach (var (a, c0, b, e, y0, y1) in new[] { (99.7f, -180.2f, 115.6f, -170f, 11.8f, 16.6f), (126.7f, -186.5f, 141.6f, -170f, 11.4f, 16.2f), (93.6f, -159f, 108.9f, -143.8f, 11.2f, 19.6f), (136f, -163.7f, 151f, -148f, 13.4f, 18.2f), (114.8f, -147.6f, 129.8f, -132f, 12.4f, 20.4f) })
        {
            float mx = Mathf.Clamp((a + b) / 2, x0 + 4, x1 - 4), mz = Mathf.Clamp((c0 + e) / 2, z0 + 4, z1 - 4); Cube(s, pWhite, mx - 3.4f, roof, mz - 3.4f, mx + 3.4f, y0, mz + 3.4f); Plate4(s, pSteel, PL(a, y0 - 0.3f, c0), PL(b, y0 - 0.3f, c0), PL(b, y0 - 0.3f, e), PL(a, y0 - 0.3f, e), Vector3.down); int fl = y1 - y0 > 6 ? 2 : 1; float fh = (y1 - y0) / fl;
            for (int k = 0; k < 4; k++) { var w = Wing(a, c0, b, e, k); Pane(s, pRail, w, 0, w.L, y0 - 0.3f, y0, 0); for (int f = 0; f < fl; f++) Win(w, 0, w.L, y0 + f * fh, y0 + (f + 1) * fh, 0, 0.02f, 1.3f, 3); int n = Mathf.RoundToInt(w.L / 1.3f); for (int i = 0; i <= n; i++) Fins(s, pRail, w, Mathf.Min(i * w.L / n, w.L - 0.06f), Mathf.Min(i * w.L / n, w.L - 0.06f), y0 - 0.3f, y1 + 0.35f, 1, 0.14f); Pane(s, pRail, w, 0, w.L, y1, y1 + 0.35f, 0); }
            Pad(s, pRoof, a, c0, b, e, y1 + 0.3f); Cube(s, pLight, mx - 2.4f, y1, mz - 2.4f, mx + 2.4f, y1 + 1.6f, mz + 2.4f); var gl = PL((a + b) / 2, 0, (c0 + e) / 2); Glow(new Vector2(gl.x, gl.z), new Color(0.9f, 0.95f, 1), 0.3f, 14);
        }
    }
    void Roofed(Shape s, float x, float y, float z) { var o = PL(x, y, z); float h = Pr(1.3f, 1.8f); s.Rod(pBark, o, o + Vector3.up * h, 0.07f, 0.05f, 6); for (int k = 0; k < 5; k++) { float a = k * 1.26f; s.Rod(pBark, o + Vector3.up * h * 0.9f, o + V(Mathf.Cos(a) * 0.9f, h + 0.9f, Mathf.Sin(a) * 0.9f), 0.03f, 0.01f, 4); } for (int i = 0; i < 46; i++) { var d = V(Pr(-1, 1), Pr(-0.4f, 1), Pr(-1, 1)).normalized; Card(o + Vector3.up * (h + 0.7f) + Vector3.Scale(d, V(1.3f, 0.9f, 1.3f)) * Pr(0.5f, 1), d, Pr(0.25f, 0.42f)); } }
    Material pBark, pTopi; Walls foliage;
    void Card(Vector3 q, Vector3 nor, float s) { foliage.Room(4, 6); var r = Vector3.Cross(Vector3.up, nor); r = r.sqrMagnitude < 0.01f ? Vector3.right : r.normalized; var up = Vector3.Cross(nor, r); float t = Pr(0, 6.28f); var r2 = r * Mathf.Cos(t) + up * Mathf.Sin(t); up = up * Mathf.Cos(t) - r * Mathf.Sin(t); int b = foliage.v.Count; for (int i = 0; i < 4; i++) { float x = i == 1 || i == 2 ? 1 : -1, y = i > 1 ? 1 : -1; foliage.v.Add(q + r2 * x * s + up * y * s); foliage.n.Add(nor); foliage.uv.Add(new Vector2((x + 1) / 2, (y + 1) / 2)); foliage.col.Add(Color.white); } foliage.t.Add(b); foliage.t.Add(b + 1); foliage.t.Add(b + 2); foliage.t.Add(b); foliage.t.Add(b + 2); foliage.t.Add(b + 3); }
    /// 修成球的灌木
    void Bush(Shape s, float x, float y, float z, float r) { var o = PL(x, y + r * 0.62f, z); s.Rod(pLeaf, o - Vector3.up * r * 0.6f, o, r * 0.55f, r * 0.8f, 7).Rod(pLeaf, o, o + Vector3.up * r * 0.7f, r * 0.8f, r * 0.35f, 7); int n = Mathf.RoundToInt(16 + r * 18); for (int i = 0; i < n; i++) { var d = V(Pr(-1, 1), Pr(-0.5f, 1), Pr(-1, 1)).normalized; Card(o + Vector3.Scale(d, V(r, r * 0.85f, r)), d, r * 0.34f); } }
    /// 沿着楼脚种一圈，避开门、路和小径
    void Shrubs(Shape s, float x0, float z0, float x1, float z1) { for (int k = 0; k < 4; k++) { var w = Wing(x0, z0, x1, z1, k); for (float u = Pr(1, 3); u < w.L - 1; u += Pr(1.5f, 4.2f)) { var g = w.At(u, 0, Pr(1.3f, 2)); var l = Port.In(g.x + c.org.x, g.z + c.org.y); if (OnLane(l.x, l.y, 1) || Blocked(g, 1.7f)) continue; Bush(s, l.x, 0.05f, l.y, Pr(0.35f, 0.62f)); } } }
    bool Blocked(Vector3 g, float r) { foreach (var p in paths) if ((p - g).sqrMagnitude < r * r + 1) return true; return c.Wall(new Vector2(g.x, g.z), 3) < 0.8f; }
    void Center2(Shape s)
    {
        // 西塔楼：深色金属网两端包到顶，中间白框玻璃，底下架空门廊
        Bulk(s, -150, -20, -137, 12, 0, 45, "mesh", w2: "none"); PText("汽车·创新港", -143.6f, 41.5f, 12.36f, 0, 1.9f, new Color(0.75f, 0.78f, 0.8f), 1.2f); { var w = Wing(-150, -20, -137, 12, 3); Pane(s, pMesh, w, 0, 5.6f, 0, 45, 0.32f); Pane(s, pMesh, w, 25.4f, 32, 0, 45, 0.32f); var m = new Facet { P = w.At(5.6f, 0, 0), T = w.T, N = w.N, L = 19.8f }; Skin(s, m, 9.4f, 45, pWhite, 1.12f, 0.2f, 0.95f, 3.25f, false); Skin(s, m, 0, 9.2f, pDark, 2.2f, 0.08f, 0.15f, 4.3f, false); Cube(s, pWhite, -152.6f, 8.3f, -14.9f, -150, 9.4f, 5.9f, true); Cube(s, pWhite, -152.4f, 4.2f, -14.4f, -150, 4.6f, 5.4f, true); Railing(s, -152.3f, -14.4f, -152.3f, 5.4f, 4.6f); foreach (float z in new[] { -14.5f, -7.9f, -1.3f, 5 }) Cube(s, pWhite, -152.5f, 0, z - 0.35f, -151.8f, 8.3f, z + 0.35f); for (int f = 0; f < 9; f++) for (int k = 0; k < 18; k++) if ((k * 7 + f * 3) % 5 < 3) Cube(s, pWhite, -150.55f, 9.5f + f * 3.956f, -14 + k * 1.08f, -150.3f, 13.2f + f * 3.956f, -13.9f + k * 1.08f); foreach (float y in new[] { 45.6f, 46.8f, 48 }) { foreach (float z in new[] { -20f, 12 }) Cube(s, pDark, -150, y, z - 0.06f, -137, y + 0.12f, z + 0.06f); foreach (float x in new[] { -150f, -137 }) Cube(s, pDark, x - 0.06f, y, -20, x + 0.06f, y + 0.12f, 12); } for (int k = 0; k <= 16; k++) foreach (float x in new[] { -150f, -137 }) Cube(s, pDark, x - 0.05f, 45, -20 + k * 2, x + 0.05f, 48.1f, -19.9f + k * 2); }
        Bulk(s, -150, -38, -137, -20.1f, 0, 12.6f, "wb", roof: pGrass); Bulk(s, -136.9f, -36, -100, 13, 0, 12, "wb", n2: "blue", roof: pDeck); for (int i = 0; i < 6; i++) { float x = -133 + i % 3 * 11, z = -31 + i / 3 * 23; Cube(s, pGrass, x, 11.7f, z, x + 7.5f, 12.1f, z + 13); }
        foreach (var (a, b) in new[] { (-36f, -30f), (-13f, -7f), (7f, 12f) }) foreach (float y in new[] { 4.5f, 8.4f })
        {
            // 钢连桥：格栅底、边梁、深色栏杆；最北那座二层是封闭的玻璃桥
            Cube(s, pSteel, -100, y + 0.25f, a, -79.9f, y + 0.4f, b, true); foreach (float z in new[] { a, b - 0.25f }) Cube(s, pSteel, -100, y - 0.15f, z, -79.9f, y + 0.45f, z + 0.25f, true); for (float x = -99.5f; x < -80; x += 0.42f) Cube(s, pCap, x, y + 0.12f, a + 0.25f, x + 0.1f, y + 0.26f, b - 0.25f, true); bool shut = a < -30 && y < 5; if (!shut) { Railing(s, -100, a + 0.1f, -80, a + 0.1f, y + 0.4f, pCap); Railing(s, -100, b - 0.1f, -80, b - 0.1f, y + 0.4f, pCap); continue; }
            foreach (int k in new[] { 0, 1 }) { var w = Wing(-100, a + 0.12f, -80, b - 0.12f, k); Win(w, 0, w.L, y + 0.45f, 8.25f, 0, 0.03f, 1.4f, 1); for (float u = 0; u <= w.L; u += 2.86f) Bar(s, pSteel, w.At(u, y + 0.4f, 0.06f), w.At(u, 8.3f, 0.06f), 0.07f); }
        }
        const float Y = 4.3f; Bulk(s, -80, -36, -32, -25, 0, 12, "blue", s2: "wb", roof: pGrass); Bulk(s, -80, 3, -32, 13, Y, 12, "wb", roof: pDeck); Bulk(s, -80, -25, -71, 3, Y, 12, "wb", roof: pGrass); Plate4(s, pSoffit, PL(-80, Y - 0.02f, 3), PL(-32, Y - 0.02f, 3), PL(-32, Y - 0.02f, 13), PL(-80, Y - 0.02f, 13), Vector3.down); for (float x = -79.5f; x < -32; x += 6.6f) foreach (float z in new[] { 3.6f, 12.4f }) { Cube(s, pWhite, x - 0.35f, 0, z - 0.35f, x + 0.35f, Y, z + 0.35f); Stake(x, z, 0.4f); } // 院子三面挂着黄色陶管，底层是整面玻璃
        { var w = Wing(-80, -36, -32, -25, 0); Tubes(s, w, 9.4f, w.L - 0.4f, Y + 0.1f, 11.9f); w = Wing(-80, -25, -71, 3, 2); Tubes(s, w, 0.4f, w.L - 0.4f, Y + 0.1f, 11.9f); w = Wing(-80, 3, -32, 13, 1); Tubes(s, w, 0.4f, w.L - 9.4f, Y + 0.1f, 11.9f); w = Wing(-78, 5, -62, 11, 0); foreach (var (a, b, c2, d) in new[] { (-78f, 5.4f, -63f, 11.2f), (-44f, 5.4f, -34f, 11.2f) }) { for (int k = 0; k < 4; k++) { w = Wing(a, b, c2, d, k); Win(w, 0, w.L, 0.1f, Y, 0, 0.05f, 1.5f, 1); } for (float x = a; x <= c2; x += 1.5f) foreach (float z in new[] { b, d }) Stake(x, z, 0.8f); } }
        foreach (float z in new[] { -19f, -11 }) Cube(s, pWhite, -80, 0, z - 0.35f, -79.3f, Y, z + 0.35f);
        Cube(s, pSun, -61, 0.1f, 8.9f, -46, Y, 9.2f); for (float x = -60; x < -46; x += 1.5f) Stake(x, 9, 0.3f); Pad(s, pStone, -81.5f, -25, -32, 14.5f, 0.06f); Pad(s, pGravel, -67.6f, -21.6f, -46.4f, -3.4f, 0.075f); Pad(s, pGrass, -67, -21, -47, -4, 0.09f); Pad(s, pDeck, -66, -20, -48, -5, 0.11f); foreach (var (x, z) in new[] { (-62f, -16f), (-57f, -9f), (-52f, -16f), (-63f, -8f) }) { Vector3 o = PL(x, 0.15f, z), up = Vector3.up; s.Rod(pDark, o, o + up * 0.75f, 0.04f, -1, 6).Rod(pDark, o + up * 0.74f, o + up * 0.78f, 0.55f, -1, 14); for (int k = 0; k < 4; k++) { float a = k * 1.57f + 0.5f; Cube(s, pDeck, x + Mathf.Cos(a) - 0.22f, 0.15f, z + Mathf.Sin(a) - 0.22f, x + Mathf.Cos(a) + 0.22f, 0.62f, z + Mathf.Sin(a) + 0.22f); } Stake(x, z, 0.8f); } Parasol(s, -59.6f, -12.6f); Parasol(s, -54.4f, -12.2f);
        // 白色张拉膜
        { Vector3 o = PL(-41, 0, -5), up = Vector3.up; const int n = 24; Vector3 Q(int i, float r, float y) { float a = i * Mathf.PI * 2 / n; return o + V(Mathf.Cos(a) * r, y - (r > 6 ? 0.5f * Mathf.Abs(Mathf.Sin(3 * a)) : 0), Mathf.Sin(a) * r); } float[] rr = { 7, 4.2f, 2.2f, 0.9f, 0.15f }, yy = { 4.1f, 5, 6.1f, 7.5f, 9.1f }; for (int j = 0; j < 4; j++) for (int i = 0; i < n; i++) { Plate4(s, pPaint, Q(i, rr[j], yy[j]), Q(i + 1, rr[j], yy[j]), Q(i + 1, rr[j + 1], yy[j + 1]), Q(i, rr[j + 1], yy[j + 1]), up); Plate4(s, pPaint, Q(i, rr[j], yy[j] - 0.03f), Q(i + 1, rr[j], yy[j] - 0.03f), Q(i + 1, rr[j + 1], yy[j + 1] - 0.03f), Q(i, rr[j + 1], yy[j + 1] - 0.03f), -up); } s.Rod(pRail, o, o + up * 9.4f, 0.1f); Stake(-41, -5, 0.3f); }
        // 酒店塔楼：西面白墙方窗，东面土黄板加一条条窗带，顶上一圈深色百叶
        Bulk(s, -32, -23, -18, 13, 8.2f, 41.4f, "gold", s2: "blank", n2: "blank", w2: "punch"); Cube(s, pMesh, -32.7f, 41.2f, -23.7f, -17.3f, 45, 13.7f, true); Cube(s, pWhite, -32, 0, 7.5f, -18, 8.2f, 13); Bulk(s, -32, -23, -18, -4, 0, 8.2f, "wb", s2: "glass"); foreach (float x in new[] { -31.5f, -18.9f }) Cube(s, pWhite, x, 0, 1.2f, x + 0.9f, 8.2f, 2.1f); Plate4(s, pSoffit, PL(-32, 8.18f, -4), PL(-18, 8.18f, -4), PL(-18, 8.18f, 7.5f), PL(-32, 8.18f, 7.5f), Vector3.down); Pad(s, pStone, -33, -4, -16, 8, 0.07f); Bulk(s, -32, -36, -18, -23.1f, 0, 12, "blue");
        // 中轴广场上的能源中心：格栅围起来的井口和玻璃顶
        foreach (var (a, b, c2, d, h) in new[] { (-14.5f, -30f, -9.5f, -14f, 2.6f), (-14.5f, -6f, -10.5f, 8f, 1.3f) }) { for (int k = 0; k < 4; k++) { var w = Wing(a, b, c2, d, k); Fins(s, pSteel, w, 0, w.L - 0.06f, 0, h, 0.16f, 0.05f); } Cube(s, pSteel, a - 0.1f, h, b - 0.1f, c2 + 0.1f, h + 0.12f, d + 0.1f, true); for (float z = b + 0.8f; z < d; z += 1.4f) Stake((a + c2) / 2, z, 2.3f); }
        Bulk(s, -143, 27, -88, 86, 0, 20, "fins"); Bulk(s, -69, 34, -35, 74, 8.6f, 43, "fins"); Bulk(s, -69, 34, -26, 86, 0, 8.6f, "wide", roof: pGrass); PText("12", -66, 11.6f, 33.6f, 1, 2.4f, ink); Bulk(s, -74, 105, -24, 161, 0, 24, "finsW", roof: pDeck); Bulk(s, -144, 132, -109, 169, 14, 47, "fins"); Bulk(s, -144, 105, -88, 169, 0, 14, "fins");
        Bulk(s, 22, 34, 53, 83, 0, 16.5f, "fins", s2: "blue");
        // 餐饮楼：临街一溜玻璃店面，中间一条内街，上面白板和土黄板的盒子错着放
        Bulk(s, 16, -36, 73, -17, 0, 4.4f, "glass"); Bulk(s, 27, -36, 73, -17, 4.4f, 16.6f, "panel", s2: "blue"); Bulk(s, 16, -34, 26.8f, -17, 4.4f, 8.6f, "gold", roof: pDeck); Bulk(s, 16, -11, 73, 22, 0, 4.4f, "glass"); Bulk(s, 16, -11, 73, 22, 4.4f, 12.8f, "panel", n2: "gold"); Cube(s, pMesh, 42, 12.4f, -2, 66, 15.4f, 15); Pad(s, pStone, 14.5f, -39, 74.5f, 24, 0.06f); foreach (float x in new[] { 24f, 44, 63 }) { Cube(s, pSteel, x, 8.2f, -17, x + 3, 8.5f, -11, true); Railing(s, x, -17, x, -11, 8.5f, pCap); Railing(s, x + 3, -17, x + 3, -11, 8.5f, pCap); } Flight(s, 30, 0.08f, -16.6f, 0, 4.3f, 9, 1.6f, pStone, pCap); for (float x = 18; x < 72; x += 9) foreach (float z in new[] { -17.4f, -10.6f }) { Cube(s, pLamp, x, 4.05f, z - 0.05f, x + 1.4f, 4.12f, z + 0.05f, true); var o = PL(x, 0, z); Glow(new Vector2(o.x, o.z), new Color(1, 0.9f, 0.75f), 0.5f, 7); }
        // 东头的九层塔楼：两端深色竖片，中间白窗带
        Bulk(s, 88.9f, -36, 133.8f, 15, 0, 12.8f, "slate", n2: "wb"); Bulk(s, 134, -36, 148, -18, 0, 12.8f, "wb"); Bulk(s, 134, -17.8f, 148, 15, 0, 38, "wb", s2: "mesh", n2: "mesh"); foreach (int k in new[] { 2, 3 }) { var w = Wing(134, -17.8f, 148, 15, k); foreach (float a in new[] { 0.1f, w.L - 6.4f }) { Pane(s, pSlate, w, a, a + 6.3f, 0, 38, 0.34f); Fins(s, pCap, w, a, a + 6.3f, 0.3f, 39.4f, 0.5f, 0.62f); } } foreach (float y in new[] { 38.6f, 39.8f, 41 }) { Cube(s, pCap, 134, y, -17.9f, 148, y + 0.1f, -17.7f, true); Cube(s, pCap, 134, y, 14.9f, 148, y + 0.1f, 15.1f, true); foreach (float x in new[] { 134f, 148 }) Cube(s, pCap, x - 0.05f, y, -17.8f, x + 0.05f, y + 0.1f, 15, true); }
        // 连着两块地的空中玻璃廊
        Cube(s, pSteel, 73, 8.3f, -12.6f, 89, 8.7f, -9.4f, true); foreach (int k in new[] { 0, 1 }) { var w = Wing(73, -12.5f, 89, -9.5f, k); Win(w, 0, w.L, 8.7f, 11.9f, 0, 0.03f, 1.4f, 1); } Cube(s, pSteel, 73, 11.9f, -12.6f, 89, 12.2f, -9.4f, true);
    }
    void Stake(float x, float z, float r) { var q = PL(x, 0, z); c.Block(new Vector2(q.x, q.z), r); }
    void Parasol(Shape s, float x, float z) { Vector3 o = PL(x, 0, z), up = Vector3.up; s.Rod(pDark, o, o + up * 3, 0.035f, -1, 6); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4, b = a + Mathf.PI / 4; Vector3 p = o + V(Mathf.Cos(a) * 1.8f, 2.4f, Mathf.Sin(a) * 1.8f), q = o + V(Mathf.Cos(b) * 1.8f, 2.4f, Mathf.Sin(b) * 1.8f), t = o + up * 3.1f; s.Poly(pRed, p, q, t).Poly(pRed, q, p, t); } Stake(x, z, 0.3f); }
    void Hut(Shape s, float x, float z, bool dark)
    {
        var k = dark ? pDark : pLight; const float w = 1.15f; Cube(s, k, x - w, 0.05f, z - w, x + w, 1, z + w); for (int q = 0; q < 4; q++) { var f = Wing(x - w + 0.03f, z - w + 0.03f, x + w - 0.03f, z + w - 0.03f, q); Win(f, 0, f.L, 1, 2.45f, 0, 0.03f, 1.1f, 1); } foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Cube(s, k, x + a * w - 0.06f, 1, z + b * w - 0.06f, x + a * w + 0.06f, 2.45f, z + b * w + 0.06f); var o = PL(x, 0, z); var up = Vector3.up;
        if (dark) for (int i = 0; i < 4; i++) s.Rod(i % 2 > 0 ? pDark : pGrey, o + up * (2.46f + i * 0.13f), o + up * (2.59f + i * 0.13f), 1.75f - i % 2 * 0.16f, -1, 24); else { Cube(s, pLight, x - 1.3f, 2.45f, z - 1.3f, x + 1.3f, 2.6f, z + 1.3f, true); s.Rod(pGrey, o + up * 2.6f, o + up * 3.2f, 1.7f, 0.05f, 4); } Stake(x, z, 1.5f); Glow(new Vector2(o.x, o.z), new Color(1, 0.86f, 0.66f), 0.7f, 9);
    }
    /// 道闸：黄黑底座、蓝色机箱、红白杆。都抬着，车能直接过
    void Gate(Shape s, float x, float z, bool alongX) { for (int i = 0; i < 8; i++) { float f = -1.6f + i * 0.4f; if (alongX) Cube(s, i % 2 > 0 ? pSun : pDark, x - 0.24f, 0, z + f, x + 0.24f, 0.2f, z + f + 0.4f); else Cube(s, i % 2 > 0 ? pSun : pDark, x + f, 0, z - 0.24f, x + f + 0.4f, 0.2f, z + 0.24f); } Cube(s, pDark, x - 0.17f, 0.2f, z - 0.17f, x + 0.17f, 1.16f, z + 0.17f); Cube(s, pBlue, x - 0.19f, 0.5f, z - 0.19f, x + 0.19f, 0.98f, z + 0.19f); for (int i = 0; i < 8; i++) Cube(s, i % 2 > 0 ? pRed : pPaint, x - 0.04f + i * 0.045f, 1.1f + i * 0.37f, z - 0.04f, x + 0.05f + i * 0.045f, 1.1f + (i + 1) * 0.37f, z + 0.04f); }
    void Totem(Shape s, float x, float z, int side) { bool ns = side < 2; float a = ns ? 0.72f : 0.25f, b = ns ? 0.25f : 0.72f; Cube(s, pBlue, x - a - 0.05f, 0.05f, z - b - 0.05f, x + a + 0.05f, 5.4f, z + b + 0.05f); Cube(s, pLight, x - a + (ns ? 0.06f : -0.07f), 0.1f, z - b + (ns ? -0.07f : 0.06f), x + a - (ns ? 0.06f : -0.07f), 5.3f, z + b - (ns ? -0.07f : 0.06f)); foreach (int k in new[] { side, side ^ 1 }) PText("汽\n车\n·\n创\n新\n港", x + (k == 2 ? a + 0.07f : k == 3 ? -a - 0.07f : 0), 3, z + (k == 0 ? b + 0.07f : k == 1 ? -b - 0.07f : 0), k, 0.62f, new Color(0.10f, 0.12f, 0.15f), 0.8f); Stake(x, z, 0.8f); var o = PL(x, 0, z); Glow(new Vector2(o.x, o.z), new Color(0.9f, 0.95f, 1), 0.7f, 8); }
    /// 一段铁栏杆：方立柱，上下两道横杆，十三厘米一根竖条
    void Bars(Shape s, Material m, float x0, float z0, float x1, float z1, float h)
    {
        Vector3 a = PL(x0, 0, z0), b = PL(x1, 0, z1), d = (b - a).normalized, n = Vector3.Cross(Vector3.up, d), up = Vector3.up; float L = (b - a).magnitude; s.Rod(m, a, a + up * (h + 0.06f), 0.045f, -1, 4).Rod(m, a + up * 0.22f, b + up * 0.22f, 0.022f, -1, 4).Rod(m, a + up * (h - 0.16f), b + up * (h - 0.16f), 0.022f, -1, 4);
        int k = Mathf.Max(1, Mathf.RoundToInt(L / 0.13f)); for (int i = 1; i < k; i++) { var o = a + d * (L * i / k); Vector3 e = d * 0.01f, t = up * h, g = up * 0.1f; Plate4(s, m, o - e + g, o + e + g, o + e + t, o - e + t, n); Plate4(s, m, o - e + g, o + e + g, o + e + t, o - e + t, -n); }
    }
    /// 别家的围栏：一根根方墩子，中间栏杆，底下矮墙；碰到马路、楼就断开
    void Fence(Shape s, Material pier, Material bar, float x0, float z0, float x1, float z1, float h, float span)
    {
        float L = new Vector2(x1 - x0, z1 - z0).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / span)); float dx = (x1 - x0) / n, dz = (z1 - z0) / n; bool X = Mathf.Abs(dx) > Mathf.Abs(dz);
        for (int i = 0; i < n; i++) { float a = x0 + dx * i, b = z0 + dz * i; bool ok = true; for (int j = 0; j <= 4 && ok; j++) { var m = PL(a + dx * j / 4, 0, b + dz * j / 4); var p = new Vector2(m.x, m.z); int k = City.Index(p); ok = k >= 0 && c.cell[k] == 2 && c.Kerb(p) > 1.4f && c.Wall(p, 2) > 0.5f; } if (!ok) continue;
            Cube(s, pier, a - 0.2f, 0, b - 0.2f, a + 0.2f, h + 0.15f, b + 0.2f); Cube(s, pCurb, a - 0.25f, h + 0.15f, b - 0.25f, a + 0.25f, h + 0.24f, b + 0.25f, true); if (X) Cube(s, pier, a, 0, b - 0.1f, a + dx, 0.45f, b + 0.1f); else Cube(s, pier, a - 0.1f, 0, b, a + 0.1f, 0.45f, b + dz); Bars(s, bar, a, b, a + dx, b + dz, h); for (float t = 0.4f; t < span; t += 0.8f) Stake(a + dx * t / span, b + dz * t / span, 0.45f); }
    }
    /// 沿路种一条修剪过的矮绿篱：离路缘多远由实际路面量出来，路口自动断开
    void Verge(Shape s, bool alongX, float mid, int dir, float off, float u0, float u1, float h, bool balls)
    {
        var at = new List<(float u, float d)>(); for (float u = u0; u < u1; u += 3) for (float d = 2; d < 15; d += 0.25f) { float v = mid + dir * d; var m = alongX ? PL(u + 1.5f, 0, v) : PL(v, 0, u + 1.5f); var p = new Vector2(m.x, m.z); int k = City.Index(p); if (k < 0) break; if (c.cell[k] != 2 || c.Kerb(p) < off) continue; at.Add((u, d)); break; } if (at.Count == 0) return; var q = at.Select(a => a.d).OrderBy(a => a).ToList(); float D = q[q.Count / 2]; int i = 0;
        foreach (var (u, d) in at) { if (Mathf.Abs(d - D) > 0.6f) continue; float v = mid + dir * D; if (OnLane(alongX ? u + 1.5f : v, alongX ? v : u + 1.5f, 3.2f) || ++i % 9 == 0) continue; if (alongX) Hedge(s, pLeaf, u, v, u + 3, v, h, false); else Hedge(s, pLeaf, v, u, v, u + 3, h, false); if (balls && i % 5 == 2) Bush(s, alongX ? u + 1.5f : v + dir * 0.9f, 0, alongX ? v + dir * 0.9f : u + 1.5f, 0.7f); }
    }
    /// 园区四周：安拓路对面的瑞仕华庭小区和舍弗勒厂区、安研路北侧、安虹路南侧、横河港。位置照地图，样子是示意
    void Around(Shape s, Action<float, float, bool> tree)
    {
        Material sand = Km("米色石", 9, "BBAA8A", 0.15f, 0, "concrete_wall_008", 0.5f, 0.238f), brick = Km("褐石", 8, "7A5C48", 0.2f), pale = Km("厂墙", 9, "C4C6C4", 0.15f, 0, "concrete_wall_008", 0.5f, 0.238f);
        // 三条马路两侧的绿化带
        Verge(s, false, -185, 1, 0.7f, -204, 200, 0.62f, false); Verge(s, false, -185, -1, 0.7f, -204, 200, 0.62f, false); Verge(s, true, -216.5f, 1, 0.7f, -178, 170, 0.62f, false); Verge(s, true, -216.5f, -1, 0.7f, -178, 170, 0.62f, false); Verge(s, true, 210.5f, -1, 0.7f, -176, 172, 0.6f, true); Verge(s, true, 221.8f, 1, 0.7f, -176, 172, 0.6f, true); Verge(s, true, 210.5f, 1, 0.55f, -170, 172, 0.75f, true);
        // 瑞仕华庭：米色石墩黑栏杆，大门正对安拓路
        Fence(s, sand, pDark, -197, -205, -197, -133, 2.1f, 5); Fence(s, sand, pDark, -197, -116, -197, -33, 2.1f, 5); Fence(s, sand, pDark, -199, -203, -560, -203, 2.1f, 5);
        foreach (float z in new[] { -132f, -117.5f }) { Cube(s, sand, -198.6f, 0, z - 0.9f, -196.8f, 5.6f, z + 0.9f); Cube(s, brick, -198.8f, 0, z - 1.1f, -196.6f, 1.1f, z + 1.1f); Cube(s, brick, -198.9f, 5.6f, z - 1.2f, -196.5f, 5.95f, z + 1.2f, true); Stake(-197.7f, z, 1.2f); } Cube(s, sand, -198.3f, 4.6f, -131.2f, -197.1f, 5.5f, -118.3f, true); PText("瑞仕华庭", -197.04f, 5.05f, -124.75f, 2, 0.75f, new Color(0.22f, 0.15f, 0.08f), 1.4f); Hut(s, -201, -115.4f, true); foreach (float z in new[] { -130.4f, -119.2f }) Gate(s, -199.4f, z, false);
        // 舍弗勒厂区：浅灰墩子，里面一排高树挡着厂房
        Fence(s, pale, pDark, -201, -25, -201, 188, 1.9f, 6); Fence(s, pale, pDark, -203, 197, -300, 197, 1.9f, 6);
        // 安研路北侧
        Fence(s, sand, pDark, -178, -236, 14, -236, 2, 5); Fence(s, pale, pDark, 30, -236, 170, -236, 2, 6);
        for (float z = -200; z < 190; z += 6.5f) { if (z > -136 && z < -112) continue; tree(-204, z, true); if (z < -30) tree(-212 + Pr(-2, 2), z + 3, false); else tree(-209, z + 3, true); }
        for (float x = -540; x < -206; x += 7) tree(x, -198, true); for (float x = -176; x < 168; x += 7) { tree(x, -240, true); tree(x + 3, -247 + Pr(-2, 2), false); }
        // 安虹路南侧：一条密林带
        for (float x = -178; x < 172; x += 6.5f) for (int k = 0; k < 3; k++) tree(x + Pr(-1.5f, 1.5f), 235 + k * 7.5f + Pr(-1.5f, 1.5f), k != 1);
        // 围栏里侧的林下灌木
        for (int i = 0; i < 420; i++) { int k = i % 3; float x = k == 0 ? Pr(-170.5f, -164) : Pr(-165, 172), z = k == 0 ? Pr(-198, 196) : k == 1 ? Pr(190.5f, 198) : Pr(-201.4f, -200.2f); if (k == 0 && z > -56 && z < 32 || OnLane(x, z, 1.2f)) continue; var g = PL(x, 0, z); if (Blocked(g, 1)) continue; Bush(s, x, 0.02f, z, Pr(0.35f, 0.75f)); }
    }
    /// 绿篱和黑栏杆；碰到马路就断开
    void Hedge(Shape s, Material leaf, float x0, float z0, float x1, float z1, float h, bool rail = true) { float L = new Vector2(x1 - x0, z1 - z0).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / 3)); float dx = (x1 - x0) / n, dz = (z1 - z0) / n; bool alongX = Mathf.Abs(dx) > Mathf.Abs(dz); for (int i = 0; i < n; i++) { float a = x0 + dx * i, b = z0 + dz * i; var m = PL(a + dx / 2, 0, b + dz / 2); int k = City.Index(new Vector2(m.x, m.z)); if (k < 0 || c.cell[k] == 3 || c.cell[k] == 0) continue; float hh = h * Pr(0.94f, 1.06f); if (alongX) Cube(s, leaf, a, 0, b - 0.45f, a + dx + 0.02f, hh - 0.1f, b + 0.45f); else Cube(s, leaf, a - 0.45f, 0, b, a + 0.45f, hh - 0.1f, b + dz + 0.02f); { Vector3 q0 = PL(a, 0, b), q1 = PL(a + dx, 0, b + dz), sd = Vector3.Cross(Vector3.up, (q1 - q0).normalized); for (int j = 0; j < 26; j++) { var o = Vector3.Lerp(q0, q1, Pr(0, 1)); int f = j % 3; Card(f == 0 ? o + sd * Pr(-0.45f, 0.45f) + Vector3.up * (hh - 0.08f) : o + sd * (f == 1 ? 0.47f : -0.47f) + Vector3.up * Pr(0.15f, hh - 0.1f), (f == 0 ? Vector3.up + sd * Pr(-0.4f, 0.4f) : sd * (f == 1 ? 1 : -1) + Vector3.up * Pr(0, 0.6f)).normalized, 0.26f); } } if (rail) Bars(s, pDark, a, b, a + dx, b + dz, 1.9f); for (int j = 0; j < 3; j++) Stake(a + dx * (j + 0.5f) / 3, b + dz * (j + 0.5f) / 3, 0.5f); } }

    class Lane { public float wide; public Vector2[] p; public Lane(float wide, params float[] v) { this.wide = wide; p = new Vector2[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(v[2 * i], v[2 * i + 1]); } }
    /// 车行道：北、西两圈和横竖几条照 OpenStreetMap；南边的环路和楼间短路照设计总平面。中轴不走车
    static readonly Lane[] Lanes = { new Lane(7, -180.2f, 20, -90, 20, -25, 20.5f, 16, 28, 82, 28), new Lane(7, -180, -42.5f, -21, -42.5f, 1, -41, 82, -42.5f, 156, -42.5f), new Lane(7, 84, -194, 82, -42.5f, 82, 36, 86, 186, 86.6f, 205.2f), new Lane(6, -90, 20, -90, -42.5f, -88, -119, -89, -196), new Lane(6, -157, -42.5f, -154, -121, -149.5f, -197, 0, -196, 84, -194, 156, -194), new Lane(5, -154, -121, -88, -119, -29.3f, -117.5f), new Lane(5, 7.3f, -116.5f, 84, -116.5f), new Lane(5, 83, -126.7f, 156, -126.7f), new Lane(6, -1, -196, -1, -213.6f), new Lane(5, -81, 20, -81, 185), new Lane(5, -156, 95.5f, -17.5f, 95.5f), new Lane(6, -156, 20, -156, 185, -4, 186, 124, 185.5f, 156, 185.5f), new Lane(5, 84, 98, 156, 98), new Lane(5, 11, 87, 84, 87), new Lane(9, -4, 205.2f, -4, 186), new Lane(6, 6.5f, 186, 6.5f, 169, 12, 169), new Lane(6, -157, -42.5f, -157.2f, 20), new Lane(5, 156, -194, 156, 185.5f) };
    static float Off(Lane w, float x, float z) { float b = 1e9f; var q = new Vector2(x, z); for (int i = 0; i + 1 < w.p.Length; i++) { Vector2 a = w.p[i], d = w.p[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude); b = Mathf.Min(b, (a + d * t - q).magnitude); } return b; }
    void Campus(Material trunk, Walls leaves)
    {
        if (!Port.Near(c.org)) return; port = new System.Random(20); kit.x = kit.z = 0; kit.turn = 0; Material M(string h, float g = 0.15f, float e = 0, float t = 0) => Models.Mat(h, g, e, t);
        foliage = leaves; pDark = M("202327", 0.4f); pRail = M("AEB4B8", 0.5f, 0, 0.5f); pLamp = M("FFF0D8", 0.3f, 4); pRed = M("A32A22", 0.25f); pSun = M("D8A520", 0.35f); pPaint = M("D9D9D5", 0.35f); pCap = M("53565A", 0.45f, 0, 0.35f); pSteel = M("68717A", 0.4f, 0, 0.2f); pYellow = M("C08F2C", 0.45f); pBark = M("4A4038", 0.1f); pTopi = Km("字篱", 4, "6F8A4E", 0.04f, 0, "leafy_grass", 1.4f, 0.246f);
        pWhite = Km("墙", 1, "D3D2CD", 0.12f, 0, "white_plaster_02", 0.5f, 0.249f, 0.35f, 0.5f); pGrass = Km("草", 4, "FFFFFF", 0.04f, 0, "leafy_grass", 0.5f, 0.246f); pLeaf = Km("篱", 4, "8C9A7E", 0.04f, 0, "leafy_grass", 0.9f, 0.246f); pStone = Km("板", 3, "ACAAA4", 0.18f, 0, "concrete_pavement", 0.5f, 0.184f, 0.8f, 0.8f); pCobble = Km("小方石", 3, "74736F", 0.2f, 0, "concrete_pavement", 1.4f, 0.184f, 1, 1); pLawnPave = Km("植草砖", 3, "87907A", 0.1f, 0, "concrete_pavement", 1, 0.184f, 0.9f, 1); pGravel = Km("碎石", 9, "7C7B78", 0.15f, 0, "asphalt_02", 0.9f, 0.11f, 1, 1.6f);
        pTile = Km("玻璃砖", 5, "8A9E97", 0.82f, 0.05f); pRib = Km("竖纹板", 6, "A2A6A8", 0.4f, 0.3f); pMesh = Km("横百叶", 10, "5C5F64", 0.4f, 0.3f); pDeck = Km("木板", 7, "84705A", 0.15f); pBlue = Km("蓝板", 8, "2F62A4", 0.5f, 0.1f); pGold = Km("土黄板", 8, "AD976A", 0.4f, 0.1f); pSlate = Km("深灰板", 8, "565B62", 0.45f, 0.2f); pLight = Km("浅灰板", 8, "BDBFBD", 0.35f, 0.1f); pGrey = Km("灰", 9, "8E9092", 0.2f); pRoof = Km("屋面", 9, "85847F", 0.1f); pSoffit = Km("天花", 9, "C4C3BF", 0.15f, 0, "concrete_wall_008", 0.4f, 0.238f, 0.15f, 0.1f); pTar = Km("柏油", 2, "6A6B6E", 0.14f, 0, "asphalt_02", 0.35f, 0.11f, 0.8f, 0.9f); pCurb = Km("路缘石", 9, "A5A39C", 0.15f, 0, "concrete_wall_008", 0.8f);
        var hedge = pLeaf; var s = new Shape(); foreach (var y in Port.Yards) PlotA(s, y.x, y.z, Port.Maps[y.v], y.no); PlotC(s, 17, -192, 73, -125, "17"); Pinwheel(s); PlotC(s, 93, -119.5f, 149, -52.5f, null); Block23(s); Finish(s, "Campus1");
        var q = new Shape(); Hush(91.5f, 7, 172, 1.6f); Hush(152.5f, 7, 173, 1.6f); Hush(17, 11.6f, 157, 1.8f); Hush(106.6f, 7.2f, 175, 1.9f); PlotD(q, 121.7f, 57, 1, 74, 61, false, false); PlotD(q, 122, 139, 0, 61, 72, true, false); PlotD(q, 44.5f, 124, 1, 66, 62, false, true);  PText("16", 17, 11.6f, 157, 0, 2.6f, ink); PText("20", 91.5f, 7, 172, 3, 1.9f, ink); PText("20", 152.5f, 7, 173, 2, 1.9f, ink);
        // 20 号楼门厅：凹进去的整面玻璃，前面落客车道
        { Pad(q, pStone, 101.4f, 160.6f, 111.8f, 182.3f, 0.09f); Cube(q, pDeck, 101.4f, 0.09f, 160.7f, 111.8f, 4.3f, 161); for (float x = 101.4f; x < 111.8f; x += 0.4f) Cube(q, pBark, x, 0.1f, 161, x + 0.12f, 4.3f, 161.1f); Cube(q, pPaint, 104.6f, 0.09f, 162, 108.6f, 1.12f, 162.7f); Cube(q, pDeck, 104.5f, 1.12f, 161.95f, 108.7f, 1.18f, 162.8f); { var w = Wing(101.4f, 160, 111.8f, 169.5f, 0); Screen4(q, 101.6f, 165, 103.4f, 165, 0.09f); } foreach (float x in new[] { 101.5f, 104.2f, 105.45f, 107.75f, 109, 111.7f }) Cube(q, pDark, x - 0.035f, 0.15f, 169.53f, x + 0.035f, 4.4f, 169.67f); Cube(q, pDark, 101.4f, 2.62f, 169.5f, 111.8f, 2.78f, 169.7f); for (int i = 0; i < 5; i++) Cube(q, pLamp, 102.3f + i * 2, 4.28f, 162, 102.45f + i * 2, 4.32f, 169, true); foreach (var (x, z) in new[] { (103f, 173.6f), (104.7f, 172.2f), (106, 174.3f), (107.6f, 172.6f), (109.2f, 174.2f) }) Cube(q, pLamp, x - 0.9f, 4.3f, z, x + 0.9f, 4.34f, z + 0.08f, true); foreach (float x in new[] { 101.2f, 111.6f }) Cube(q, pDark, x - 0.25f, 0.1f, 175, x + 0.25f, 1, 175.4f); Cube(q, pBlue, 112.6f, 0.05f, 176.6f, 113.7f, 1.9f, 176.75f); PText("20号楼", 113.15f, 1.5f, 176.75f, 0, 0.2f, Color.white); for (float x = 101.8f; x < 111.6f; x += 0.8f) Stake(x, 161.6f, 0.4f); var o = PL(106.6f, 0, 172); Glow(new Vector2(o.x, o.z), new Color(1, 0.92f, 0.8f), 1.1f, 13); }
        Mark(q, 16.4f, 17.6f, 157, 1.35f); Mark(q, 106.6f, 7.2f, 175.08f, 0.9f); Finish(q, "Campus2");
        var t = new Shape(); Center2(t); foreach (var (x0, x1, n, bg, col) in new[] { (48f, 67f, "7-Eleven", pWhite, new Color(0.05f, 0.42f, 0.22f)), (17.5f, 34f, "星巴克咖啡", M("1E3932", 0.3f), Color.white) }) { Cube(t, bg == pWhite ? pPaint : bg, x0, 3.2f, -36.7f, x1, 4.8f, -36.3f, true); PText(n, (x0 + x1) / 2, 4, -36.7f, 1, 1.05f, col, 1.3f); var o = PL((x0 + x1) / 2, 0, -38); Glow(new Vector2(o.x, o.z), new Color(1, 0.95f, 0.85f), 1, 12); }
        // 东门（安虹路）
        Hut(t, -11.6f, 197.6f, false); foreach (float x in new[] { -8.6f, -4.4f, 0.6f }) Gate(t, x, 195.6f, true); Parasol(t, 6.6f, 198.6f); Parasol(t, 9.8f, 198.2f); Totem(t, 3.6f, 191.6f, 0); foreach (float x in new[] { 82.8f, 90.6f }) Gate(t, x, 195.6f, true); Hut(t, 93.4f, 197.4f, false); Cube(t, pBlue, -14.9f, 0.1f, 176.2f, -13.2f, 2.45f, 176.35f); PText("园区导览图", -14.05f, 2.1f, 176.35f, 0, 0.24f, Color.white);
        // 地库入口的玻璃雨棚
        { const float x0 = 9, x1 = 34, z0 = 164.2f, z1 = 173.8f, H = 4.3f; for (int i = 0; i <= 8; i++) { float x = Mathf.Lerp(x0, x1, i / 8f), y = H - i * 0.1f; foreach (var (z, k) in new[] { (z0 + 0.9f, -1), (z1 - 0.9f, 1) }) { t.Rod(pRail, PL(x, 0, z - k * 0.3f), PL(x, y, z + k * 0.5f), 0.08f, -1, 6); Stake(x, z, 0.3f); } t.Rod(pRail, PL(x, y + 0.14f, z0 - 0.3f), PL(x, y + 0.14f, z1 + 0.3f), 0.1f, -1, 4); } for (int k = 0; k <= 5; k++) { float z = Mathf.Lerp(z0, z1, k / 5f); t.Rod(pRail, PL(x0 - 0.6f, H + 0.32f, z), PL(x1 + 0.3f, H - 0.5f, z), 0.05f, -1, 4); } Cube(t, pGrey, x0 + 1.5f, 0, z0 + 0.8f, x1, 0.9f, z0 + 1); Cube(t, pGrey, x0 + 1.5f, 0, z1 - 1, x1, 0.9f, z1 - 0.8f); Cube(t, pDark, x0 + 5, 0, z0 + 1, x1, 0.03f, z1 - 1); Cube(t, pDark, x1 - 0.3f, 0, z0 + 1, x1, 3.3f, z1 - 1); t.Rod(pRail, PL(x0 - 0.3f, 0, z1 + 0.2f), PL(x0 - 0.3f, 3.4f, z1 + 0.2f), 0.04f); Cube(t, pBlue, x0 - 0.38f, 2, z1 - 0.3f, x0 - 0.34f, 3.4f, z1 + 0.7f); PText("车库\n出入口\n限高2.2m", x0 - 0.38f, 2.7f, z1 + 0.2f, 3, 0.24f, Color.white); }
        // 南门（安拓路 56 弄）：两座圆檐岗亭；塔楼南侧还有个次口
        Hut(t, -167.5f, -49.2f, true); Hut(t, -167.5f, -37.4f, true); foreach (float z in new[] { -46.6f, -42.5f, -38.6f }) Gate(t, -168.5f, z, false); Hut(t, -168.5f, 26.4f, true); Parasol(t, -172, 27.6f); foreach (float z in new[] { 23.7f, 16.3f }) Gate(t, -169, z, false); Totem(t, -171.8f, 13.2f, 3);
        // 门前草坡：绿植修成的大字、红黄花带、旗杆
        { const float x0 = -174, x1 = -168.6f, x2 = -164, top = 0.95f; float Ramp(float x) => 0.05f + Mathf.Clamp01((x - x0) / (x1 - x0)) * top; float za = -37, zb = 11; var up = Vector3.up; Vector3 A = PL(x0, 0.05f, za), B = PL(x0, 0.05f, zb), C2 = PL(x1, top + 0.05f, za + 2), D = PL(x1, top + 0.05f, zb - 2), E = PL(x2, top + 0.05f, za + 2), F = PL(x2, top + 0.05f, zb - 2), E0 = PL(x2 + 2.8f, 0.05f, za), F0 = PL(x2 + 2.8f, 0.05f, zb); Plate4(t, pGrass, A, B, D, C2, up); Plate4(t, pGrass, C2, D, F, E, up); Plate4(t, pGrass, A, C2, E, E0, up); Plate4(t, pGrass, B, D, F, F0, up); Plate4(t, pGrass, E, F, F0, E0, up);
            var bloom = new[] { M("B3282A", 0.2f), M("D4556A", 0.2f), M("E8C860", 0.2f) };
            // 五个大字：一行一行的绿篱拼出来，表面再插叶子
            for (int k = 0; k < 5; k++) { var rows = Topiary[k].Split(' '); const float px = 0.112f; for (int j = 0; j < rows.Length; j++) { int bits = Convert.ToInt32(rows[j], 16); bits |= (bits << 1) & 0x3ffffff; float y = 0.75f + (rows.Length - 1 - j) * px, z = -23.5f + k * 5; for (int a = 0; a < 26;) { if ((bits >> (25 - a) & 1) == 0) { a++; continue; } int b = a; while (b < 26 && (bits >> (25 - b) & 1) == 1) b++; Cube(t, pTopi, -168.9f, y, z + a * px, -168.45f, y + px, z + b * px, true); for (int c2 = 0; c2 < (b - a + 1) / 2; c2++) Card(PL(-168.93f, y + Pr(0.2f, 0.8f) * px, z + Pr(a + 0.3f, b - 0.3f) * px), (PL(-1, Pr(-0.2f, 0.4f), Pr(-0.3f, 0.3f)) - PL(0, 0, 0)).normalized, 0.05f); a = b; } } }
            for (int i = 0; i < 4200; i++) { float z = Pr(-36, 10), w = Mathf.Sin(z * 0.23f) * 0.9f, x = -171 + w + Pr(-1, 1); bool y = z < -24 || z > 3; float r = Pr(0.05f, 0.11f), g0 = Ramp(x); t.Prism(y ? (i % 4 == 0 ? bloom[2] : pSun) : bloom[i % 3 == 0 ? 1 : 0], PL(x, g0 + Pr(0.2f, 0.34f), z), V(r * 2, r * 1.2f, r * 2), 0.5f, 0.5f); if (i % 2 == 0) Card(PL(x, g0 + Pr(0.08f, 0.24f), z), V(Pr(-1, 1), 1, Pr(-1, 1)).normalized, 0.13f); } for (float z = -34; z < 9; z += 4.7f) { t.Rod(pRail, PL(-164.6f, 0.9f, z), PL(-164.6f, 11.8f, z), 0.085f, 0.04f, 8); Stake(-164.6f, z, 0.3f); } for (float z = -35.5f; z < 10; z += 1.2f) for (float x = -172; x < -162; x += 1.2f) Stake(x, z, 0.6f); }
        Hedge(t, hedge, -172.5f, -202, -172.5f, -54.5f, 1.05f); Hedge(t, hedge, -172.5f, 29, -172.5f, 199, 1.05f); Hedge(t, hedge, -170, 200, -14, 200, 1.05f); Hedge(t, hedge, 7, 200, 81.5f, 200, 1.05f); Hedge(t, hedge, 95.5f, 200, 175, 200, 1.05f); Hedge(t, hedge, -171, -202.6f, -5, -202.6f, 1.05f); Hedge(t, hedge, 6, -202.6f, 175, -202.6f, 1.05f); Hedge(t, hedge, 175.6f, 199, 175.6f, -202, 1.05f); Finish(t, "Campus3");
        { var l = new Shape(); Streets(l); Grounds(l); Axis(l); Finish(l, "CampusRoads"); }
        { var l = new Shape(); Around(l, (x, z, big) => Plant(x, z, big)); Finish(l, "CampusAround"); }
        // 行道树：园区四周和楼间
        void Plant(float x, float z, bool big = false) { var o = PL(x, 0, z); var p = new Vector2(o.x, o.z); int k = City.Index(p); if (k < 0 || c.cell[k] != 2 || c.Wall(p, 4) < 2.2f || x < -164 && x > -178 && z > -39 && z < 13 || Lanes.Any(w => Off(w, x, z) < w.wide / 2 + 1.2f) || paths.Any(q => (q - o).sqrMagnitude < 4) || Port.Bays.Any(b => Mathf.Abs(b.x - x) < 3 && Mathf.Abs(b.z - z) < 3) || solids.Any(v => (new Vector2(v.x, v.y) - p).sqrMagnitude < 20)) return; for (int i = 0; i < 6; i++) { int j = City.Index(p + new Vector2(Mathf.Cos(i * 1.047f), Mathf.Sin(i * 1.047f)) * 1.8f); if (j < 0 || c.cell[j] == 3) return; } if (big) { Tree(p, trunk, leaves); solids.Add(new Vector3(p.x, p.y, 0.4f)); } else { Sapling(p, leaves); Stakes(o); } }
        for (float x = -168; x < 172; x += 8.5f) { Plant(x, 203, true); Plant(x, -199.5f); Plant(x, 191.5f); Plant(x, 91.8f); } for (float z = -196; z < 196; z += 8.5f) { Plant(-175, z, true); Plant(-162, z); Plant(171, z, true); Plant(156.5f, z); }
        // 中轴：两边各一排，中间三五成群；宴会广场上的树种在树池里
        for (float z = -186; z < -48; z += 7) { Plant(-23.4f, z); Plant(1.4f, z); } for (float z = 36; z < 160; z += 7) { Plant(-12.2f, z); Plant(5.4f, z); } foreach (var (x, z) in new[] { (-14f, -172f), (-10.5f, -167f), (-7, -138), (-12, -133), (-16, -98), (-11.5f, -93), (-15, -64), (-5, 58), (-1, 63), (-6, 118), (-1.5f, 122.5f), (-4, 146) }) Plant(x, z);
        foreach (var o in pits) { var p = new Vector2(o.x, o.z); if (c.Wall(p, 4) > 1.5f) { Sapling(p, leaves); Stakes(o); } }
        // 仓库楼东边的草院
        for (float z = 40; z < 82; z += 8) { Plant(62, z); Plant(72, z + 4); }
        // 楼脚下的小树，每栋楼隔几米一棵
        foreach (var b in Port.Solid) { if (b[2] - b[0] < 12 && b[3] - b[1] < 12 && b[0] < -20) { if (b[0] < -140) Plant(b[0] - 3, (b[1] + b[3]) / 2); continue; } for (float x = b[0] + 3; x < b[2]; x += 8) { Plant(x, b[1] - 3.2f); Plant(x, b[3] + 3.2f); } for (float z = b[1] + 4; z < b[3]; z += 8) { Plant(b[0] - 3.2f, z); Plant(b[2] + 3.2f, z); } }
        foreach (var p in sprouts) if (c.Wall(p, 4) > 1.5f) Sapling(p, leaves); var stakes = wood; Yard.Do(() => Own(stakes.Make("CampusStakes", root)));
    }
    readonly List<Vector3> pits = new List<Vector3>();
    /// 园区里新栽的小树：四五米高，枝条细，叶子稀，透得过后面的楼
    void Sapling(Vector2 o, Walls leaves)
    {
        solids.Add(new Vector3(o.x, o.y, 0.14f)); float h = Pr(1.9f, 2.5f), H = h + Pr(1.7f, 2.6f); Vector3 b = U(o), top = U(o, H) + V(Pr(-0.25f, 0.25f), 0, Pr(-0.25f, 0.25f)); Bark(b, U(o, h), 0.075f, 0.055f); Bark(U(o, h), top, 0.055f, 0.015f); int n = 7; float a0 = Pr(0, 6.28f);
        for (int k = 0; k < n; k++) { float a = a0 + k * 2.4f, f = k / (float)(n - 1), len = Mathf.Lerp(1.35f, 0.55f, f) * Pr(0.8f, 1.2f); var from = Vector3.Lerp(U(o, h - 0.1f), top, f * 0.85f); var to = from + V(Mathf.Cos(a), Pr(0.55f, 0.95f), Mathf.Sin(a)) * len; Bark(from, to, 0.03f, 0.009f); for (int j = 0; j < 5; j++) { var q = Vector3.Lerp(from, to, Pr(0.4f, 1.15f)) + V(Pr(-0.35f, 0.35f), Pr(-0.2f, 0.35f), Pr(-0.35f, 0.35f)); Card(q, ((q - U(o, h + 0.8f)).normalized + V(Pr(-0.4f, 0.4f), Pr(0, 0.6f), Pr(-0.4f, 0.4f))).normalized, Pr(0.24f, 0.4f)); } }
    }
    /// 中轴绿地：总平面上从安研路一直通到安虹路，两边窄步道，中段是铺石广场
    void Axis(Shape s)
    {
        void Strip(Material m, Vector2 a, Vector2 b, float w, float y, bool keep = true) { Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * w / 2; Vector2 p = a + n, q = b + n, u = b - n, v = a - n; Plate4(s, m, PL(p.x, y, p.y), PL(q.x, y, q.y), PL(u.x, y, u.y), PL(v.x, y, v.y), Vector3.up); if (keep) for (float t = 0; t <= (b - a).magnitude; t += 1.5f) { var g = a + d * t; paths.Add(PL(g.x, 0, g.y)); } }
        void Kerb(float x, float z0, float z1) { Cube(s, pCurb, x - 0.06f, 0, z0, x + 0.06f, 0.09f, z1); }
        void Bench(float x, float z) { Cube(s, pDeck, x - 0.24f, 0.38f, z - 0.95f, x + 0.24f, 0.45f, z + 0.95f, true); foreach (float k in new[] { -0.7f, 0.7f }) Cube(s, pCurb, x - 0.2f, 0, z + k - 0.12f, x + 0.2f, 0.38f, z + k + 0.12f); Stake(x, z - 0.5f, 0.35f); Stake(x, z + 0.5f, 0.35f); }
        void Post(float x, float z) { Cube(s, pCap, x - 0.06f, 0, z - 0.06f, x + 0.06f, 0.75f, z + 0.06f); Cube(s, pLamp, x - 0.065f, 0.62f, z - 0.065f, x + 0.065f, 0.7f, z + 0.065f); var o = PL(x, 0, z); Glow(new Vector2(o.x, o.z), new Color(1, 0.88f, 0.68f), 0.35f, 4.5f); }
        void Bed(float x, float z, float rx, float rz, bool flower) { int n = Mathf.RoundToInt(rx * rz * 1.5f); for (int i = 0; i < n; i++) { float a = Pr(0, 6.28f), q = Mathf.Sqrt(Pr(0, 1)); float bx = x + Mathf.Cos(a) * q * rx, bz = z + Mathf.Sin(a) * q * rz; if (OnLane(bx, bz, 0.6f)) continue; Bush(s, bx, 0.03f, bz, Mathf.Lerp(0.5f, 0.26f, q)); } if (flower) for (int i = 0; i < n * 40; i++) { float a = Pr(0, 6.28f), q = Pr(0.98f, 1.3f), w = Pr(0.028f, 0.05f); s.Prism(i % 3 == 0 ? pRed : pSun, PL(x + Mathf.Cos(a) * q * rx, Pr(0.04f, 0.10f), z + Mathf.Sin(a) * q * rz), V(w * 2, w * 1.4f, w * 2), 0.5f, 0.5f); } }
        void Lawn(float x0, float x1, float z0, float z1, float left, float right, float wide, (float, float, float, float, bool)[] beds, Func<float, float> wind)
        {
            foreach (float x in new[] { left, right }) { for (float z = z0; z < z1; z += 12) Strip(pStone, new Vector2(x, z), new Vector2(x, Mathf.Min(z + 12, z1)), wide, 0.045f); Kerb(x - wide / 2, z0, z1); Kerb(x + wide / 2, z0, z1); } foreach (float x in new[] { left + wide / 2 + 0.36f, right - wide / 2 - 0.36f }) Pad(s, pGravel, x - 0.3f, z0, x + 0.3f, z1, 0.05f);
            Vector2 last = new Vector2(wind(z0), z0); for (float z = z0 + 2; z <= z1; z += 2) { var g = new Vector2(wind(z), z); Strip(pCobble, last, g + (g - last).normalized * 0.12f, 1.7f, 0.04f); last = g; } foreach (var (x, z, a, b, f) in beds) Bed(x, z, a, b, f);
            int k = 0; for (float z = z0 + 9; z < z1 - 6; z += 13, k++) { Post(wind(z) + 1.2f, z); if (k % 2 == 0) Bench(k % 4 == 0 ? left + wide / 2 + 1.2f : right - wide / 2 - 1.2f, z + 4); } foreach (float z in new[] { z0, z1 }) Strip(pStone, new Vector2(left, z), new Vector2(right, z), 2.2f, 0.047f);
        }
        Lawn(-25.7f, 3.8f, -190, -49, -27.5f, 5.5f, 3.5f, new[] { (-17f, -181f, 3.2f, 1.8f, true), (-3f, -158f, 1.8f, 3.4f, false), (-18f, -146f, 1.7f, 3.6f, true), (-3.5f, -118f, 1.8f, 3.2f, true), (-18.5f, -108f, 1.6f, 3.2f, false), (-3.5f, -82f, 1.8f, 3.4f, true), (-19f, -76f, 1.6f, 3f, false), (-9f, -54f, 3.6f, 1.5f, true) }, z => -11 + 5.5f * Mathf.Sin((z + 190) * 0.062f));
        Lawn(-14, 7.5f, 34, 161, -15.8f, 9.4f, 3.4f, new[] { (-3.5f, 40f, 3.6f, 1.6f, true), (-9f, 72f, 1.4f, 3.2f, false), (3f, 84f, 1.3f, 3f, true), (-9f, 104f, 1.4f, 3f, true), (3f, 130f, 1.4f, 3.2f, false), (-9f, 140f, 1.3f, 3f, true), (-3.5f, 157f, 3.4f, 1.4f, true) }, z => -3.2f + 3.2f * Mathf.Sin((z - 34) * 0.074f));
        // 进门的铺地，绿岛分开两边
        Pad(s, pStone, -14, 162, 3, 182.6f, 0.05f); Bed(-4, 171, 3.4f, 2.2f, true); for (float z = 163; z < 182; z += 2) for (float x = -13; x < 3; x += 2) paths.Add(PL(x, 0, z));
        // 中段广场：浅色大石板，一条条深色分缝，树池，长凳
        Pad(s, pStone, -17.4f, -36.6f, 15.4f, 17, 0.045f); for (float z = -36; z < 17; z += 6) Pad(s, pCap, -17.4f, z, 15.4f, z + 0.1f, 0.052f); for (float x = -16; x < 15; x += 6) Pad(s, pCap, x, -36.6f, x + 0.1f, 17, 0.052f);
        for (float z = -31; z < 15; z += 9) foreach (float x in new[] { -5.5f, 1.5f, 8.5f }) { Pad(s, pGrass, x - 0.85f, z - 0.85f, x + 0.85f, z + 0.85f, 0.06f); foreach (float k in new[] { -0.9f, 0.9f }) { Cube(s, pCurb, x + k - 0.06f, 0, z - 0.96f, x + k + 0.06f, 0.14f, z + 0.96f); Cube(s, pCurb, x - 0.96f, 0, z + k - 0.06f, x + 0.96f, 0.14f, z + k + 0.06f); } pits.Add(PL(x, 0, z)); } foreach (float z in new[] { -26.5f, -8.5f, 5 }) { Bench(5, z); Bench(-2, z); } for (float z = -34; z < 15; z += 12) Post(12.4f, z);
        // 横河港边的木栈道
        for (float z = -190; z < 188; z += 6) { var o = PL(161, 0, z + 3); int k = City.Index(new Vector2(o.x, o.z)); if (k < 0 || c.cell[k] != 2 || c.Wall(new Vector2(o.x, o.z), 3) < 2) continue; Strip(pDeck, new Vector2(161, z), new Vector2(161, z + 6), 2.4f, 0.06f); if (Mathf.RoundToInt((z + 190) / 6) % 4 == 1) { Bench(159, z + 3); Post(162.6f, z + 3); } }
    }
    Shape wood = new Shape();
    /// 新种的树都有三根木撑
    void Stakes(Vector3 o) { for (int k = 0; k < 3; k++) { float a = k * 2.094f + o.x; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); wood.Rod(pBark, o + d * 0.95f, o + d * 0.12f + Vector3.up * 1.7f, 0.035f, -1, 5); } }

    class Seg { public Lane lane; public Vector2 a, d; public float L, h, y; public List<(int side, float t0, float t1)> gap = new List<(int, float, float)>(); }
    /// 园区内部道路：走向来自地图。路口倒圆角、路缘石连着转弯、黄色中线、大路口画网格线
    void Streets(Shape s)
    {
        var segs = new List<Seg>(); float lift = 0.035f; foreach (var w in Lanes) { lift += 0.003f; for (int i = 0; i + 1 < w.p.Length; i++) { var d = w.p[i + 1] - w.p[i]; segs.Add(new Seg { lane = w, a = w.p[i], d = d.normalized, L = d.magnitude, h = w.wide / 2, y = lift }); } }
        void Flat(Material m, Vector2 a, Vector2 b, Vector2 c2, Vector2 d, float y) => Plate4(s, m, PL(a.x, y, a.y), PL(b.x, y, b.y), PL(c2.x, y, c2.y), PL(d.x, y, d.y), Vector3.up);
        void Curb(Vector2 a, Vector2 b, Vector2 o) { Vector2 t = o * 0.14f; Vector3 up = Vector3.up * 0.13f, p = PL(a.x, 0, a.y), q = PL(b.x, 0, b.y), p1 = PL(a.x + t.x, 0, a.y + t.y), q1 = PL(b.x + t.x, 0, b.y + t.y), n = p1 - p; Plate4(s, pCurb, p, q, q + up, p + up, -n); Plate4(s, pCurb, p + up, q + up, q1 + up, p1 + up, Vector3.up); Plate4(s, pCurb, p1, q1, q1 + up, p1 + up, n); }
        const float R = 4.2f; for (int i = 0; i < segs.Count; i++) for (int j = i + 1; j < segs.Count; j++)
        {
            Seg A = segs[i], B = segs[j]; float sin = A.d.x * B.d.y - A.d.y * B.d.x; if (Mathf.Abs(sin) < 0.5f) continue; var o = B.a - A.a; float ta = (o.x * B.d.y - o.y * B.d.x) / sin, tb = (o.x * A.d.y - o.y * A.d.x) / sin; if (ta < -A.h - 4 || ta > A.L + A.h + 4 || tb < -B.h - 4 || tb > B.L + B.h + 4) continue; var X = A.a + A.d * ta; bool Arm(Seg q, float t, int k) => k > 0 ? q.L - t > 9 : t > 9; int arms = 0; float inv = 1 / Mathf.Abs(sin);
            foreach (int ka in new[] { -1, 1 }) foreach (int kb in new[] { -1, 1 })
            {
                bool ea = Arm(A, ta, ka), eb = Arm(B, tb, kb); if (!ea && !eb) { if (A.lane == B.lane && Arm(A, ta, -ka) && Arm(B, tb, -kb)) { var q = X + A.d * ka * B.h * inv + B.d * kb * A.h * inv; Curb(q, q - A.d * ka * A.h * 2, B.d * kb); Curb(q, q - B.d * kb * B.h * 2, A.d * ka); } continue; } if (!ea || !eb) continue; arms++;
                Vector2 u = A.d * ka, v = B.d * kb, C2 = X + u * B.h * inv + v * A.h * inv, P = C2 + u * R, Q = C2 + v * R, last = P; for (int k = 1; k <= 7; k++) { float f = k / 7f; var e = P * (1 - f) * (1 - f) + C2 * 2 * f * (1 - f) + Q * f * f; var c3 = (last + e) / 2; Plate4(s, pTar, PL(C2.x, A.y, C2.y), PL(last.x, A.y, last.y), PL(e.x, A.y, e.y), PL(C2.x, A.y, C2.y), Vector3.up); Curb(last, e, ((P + Q) / 2 - C2).normalized); last = e; }
                var na = new Vector2(-A.d.y, A.d.x); var nb = new Vector2(-B.d.y, B.d.x); float ga = B.h * inv + R, gb = A.h * inv + R; A.gap.Add((Vector2.Dot(na, v) > 0 ? 1 : -1, Mathf.Min(ta, ta + ka * ga), Mathf.Max(ta, ta + ka * ga))); B.gap.Add((Vector2.Dot(nb, u) > 0 ? 1 : -1, Mathf.Min(tb, tb + kb * gb), Mathf.Max(tb, tb + kb * gb)));
            }
            if (arms > 2 && A.h + B.h > 6.4f) { Vector2 u = A.d * (B.h * inv - 0.2f), v = B.d * (A.h * inv - 0.2f); var q = new[] { X - u - v, X + u - v, X + u + v, X - u + v }; void Line(Vector2 a, Vector2 b) { var n = new Vector2(-(b - a).y, (b - a).x).normalized * 0.09f; Flat(pSun, a + n, b + n, b - n, a - n, 0.105f); } for (int k = 0; k < 4; k++) Line(q[k], q[(k + 1) % 4]); Line(q[0], q[2]); Line(q[1], q[3]); }
        }
        foreach (var g in segs)
        {
            var n = new Vector2(-g.d.y, g.d.x); bool first = g.lane.p[0] == g.a, end = (g.lane.p[g.lane.p.Length - 1] - g.a - g.d * g.L).sqrMagnitude < 0.01f; Vector2 a = g.a - g.d * (first ? 0 : g.h), b = g.a + g.d * (g.L + (end ? 0 : g.h)); Flat(pTar, a + n * g.h, b + n * g.h, b - n * g.h, a - n * g.h, g.y);
            foreach (int k in new[] { -1, 1 }) for (float t = 0; t < g.L; t += 1) { float m = t + 0.5f; if (g.gap.Any(q => q.side == k && m > q.t0 && m < q.t1)) continue; var p = g.a + g.d * m + n * k * (g.h + 0.05f); if (segs.Any(o => o != g && Inside(o, p))) continue; Curb(g.a + g.d * t + n * k * g.h, g.a + g.d * Mathf.Min(t + 1, g.L) + n * k * g.h, n * k); }
            if (g.lane.wide > 5.5f) for (float u = 7; u < g.L - 9; u += 7) { Vector2 p = g.a + g.d * u, q = p + g.d * 2.6f, t = n * 0.065f; if (segs.Any(o => o.lane != g.lane && (Inside(o, p, 2) || Inside(o, q, 2)))) continue; Flat(pSun, p + t, q + t, q - t, p - t, g.y + 0.03f); }
            // 方柱路灯：顶上斜切，里面一条亮的
            for (float u = 12; u < g.L - 6; u += 25) { var m = g.a + g.d * u + n * (g.h + 0.8f); if (OnLane(m.x, m.y, 0.3f)) continue; var o = PL(m.x, 0, m.y); if (c.Wall(new Vector2(o.x, o.z), 3) < 0.8f) continue; var f = -n; Cube(s, pCap, m.x - 0.11f, 0, m.y - 0.11f, m.x + 0.11f, 4.3f, m.y + 0.11f); Vector3 h = PL(m.x + f.x, 0, m.y + f.y) - o, top = o + Vector3.up * 4.3f; s.Rod(pCap, top - Vector3.up * 0.08f, top + h * 1.1f + Vector3.up * 0.18f, 0.12f, 0.09f, 4).Rod(pLamp, top + h * 0.45f - Vector3.up * 0.06f, top + h * 1.05f + Vector3.up * 0.03f, 0.05f, -1, 4); Stake(m.x, m.y, 0.25f); var gl = o + h * 1.6f; Glow(new Vector2(gl.x, gl.z), new Color(1, 0.88f, 0.68f), 0.9f, 12); }
        }
    }
    static bool Inside(Seg g, Vector2 p, float more = -0.02f) { var q = p - g.a; float t = Vector2.Dot(q, g.d), o = Mathf.Abs(q.x * -g.d.y + q.y * g.d.x); return t > -more && t < g.L + more && o < g.h + more; }
    /// 草地打底、停车位、楼脚的灌木、井盖和垃圾桶
    void Grounds(Shape s)
    {
        for (int i = 0; i < 15; i++) for (int j = 0; j < 16; j++) Pad(s, pGrass, -172.2f + i * 22.14f, -202 + j * 25.1f, -150.06f + i * 22.14f, -176.9f + j * 25.1f, 0.02f);
        // E 地块和 B 地块楼脚的石板
        foreach (var (a, b, c2, d) in new[] { (-153.9f, -38.5f, -98.5f, 15f), (87f, -38f, 149.5f, 17f), (-145f, 25f, -86.5f, 88f), (-71f, 32f, -24f, 88f), (-76f, 103f, -22f, 163f), (-146f, 103f, -86.5f, 171f), (20.5f, 32.5f, 54.5f, 84.5f) }) Pad(s, pStone, a, b, c2, d, 0.05f);
        foreach (var q in Port.Bays) { float w = q.ax ? 2.6f : 1.15f, d = q.ax ? 1.3f : 3; Pad(s, pLawnPave, q.x - w, q.z - d, q.x + w, q.z + d, 0.065f); if (q.ax) { Pad(s, pPaint, q.x - w, q.z - d - 0.05f, q.x + w, q.z - d + 0.05f, 0.08f); if (q.x > 80 && Mathf.RoundToInt((q.z + 183) / 2.5f) % 2 == 0) { float e = q.x + 3; Cube(s, pPaint, e - 0.14f, 0, q.z + 1.2f, e + 0.14f, 1.5f, q.z + 1.45f); Cube(s, pBlue, e - 0.15f, 0.95f, q.z + 1.19f, e + 0.15f, 1.35f, q.z + 1.46f); Stake(e, q.z + 1.3f, 0.3f); } } else { Pad(s, pPaint, q.x - w, q.z - d - 0.05f, q.x + w, q.z - d + 0.05f, 0.08f); Pad(s, pPaint, q.x + w - 0.05f, q.z - d, q.x + w + 0.05f, q.z + d, 0.08f); } }
        foreach (var b in Port.Solid) if (b[2] - b[0] > 12 || b[3] - b[1] > 12 || b[0] > -20) Shrubs(s, b[0], b[1], b[2], b[3]); foreach (var y in Port.Yards) Shrubs(s, y.x - 23.5f, y.z - 28.2f, y.x + 23.5f, y.z + 28.2f);
        foreach (var w in Lanes) for (int i = 0; i + 1 < w.p.Length; i++) { Vector2 d = w.p[i + 1] - w.p[i]; float L = d.magnitude; d /= L; for (float u = 9; u < L - 4; u += 31) { var m = w.p[i] + d * u + new Vector2(-d.y, d.x) * w.wide * 0.22f; var o = PL(m.x, 0.08f, m.y); s.Rod(pCap, o, o + Vector3.up * 0.012f, 0.35f, -1, 14); } }
    }
    /// 草坡上五个字的点阵：汽、车、创、新、港
    static readonly string[] Topiary = { "0000000 0006000 0207000 0706000 078fffc 01cfffc 009c000 0018000 003bff0 0c33ff0 0f10000 0700000 003ffc0 003ffc0 00001c0 03001c0 03801c0 03001c0 03000c0 07000c8 06000cc 0e000ee 0e0007c 0c0003c 0000008 0000000", "0000000 0006000 0007000 000e000 000c000 0fffffc 0fffffc 0038000 0070000 0063800 00e1800 01c1800 03ffff0 03ffff0 0001800 0001800 0001800 0001800 0fffffc 0fffffc 0001800 0001800 0001800 0003800 0003800 0000000", "0000000 002001c 003801c 007001c 007c01c 00fe19c 01c799c 038399c 070199c 0e0019c 0fff19c 01ff19c 018219c 018619c 018619c 018619c 019e19c 019c19c 018019c 018181c 018381c 01ff83c 00ff07c 0000078 0000070 0000000", "0000000 0060000 0070018 00707fc 07ff7fc 07ff600 030e600 018c600 0198600 0fff600 0fff7fe 00607fe 0060630 0060630 0fff630 0fff630 00e0630 01ec630 036ee30 0366e30 0666c30 0e61c30 0c61830 0063830 0000070 0000000", "0000000 00031c0 0603180 0703180 03bfff8 013fff8 0003180 0003180 0803180 1e7fffc 0f7fffc 03071c0 000e0c0 001c060 003fffc 037ffdc 034c0cc 070c0c0 060ffc0 060ffc0 0e0c010 0e0c038 0c0fff8 0407ff0 0000000 0000000" };
    static List<Vector2[]> mark; static bool markRead; static readonly Color ink = new Color(0.02f, 0.10f, 0.32f);
    /// 楼顶标志：轮廓只存在本机，没有就不画
    void Mark(Shape s, float x, float y, float z, float size)
    {
        if (!markRead) { var a = Yard.Get(() => Resources.Load<TextAsset>("Car/real_mark")?.text); if (a != null) { mark = new List<Vector2[]>(); foreach (var ring in a.Split(new[] { "]]" }, StringSplitOptions.None)) { var v = System.Text.RegularExpressions.Regex.Matches(ring, @"-?\d+(\.\d+)?(e-?\d+)?").Cast<System.Text.RegularExpressions.Match>().Select(m => float.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); if (v.Length < 6) continue; mark.Add(Enumerable.Range(0, v.Length / 2).Select(i => new Vector2(v[2 * i], v[2 * i + 1])).ToArray()); } } markRead = true; }
        if (mark == null) return; const int N = 64; float lo = mark.Min(r => r.Min(p => p.y)), hi = mark.Max(r => r.Max(p => p.y)), le = mark.Min(r => r.Min(p => p.x)), ri = mark.Max(r => r.Max(p => p.x)); float f = size * 2 / (hi - lo), cx = (le + ri) / 2, cy = (lo + hi) / 2;
        // 横着一条条扫，凹的形状也不用三角化
        for (int j = 0; j < N; j++) { float v0 = Mathf.Lerp(lo, hi, j / (float)N), v1 = Mathf.Lerp(lo, hi, (j + 1f) / N), v = (v0 + v1) / 2; var hit = new List<float>(); foreach (var r in mark) for (int i = 0; i < r.Length; i++) { Vector2 a = r[i], b = r[(i + 1) % r.Length]; if (a.y > v != b.y > v) hit.Add(a.x + (b.x - a.x) * (v - a.y) / (b.y - a.y)); } hit.Sort(); for (int i = 0; i + 1 < hit.Count; i += 2) Cube(s, pRail, x + (hit[i] - cx) * f, y + (v0 - cy) * f, z + 0.03f, x + (hit[i + 1] - cx) * f, y + (v1 - cy) * f, z + 0.2f, true); }
    }
}
