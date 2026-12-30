using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 衡复一带（武康路、安福路、湖南路）：花园洋房、沿街围墙、院子和梧桐拱顶
public partial class City
{
    /// 大致范围，按几条真实大路围出来，绝对坐标
    static readonly Vector2[] FrArea = { new Vector2(-5110, -2560), new Vector2(-4830, -2130), new Vector2(-3780, -1990), new Vector2(-3700, -2560), new Vector2(-4030, -3420), new Vector2(-4690, -3400), new Vector2(-4900, -3450), new Vector2(-5030, -3500) };
    public static bool InFr(Vector2 p) { if (World.Plain) return false; bool r = false; var w = FrArea; for (int i = 0, j = w.Length - 1; i < w.Length; j = i++) if ((w[i].y > p.y) != (w[j].y > p.y) && p.x < (w[j].x - w[i].x) * (p.y - w[i].y) / (w[j].y - w[i].y) + w[i].x) r = !r; return r; }

    // 街角那栋尖头老公寓：轮廓来自地图，立面是自己设计的。绝对坐标，逆时针
    public static readonly Vector2[] Wedge = { new Vector2(-4764.8f, -3324.0f), new Vector2(-4764.4f, -3326.7f), new Vector2(-4762.5f, -3328.4f), new Vector2(-4759.8f, -3328.6f), new Vector2(-4710.1f, -3291.8f), new Vector2(-4725.7f, -3268.9f), new Vector2(-4731.9f, -3262.8f), new Vector2(-4746.3f, -3286.8f), new Vector2(-4757.2f, -3308.1f) };
    static readonly Vector2 Tip = new Vector2(-4738, -3295);
    /// 这一块里有没有那栋老公寓；h 是不是地图里它的矩形替身
    public bool HasWedge { get { var p = Tip - org; return World.Real && !World.Plain && p.x > -600 && p.x < 630 && p.y > -430 && p.y < 540; } }
    bool Stand(House h) => HasWedge && h.h > 18 && (new Vector2(h.x, h.z) + org - Tip).sqrMagnitude < 18 * 18;

    /// 老城厢：人民路、中华路这一圈里面，取自地图
    static readonly Vector2[] OldRing = { new Vector2(-489, -973), new Vector2(-476, -1100), new Vector2(-405, -1372), new Vector2(-307, -1615), new Vector2(-159, -1895), new Vector2(-23, -2037), new Vector2(108, -2148), new Vector2(177, -2175), new Vector2(865, -2113), new Vector2(951, -2080), new Vector2(1002, -1913), new Vector2(1059, -1478), new Vector2(1053, -1342), new Vector2(993, -1174), new Vector2(827, -756), new Vector2(675, -560), new Vector2(579, -512), new Vector2(153, -492), new Vector2(-18, -530), new Vector2(-260, -633), new Vector2(-345, -692), new Vector2(-462, -894) };
    static bool In(Vector2 p, Vector2[] w) { bool r = false; for (int i = 0, j = w.Length - 1; i < w.Length; j = i++) if ((w[i].y > p.y) != (w[j].y > p.y) && p.x < (w[j].x - w[i].x) * (p.y - w[i].y) / (w[j].y - w[i].y) + w[i].x) r = !r; return r; }
    public static bool InOld(Vector2 p) => !World.Plain && In(p, OldRing);

    /// 缩到最小还压着路的真楼：往旁边挪几米，不直接去掉
    bool Aside(House h, Row[] near, out House o)
    {
        float w = h.w * 0.8f, d = h.d * 0.8f, x = h.x, z = h.z; o = h; if (Mathf.Min(w, d) <= 4) { w = h.w; d = h.d; } h.w = w; h.d = d; for (int k = 0; k < 32; k++) { float a = k * Mathf.PI / 4, r = 3 + k / 8 * 3; h.x = x + Mathf.Cos(a) * r; h.z = z + Mathf.Sin(a) * r; if (OnRoad(h)) continue; bool hit = false; foreach (var q in near) { float g = (w + d + q.v[2] + q.v[3]) * 0.22f; float dx = q.v[0] - h.x, dz = q.v[1] - h.z; if (dx * dx + dz * dz < g * g && (Mathf.Abs(q.v[0] - x) > 0.1f || Mathf.Abs(q.v[1] - z) > 0.1f)) { hit = true; break; } } if (!hit) return true; } return false;
    }
    /// 这面墙临的是不是热闹的路。小路上只有一部分楼开店，按绝对位置定，换街区不变
    bool Busy(Vector2 p)
    {
        if (World.Plain || !verge.TryGetValue(Cell32(p.x, p.y), out var l)) return true; float best = 99; int cls = 0; foreach (var (r, i) in l) { if (r.over) continue; var d = r.p[i] - r.p[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - r.p[i - 1], d) / Mathf.Max(0.01f, d.sqrMagnitude)), g = (p - r.p[i - 1] - d * t).magnitude - r.half; if (g < best) { best = g; cls = r.cls; } }
        if (cls < 4) return true; var q = p + org; float keep = InFr(q) ? 0.25f : InOld(q) ? 0.7f : 0.45f; return Mathf.Repeat(Mathf.Sin(Mathf.Round(q.x / 9) * 12.99f + Mathf.Round(q.y / 9) * 78.23f) * 43758.5f, 1) < keep;
    }

    /// 楼退在后面的地方，沿人行道里侧砌围墙，隔一段留一个门。先全部找好再砌，免得互相挡
    void Fences()
    {
        var l = new List<Edge>(); foreach (var r in roads)
        {
            if (r.over || r.cls < 3 || r.cls > 4 || r.len < 24) continue; foreach (int q in new[] { 1, -1 })
            {
                Vector2? from = null; Along(r, 4, (p, d, t) =>
                {
                    var s = new Vector2(d.y, -d.x) * q; var o = p + s * (r.half + 4.2f); bool ok = t > 9 && t < r.len - 9 && Mathf.Repeat(t, 32) >= 4 && Index(o) >= 0 && InFr(o + org) && Kerb(o) > 3.4f && Wall(o, 9) > 3.2f && Wall(o + s * 3, 9) > 0.8f && !InWater(o);
                    if (ok && from != null && (o - from.Value).magnitude < 6) l.Add(new Edge { a = from.Value, b = o, n = s, kind = 3 }); from = ok ? o : (Vector2?)null;
                });
            }
        }
        if (HasWedge) for (int i = 0; i < Wedge.Length; i++) Low(Wedge[i] - org, Wedge[(i + 1) % Wedge.Length] - org, 0.6f, 29);
        foreach (var e in l) { edges.Add(e); Low(e.a, e.b, 0.24f, 2.1f); }
    }
}

public partial class World
{
    /// 虹桥、浦东两个机场：不种树；停机坪和航站楼边上是水泥地。范围取自地图
    static bool Airport(Vector2 q) => q.x > -15250 && q.x < -12950 && q.y > -5950 && q.y < -2530 || q.x > 28150 && q.x < 35200 && q.y > -15400 && q.y < -6900;
    static bool Apron(Vector2 q) => Airport(q) && (q.x < -14560 || q.x > -13760 && q.x < 0 || q.x > 29070 && q.x < 31780 && q.y > -13050);

    /// 能铺草种树的地方：老城厢、外滩一带和武康路本来就是硬地或院子，不铺
    bool Soft(Vector2 p) { var q = p + c.org; return !City.InFr(q) && !Apron(q) && !(q.x > -300 && q.x < 900 && q.y > -470 && q.y < 650); }

    /// 绿化：离马路远一点、不在店门口、不贴墙的空地铺成草地，石板小路由地面着色器画
    void Greens(Color[] g, float px)
    {
        System.Threading.Tasks.Parallel.For(1, N - 1, z => { for (int x = 1; x < N - 1; x++) { int k = x + z * N; if (g[k].r > 7 && g[k].g <= 0 && Soft(new Vector2(RX + (x + 0.5f) * px, RZ + (z + 0.5f) * px))) g[k].a = 1; } });
        // 老城厢房子挨着房子，墙边 9 米内是弄堂硬地；再远的空地在真实地图上多半是拆完等着建的地块，长了草
        foreach (var h in c.houses) { if (!City.InOld(new Vector2(h.x, h.z) + c.org)) continue; float hw = h.w / 2 + 9, hd = h.d / 2 + 9, D = Mathf.Sqrt(hw * hw + hd * hd); int x0 = Mathf.Max(0, (int)((h.x - D - RX) / px)), x1 = Mathf.Min(N - 1, (int)((h.x + D - RX) / px)), z0 = Mathf.Max(0, (int)((h.z - D - RZ) / px)), z1 = Mathf.Min(N - 1, (int)((h.z + D - RZ) / px)); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var l = h.Local(RX + (x + 0.5f) * px, RZ + (z + 0.5f) * px); if (Mathf.Abs(l.x) < hw && Mathf.Abs(l.y) < hd) g[x + z * N].a = 0; } }
        foreach (var s in c.shops) { int R = Mathf.CeilToInt(8 / px), a = (int)((s.at.x - RX) / px), b = (int)((s.at.y - RZ) / px); for (int z = Mathf.Max(0, b - R); z <= Mathf.Min(N - 1, b + R); z++) for (int x = Mathf.Max(0, a - R); x <= Mathf.Min(N - 1, a + R); x++) if ((x - a) * (x - a) + (z - b) * (z - b) < R * R) g[x + z * N].a = 0; }
    }

    /// 墙面着色器按这个数认风格：0.9 洋房，0.78 老城厢的灰砖弄堂，0.98 老工人新村的涂料楼，1 其余
    /// 商务区：陆家嘴、静安寺、徐家汇、五角场、人民广场。大楼用玻璃幕墙，窄长的居民楼照旧
    static readonly (float x, float z, float r)[] Cores = { (1700, 260, 760), (-3894, -1198, 600), (-4424, -4546, 480), (2618, 7153, 420), (-1650, -350, 420) };
    static bool Core(Vector2 q) { if (Plain) return false; foreach (var c in Cores) if ((q.x - c.x) * (q.x - c.x) + (q.y - c.z) * (q.y - c.z) < c.r * c.r) return true; return false; }
    bool Hub(House h) => h.h > 14 && h.h < 42 && Mathf.Min(h.w, h.d) > 21 && Core(new Vector2(h.x, h.z) + c.org) || h.kind == 3 && Mathf.Min(h.w, h.d) > 21 && h.h > 17 && h.h < 42 && !City.InOld(new Vector2(h.x, h.z) + c.org) && !City.InFr(new Vector2(h.x, h.z) + c.org);
    static float Skin(bool fr, bool lane, bool slab, bool hub = false) => hub ? 0.96f : fr ? 0.9f : lane ? 0.78f : slab ? 0.98f : 1;

    /// 一团叶子：n 片，铺在椭球里
    void Clump(Walls leaves, Vector3 o, Vector3 r, int n, float a, float b)
    {
        leaves.Room(n * 4, n * 6); for (int j = 0; j < n; j++)
        {
            var w = V(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)); if (w.sqrMagnitude > 1) w.Normalize(); var q = o + Vector3.Scale(w, r); var nor = Vector3.Slerp(V(Rnd(-1, 1), Rnd(-0.1f, 1), Rnd(-1, 1)).normalized, (w + Vector3.up * 0.4f).normalized, 0.6f); var x = Vector3.Cross(Vector3.up, nor); x = x.sqrMagnitude < 0.01f ? Vector3.right : x.normalized; var y = Vector3.Cross(nor, x); float s = Rnd(a, b); int k = leaves.v.Count;
            for (int i = 0; i < 4; i++) { float u = i == 1 || i == 2 ? 1 : -1, v = i > 1 ? 1 : -1; leaves.v.Add(q + x * u * s + y * v * s); leaves.n.Add(nor); leaves.uv.Add(new Vector2((u + 1) / 2, (v + 1) / 2)); leaves.col.Add(Color.white); } leaves.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
    }

    /// 梧桐：主枝往路中间伸，两边的树在路上方搭成拱。to 朝马路，reach 是到路中线多远
    void Plane(Vector2 o, Vector2 to, float reach, Walls leaves)
    {
        solids.Add(new Vector3(o.x, o.y, 0.28f)); float h = Rnd(3.4f, 4.0f), top = Rnd(7.2f, 8.6f); Bark(U(o), U(o, h), 0.27f, 0.20f); props.Box(Models.Mat("3E3B37", 0.1f), U(o, 0.02f), V(1.2f, 0.06f, 1.2f)); var al = new Vector2(-to.y, to.x);
        for (int k = 0; k < 5; k++)
        {
            Vector2 g = k < 3 ? to * reach * Rnd(0.75f, 1.0f) + al * (k - 1) * Rnd(2.4f, 3.4f) : -to * Rnd(1.2f, 2.2f) + al * (k == 3 ? 1 : -1) * Rnd(1.4f, 2.6f); var e = U(o + g, top + Rnd(-0.5f, 0.6f)); var m = Vector3.Lerp(U(o, h), e, 0.5f) + Vector3.up * 0.7f; Bark(U(o, h - 0.2f), m, 0.14f, 0.09f); Bark(m, e, 0.09f, 0.03f);
            Clump(leaves, e, V(2.3f, 1.15f, 2.3f), 17, 0.6f, 0.95f); Clump(leaves, m + Vector3.up * 0.9f, V(1.7f, 0.9f, 1.7f), 9, 0.55f, 0.85f);
        }
    }

    /// 围墙、墙头、墙里的草地和花木
    void Yards(Material trunk, Walls leaves)
    {
        var list = c.edges.Where(e => e.kind == 3).ToList(); if (list.Count == 0) return; int Key(Vector2 p) => Mathf.RoundToInt(p.x * 5) * 100003 + Mathf.RoundToInt(p.y * 5); var ends = new Dictionary<int, int>(); foreach (var e in list) foreach (var p in new[] { e.a, e.b }) { ends.TryGetValue(Key(p), out int k); ends[Key(p)] = k + 1; }
        Material cap = Models.Mat("6E665B", 0.12f), post = Models.Mat("B9AE98", 0.12f), iron = Models.Mat("20262A", 0.4f), grass = Models.Mat("34481F", 0.03f), lamp = Models.Mat("FFE2B0", 0.3f, 2); Material[] skin = { Models.Mat("C2B593", 0.1f), Models.Mat("B3AB9C", 0.1f), Models.Mat("A88B66", 0.1f) };
        foreach (var e in list)
        {
            var o = (e.a + e.b) / 2; var d = (e.b - e.a).normalized; float L = (e.b - e.a).magnitude + 0.05f; var abs = o + c.org; int plot = Mathf.FloorToInt(abs.x / 38) * 31 + Mathf.FloorToInt(abs.y / 38); Seed(new Vector2(plot, plot * 7)); int look = rng.Next(4); var m = skin[look % 3]; Seed(o);
            // 四家里有一家是矮墙加铁栏杆，看得见院子
            float H = look == 3 ? 0.8f : 2.05f; foreach (int z in new[] { 1, -1 }) { Slab(fine, m, o, H / 2, e.n * z, L, H, 0.24f); Slab(fine, cap, o, H + 0.05f, e.n * z, L, 0.1f, 0.36f); }
            if (look == 3) { props.Rod(iron, U(e.a, 1.95f), U(e.b, 1.95f), 0.025f, -1, 4); for (float x = 0.1f; x < L; x += 0.22f) { Bar(iron, e.a + d * x, H, 2.1f, e.n, 0.035f); Bar(iron, e.a + d * x, H, 2.1f, -e.n, 0.035f); } }
            foreach (var p in new[] { e.a, e.b }) if (ends[Key(p)] == 1) { foreach (var v in new[] { e.n, -e.n, d, -d }) Slab(fine, post, p, 1.25f, v, 0.46f, 2.5f, 0.46f); fine.Prism(cap, U(p, 2.62f), V(0.62f, 0.2f, 0.62f), 0.4f, 0.4f); if (rng.NextDouble() < 0.6) { fine.Rod(iron, U(p, 2.7f), U(p, 2.84f), 0.04f, -1, 6).Prism(lamp, U(p, 2.98f), V(0.22f, 0.28f, 0.22f), 0.7f, 0.7f); Glow(p - e.n * 0.6f, new Color(1, 0.76f, 0.46f), 0.5f, 7); } }
            // 草地：往里铺到楼跟前
            float deep = 0.3f; while (deep < 4.6f && c.Wall(o + e.n * (deep + 1), 3) > 0.4f && c.Kerb(o + e.n * (deep + 1)) > 1.2f) deep += 0.7f; if (deep > 1) { Vector2 a = e.a + e.n * 0.12f, b = e.b + e.n * 0.12f; Vector3 p0 = U(a, 0.03f), p1 = U(b, 0.03f), p2 = U(b + e.n * deep, 0.03f), p3 = U(a + e.n * deep, 0.03f); if (Vector3.Cross(p1 - p0, p2 - p0).y > 0) props.Poly(grass, p0, p1, p2, p3); else props.Poly(grass, p3, p2, p1, p0); }
            if (rng.NextDouble() < 0.75) Clump(leaves, U(o + e.n * 0.9f, look == 3 ? 0.8f : 1.9f), V(1.9f, 0.7f, 0.7f), 14, 0.28f, 0.45f);
            if (look == 1 && rng.NextDouble() < 0.6) Clump(leaves, U(o - e.n * 0.1f, 1.7f), V(Mathf.Abs(d.x) * 1.8f + 0.15f, 0.5f, Mathf.Abs(d.y) * 1.8f + 0.15f), 12, 0.16f, 0.28f);
            var t = o + e.n * 3.6f; if (deep > 4.4f && rng.NextDouble() < 0.3 && c.Wall(t, 3) > 2.2f && !solids.Any(z => (new Vector2(z.x, z.y) - t).sqrMagnitude < 25)) Tree(t, trunk, leaves);
        }
    }

    /// 洋房和老公寓的窗：木百叶、窗台、二楼小阳台，没有防盗窗和一排排空调。窗的位置和外墙着色器同一套算法
    void Cottage(Vector2 C, Vector2 n, float W, float D, float H, float seed, float u0, bool shop)
    {
        var m = C + n * D / 2; if (!c.Free(m + n * 1.6f) && !c.Free(m + n * 2.6f)) return; var r = new Vector2(n.y, -n.x); float cw = Mathf.Lerp(2.5f, 3.5f, Fr(seed * 7.13f)), hw = Mathf.Lerp(0.22f, 0.34f, Fr(seed * 3.7f)) * cw, hh = Mathf.Lerp(0.27f, 0.34f, Fr(seed * 5.1f)) * 3.1f, low = shop ? 4.4f : 0.7f;
        Material sill = Models.Mat("B8AE9C", 0.12f), iron = Models.Mat("22272A", 0.4f), wood = Models.Mat(new[] { "3F5A48", "5A3A28", "6E6A5C" }[(int)(Fr(seed * 13.1f) * 2.99f)], 0.2f); bool shut = Fr(seed * 9.7f) < 0.65f, balc = Fr(seed * 4.3f) < 0.6f && !City.InOld(C + c.org); float sw = Mathf.Min(0.42f, (cw - hw * 2) / 2 - 0.06f);
        for (int i = Mathf.CeilToInt(u0 / cw); (i + 1) * cw <= u0 + W; i++)
        {
            var p = m + r * ((i + 0.5f) * cw - u0 - W / 2); for (int f = 0; f < 9; f++)
            {
                float my = (f + 0.55f) * 3.1f, y0 = my - hh, y1 = my + hh; if (y0 < low || y1 > H - 1) continue; Slab(fine, sill, p + n * 0.09f, y0 - 0.05f, n, hw * 2 + 0.24f, 0.1f, 0.2f); Slab(fine, sill, p + n * 0.05f, y1 + 0.08f, n, hw * 2 + 0.2f, 0.14f, 0.1f);
                if (shut && sw > 0.15f) foreach (int z in new[] { -1, 1 }) Slab(fine, wood, p + r * z * (hw + sw / 2 + 0.02f) + n * 0.05f, my, n, sw, hh * 2, 0.06f);
                if (balc && f == 1 && (i & 1) == 0) { float bw = hw * 2 + 0.7f; Slab(fine, sill, p + n * 0.45f, y0 - 0.12f, n, bw, 0.14f, 0.9f); Slab(fine, iron, p + n * 0.87f, y0 + 0.82f, n, bw, 0.05f, 0.05f); for (float x = -bw / 2; x <= bw / 2 + 0.01f; x += 0.15f) Bar(iron, p + r * x + n * 0.87f, y0 - 0.05f, y0 + 0.82f, n, 0.025f); }
            }
        }
        if (H > 7) Slab(fine, sill, m + n * 0.06f, 3.45f, n, W + 0.12f, 0.16f, 0.14f);
    }

    void Corner(Walls w)
    {
        const float H = 29.5f, seed = 0.158f; Material stone = Models.Mat("B4A78E", 0.12f), deep = Models.Mat("857A68", 0.12f), iron = Models.Mat("23282A", 0.35f); int k = City.Wedge.Length; var top = new Vector3[k];
        for (int i = 0; i < k; i++)
        {
            Vector2 a = City.Wedge[i] - c.org, b = City.Wedge[(i + 1) % k] - c.org, d = (b - a).normalized, n = new Vector2(d.y, -d.x), m = (a + b) / 2; float W = (b - a).magnitude; top[k - 1 - i] = U(a, H); int bays = Mathf.Max(1, Mathf.RoundToInt(W / 3.4f));
            w.Quad(U(m), U(n), W, 0, H, new Color(seed, H / 600, 0, 0.65f), 0); int q0 = w.uv.Count - 4; for (int j = 0; j < 4; j++) { var q = w.uv[q0 + j]; q.x = Mathf.Round(q.x / W) * bays * 3.2f; w.uv[q0 + j] = q; }
            // 底下两层石头、三层和顶层的通长阳台、厚檐口
            foreach (var (y, hh, o) in new[] { (0.45f, 0.9f, 0.2f), (4.6f, 0.4f, 0.4f), (8.85f, 0.35f, 0.3f), (H - 0.2f, 0.5f, 0.9f), (H - 0.7f, 0.4f, 0.5f) }) Slab(props, y < 1 ? deep : stone, m + n * o / 2, y, n, W + o, hh, o);
            foreach (float y in new[] { 9.1f, H - 5.0f }) { Slab(props, stone, m + n * 0.55f, y, n, W + 0.9f, 0.2f, 1.1f); props.Rod(iron, U(a + n * 1.05f, y + 1.0f), U(b + n * 1.05f, y + 1.0f), 0.03f, -1, 4); for (float x = 0; x < W; x += 0.3f) Bar(iron, a + d * x + n * 1.05f, y + 0.1f, y + 1.0f, n, 0.03f); }
            if (W > 8) for (float x = 4; x < W - 2; x += 8) Glow(a + d * x + n * 1.5f, new Color(1, 0.72f, 0.42f), 0.5f, 9);
        }
        if (Vector3.Cross(top[1] - top[0], top[2] - top[0]).y < 0) System.Array.Reverse(top); props.Poly(Models.Mat("4A4642", 0.1f), top);
    }

    /// 外滩后街：空着的路口摆花箱和长椅；店门口的三轮货车
    void Squares(Walls leaves)
    {
        if (Plain) return; Material box = Models.Mat("5C5850", 0.12f), wood = Models.Mat("6A4A30", 0.3f), iron = Models.Mat("26292C", 0.4f), blue = Models.Mat("2C5A86", 0.3f), tyre = Models.Mat("1A1B1C", 0.2f), card = Models.Mat("A67C48", 0.08f);
        bool Near(Vector2 p) { var q = p + c.org; return q.y > -330 && q.y < 520 && q.x > -300 && q.x < River(q.y) - 20; } bool Clear(Vector2 p, float r) => !solids.Any(z => (new Vector2(z.x, z.y) - p).sqrMagnitude < (r + z.z) * (r + z.z)) && !c.shops.Any(z => (z.at - p).sqrMagnitude < 9) && !c.doors.Any(z => (z.at - p).sqrMagnitude < 9);
        for (int gz = Mathf.CeilToInt((City.GZ0 + c.org.y) / 11); gz * 11 < City.GZ0 + City.GH + c.org.y; gz++) for (int gx = Mathf.CeilToInt((City.GX0 + c.org.x) / 11); gx * 11 < City.GX0 + City.GW + c.org.x; gx++)
        {
            var o = new Vector2(gx * 11, gz * 11) - c.org; int k = City.Index(o); if (k < 0 || c.cell[k] != 2 || !Near(o) || c.Wall(o, 5) < 3.6f || c.Kerb(o) < 3.6f || c.Roof(o, 2, 4) || !Clear(o, 2.4f)) continue; Seed(o); var f = Rnd(0, 1) < 0.5f ? new Vector2(0.94f, 0.34f) : new Vector2(-0.34f, 0.94f); var s = new Vector2(-f.y, f.x);
            foreach (var v in new[] { f, -f }) Slab(props, box, o, 0.3f, v, 1.4f, 0.6f, 2.6f); Clump(leaves, U(o, 0.85f), V(0.9f, 0.35f, 0.9f), 26, 0.2f, 0.34f); solids.Add(new Vector3(o.x, o.y, 1.3f));
            var b = o + s * 1.5f; if (rng.NextDouble() < 0.5 && c.Free(b)) { Slab(props, wood, b, 0.45f, s, 1.7f, 0.06f, 0.45f); foreach (int z in new[] { -1, 1 }) Slab(props, iron, b + f * z * 0.7f, 0.22f, s, 0.06f, 0.44f, 0.4f); solids.Add(new Vector3(b.x, b.y, 0.5f)); }
        }
        foreach (var q in c.shops)
        {
            if (!q.open || !q.street || !Near(q.at) || Fr(q.seed * 23.7f) > 0.14f) continue; var al = new Vector2(-q.n.y, q.n.x); var o = q.wall + q.n * 1.1f + al * (q.width / 2 + 0.1f); int k = City.Index(o); if (k < 0 || c.cell[k] == 3 || c.Kerb(o) < 0.8f || solids.Any(z => (new Vector2(z.x, z.y) - o).sqrMagnitude < 2.6f)) continue; Seed(o);
            Vector3 P(float a, float h, float s) => U(o + al * a + q.n * s, h); foreach (var v in new[] { al, -al }) Slab(props, blue, o, 0.62f, v, 0.9f, 0.3f, 1.3f); foreach (var (a, s) in new[] { (-0.35f, 0.5f), (-0.35f, -0.5f), (1.25f, 0f) }) props.Rod(tyre, P(a, 0.3f, s - 0.03f), P(a, 0.3f, s + 0.03f), 0.3f, -1, 12);
            props.Rod(blue, P(0.6f, 0.6f, 0), P(1.2f, 0.75f, 0), 0.035f, -1, 5).Rod(blue, P(1.25f, 0.3f, 0), P(1.1f, 1.05f, 0), 0.03f, -1, 5).Rod(iron, P(1.1f, 1.05f, -0.28f), P(1.1f, 1.05f, 0.28f), 0.022f, -1, 5).Box(tyre, P(0.75f, 0.85f, 0), V(0.24f, 0.08f, 0.24f)); for (int i = 0; i < 4; i++) props.Box(card, P(Rnd(-0.45f, 0.35f), 0.95f + i / 2 * 0.34f, Rnd(-0.2f, 0.2f)), V(0.42f, 0.33f, 0.38f)); solids.Add(new Vector3(o.x, o.y, 0.6f));
        }
    }
}
