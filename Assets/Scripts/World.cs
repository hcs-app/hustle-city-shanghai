using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// 把街区搭出来：楼、店铺、招牌、路灯、树、地面、陆家嘴，顺便把所有灯光烤进一张俯视图
public partial class World
{
    /// 检查用：有多少东西落在车道里
    public string Strays() { var bad = solids.Where(q => c.Kerb(new Vector2(q.x, q.y)) < q.z * 0.5f && !c.Roof(new Vector2(q.x, q.y), 3, 99)).ToList(); return $"{bad.Count}/{solids.Count} {string.Join(" ", bad.Take(6).Select(q => $"({q.x:0},{q.y:0} 半径{q.z:0.0})"))}"; }
    readonly City c; readonly Transform root; System.Random rng = new System.Random(5); void Seed(Vector2 p) => rng = c.Dice(p.x, p.y); Vector3 Abs(float x, float z) => new Vector3(x - c.org.x, 0, z - c.org.y); const int N = 1024; const float RX = -480, RZ = -430, Size = 900; static readonly Vector3[] light = new Vector3[N * N];
    readonly Shape props = new Shape(), marks = new Shape(); public readonly List<Vector2> steam = new List<Vector2>(); public readonly List<Vector3> solids = new List<Vector3>(); public Texture2D map;
    public readonly List<Vector3> lamps = new List<Vector3>(); public readonly Dictionary<House, Transform> parked = new Dictionary<House, Transform>();
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z); static Vector3 U(Vector2 p, float y = 0) => new Vector3(p.x, y, p.y); float Rnd(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static Color Hex(string h) => Models.Hex(h);
    void Sign(string s, float h, Color col, float boost, Vector3 p, Quaternion q) => Yard.Do(() => { var t = Signs.Text(s, h, col, boost, root); t.position = p; t.rotation = q; });
    /// 这一块自己造的网格和贴图，换走时直接还掉，不用让引擎满世界去找
    public readonly List<UnityEngine.Object> own = new List<UnityEngine.Object>(); GameObject Own(GameObject g) { foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) own.Add(f.sharedMesh); return g; }

    class Walls { public List<Vector3> v = Bin<Vector3>.Get(), n = Bin<Vector3>.Get(); public List<Vector2> uv = Bin<Vector2>.Get(); public List<Color> col = Bin<Color>.Get(); public List<int> t = Bin<int>.Get();
        void Done() { Bin<Vector3>.Put(v); Bin<Vector3>.Put(n); Bin<Vector2>.Put(uv); Bin<Color>.Put(col); Bin<int>.Put(t); v = n = null; uv = null; col = null; t = null; }
        public void Room(int a, int b) { Bin<Vector3>.Room(ref v, a); Bin<Vector3>.Room(ref n, a); Bin<Vector2>.Room(ref uv, a); Bin<Color>.Room(ref col, a); Bin<int>.Room(ref t, b); }
        static int[] idx = new int[0]; static Walls[] own = new Walls[0];
        /// 沿墙面向右 = 上 × 法线，和着色器里的约定一致
        public void Quad(Vector3 mid, Vector3 nor, float w, float y0, float y1, Color c, float u0) { Room(4, 6); var r = Vector3.Cross(Vector3.up, nor); int k = v.Count; for (int i = 0; i < 4; i++) { float s = i == 1 || i == 2 ? 1 : -1, y = i > 1 ? y1 : y0; v.Add(mid + r * s * w / 2 + Vector3.up * y); n.Add(nor); uv.Add(new Vector2(u0 + (s + 1) * w / 2, y - (u0 < 0 ? 0 : 0))); col.Add(c); } t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); }
        /// 按 90 米一块切开：看不见的、灯照不到的就不用画
        public void Tiles(string name, Material m, Transform p, Func<GameObject, GameObject> mine)
        {
            const float Z = 90; var by = new Dictionary<(int, int), Walls>(); if (idx.Length < v.Count) { int cap = Mathf.NextPowerOfTwo(v.Count); idx = new int[cap]; own = new Walls[cap]; } else Array.Clear(own, 0, v.Count);
            for (int i = 0; i < t.Count; i += 3)
            {
                var o = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3; float size = !Plain && Mathf.Max(Mathf.Abs(o.x), Mathf.Abs(o.z)) > 630 ? Z * 5 : Z; int far = size > Z ? 100000 : 0; var k = (Mathf.FloorToInt(o.x / size) + far, Mathf.FloorToInt(o.z / size)); if (!by.TryGetValue(k, out var w)) by[k] = w = new Walls(); w.Room(3, 3);
                for (int j = 0; j < 3; j++) { int a = t[i + j]; if (own[a] != w) { own[a] = w; idx[a] = w.v.Count; w.v.Add(v[a]); w.n.Add(n[a]); w.uv.Add(uv[a]); w.col.Add(col[a]); } w.t.Add(idx[a]); }
            }
            foreach (var w in by.Values) Yard.Do(() => { mine(w.Make(name, m, p)); w.Done(); }); Done();
        }
        public GameObject Make(string name, Material m, Transform p) { var g = new GameObject(name); g.transform.SetParent(p, false); var q = new Mesh { indexFormat = IndexFormat.UInt32 }; q.SetVertices(v); q.SetNormals(n); q.SetUVs(0, uv); q.SetColors(col); q.SetTriangles(t, 0); g.AddComponent<MeshFilter>().sharedMesh = q; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g; } }

    /// 着色器的全局贴图不算“有人用”，自己留着引用，清理旧街区时才不会被误删
    Texture2D ground, glow, farWater; Texture2D Hold(string n, Texture2D t) { if (n == "_Ground") ground = t; else if (n == "_CityLight") glow = t; else farWater = t; return t; }
    /// 换上这一块：把它的地面和灯光交给着色器
    public void Show() { Shader.SetGlobalTexture("_Ground", ground); Shader.SetGlobalTexture("_CityLight", glow); Shader.SetGlobalTexture("_DeckLight", high); Shader.SetGlobalTexture("_FarWater", farWater); Shader.SetGlobalVector("_CityRect", new Vector4(RX, RZ, Size, 0)); }
    public World(City city, Transform r) { c = city; root = r; }
    /// 分步搭，一帧做一步，免得卡
    readonly System.Diagnostics.Stopwatch lap = new System.Diagnostics.Stopwatch(); bool Long() => lap.ElapsedMilliseconds > 5; public bool rush; // rush：一口气搭完，不等下一帧
    readonly Batch bikes = new Batch(40), near = new Batch(24), wide = new Batch(64), paint = new Batch(64);
    public IEnumerator<string> Steps()
    {
        Array.Clear(light, 0, light.Length); lap.Restart(); foreach (int _ in Houses()) { yield return "楼"; lap.Restart(); } yield return "楼"; lap.Restart(); foreach (int _ in Streets()) { yield return "路"; lap.Restart(); } yield return "路"; lap.Restart(); foreach (int _ in Shops()) { yield return "店"; lap.Restart(); } yield return "店"; lap.Restart(); foreach (int _ in Extras()) { yield return "杂物"; lap.Restart(); } yield return "杂物"; foreach (int _ in bikes.Build("Parked", root, 8, Own)) yield return "停车"; Skyline(); foreach (var s in solids) if (s.z < 0.45f) c.Block(new Vector2(s.x, s.y), s.z); yield return "远景";
        if (Real) { Finish(); yield return "细节"; foreach (int _ in near.Add(fine, 0.9f)) yield return "合并"; fine.Done(); foreach (int _ in near.Build("Fine", root, 12, Own)) yield return "合并"; } foreach (int _ in Ground()) yield return "地面"; yield return "地面"; foreach (int _ in wide.Add(props, Real ? 0.9f : 0)) yield return "小物"; props.Done(); foreach (int _ in wide.Build("Props", root, 0, Own)) yield return "小物"; if (hole.Count > 0) marks.Cull(q => q.y > 0 && q.y < 0.032f && c.Open(new Vector2(q.x, q.z))); foreach (int _ in paint.Add(marks, 0)) yield return "标线"; marks.Done(); foreach (int _ in paint.Build("Marks", root, 4, Own, false)) yield return "标线"; foreach (int _ in Map()) yield return "地图"; yield return "地图";
    }

    void Glow(Vector2 p, Color col, float power, float radius)
    {
        float px = (p.x - RX) / Size * N, pz = (p.y - RZ) / Size * N, R = radius / Size * N; int r = Mathf.CeilToInt(R); var add = new Vector3(col.r, col.g, col.b) * power;
        for (int j = Mathf.Max(0, (int)pz - r); j <= Mathf.Min(N - 1, (int)pz + r); j++) for (int i = Mathf.Max(0, (int)px - r); i <= Mathf.Min(N - 1, (int)px + r); i++) { float q = ((i + 0.5f - px) * (i + 0.5f - px) + (j + 0.5f - pz) * (j + 0.5f - pz)) / (R * R); if (q < 1) light[i + j * N] += add * ((1 - q) * (1 - q)); }
    }

    // ───── 楼 ─────
    IEnumerable<int> Houses()
    {
        var w = new Walls(); var shopSides = new HashSet<(House, int)>(); Material tile = Models.Mat("6B3A2C", 0.18f), tile2 = Models.Mat("4A4744", 0.18f), flat = Models.Mat("3A3B3E", 0.1f), rim = Models.Mat("8A8580", 0.15f), dark = Models.Mat("25272A", 0.2f), ac = Models.Mat("C9CBC8", 0.3f), pipe = Models.Mat("77736C", 0.3f);
        foreach (var h in c.houses)
        {
            if (Long()) yield return 0; if (h.kind == 9) continue; var C = new Vector2(h.x, h.z); Seed(C); float seed = Rnd(0, 1); float u = Rnd(0, 40); bool inPlay = City.Index(C) >= 0; bool gable = h.h > 4 && Mathf.Min(h.w, h.d) < 15 && (h.h < 13 || h.h < 30 && Port.Estate(C + c.org)); float H = Mathf.Max(3.4f, h.h); bool pal = Real && (h.kind == 8 || Waterfront(h)); if (pal) { gable = false; Palace(h, w, H, inPlay); } if (Real && !pal && Backstreet(h)) { Stone(h, w, H, inPlay); continue; } bool fr = Real && !pal && h.h < 42 && City.InFr(C + c.org); if (fr && H < 17 && Mathf.Min(h.w, h.d) < 22) gable = true; bool lane = Real && !pal && !fr && H < 15 && City.InOld(C + c.org), slab = Real && !Plain && !fr && !lane && H > 12 && H < 31 && Mathf.Max(h.w, h.d) > 1.7f * Mathf.Min(h.w, h.d); if (lane && Mathf.Min(h.w, h.d) < 20) gable = true;
            bool tower = Real && !pal && H > 42 && Mathf.Min(h.w, h.d) > 8; if (tower) Tower(h, w, H, seed, inPlay, c.shops.Any(q => q.street && (q.wall - C).sqrMagnitude < (h.w * h.w + h.d * h.d) / 3)); if (tower) continue;
            if (!pal)
            for (int s = 0; s < 4; s++) { var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); float W = s < 2 ? h.d : h.w, D = s < 2 ? h.w : h.d; bool shop = c.shops.Any(q => q.street && (q.wall - C - n * D / 2).sqrMagnitude < W * W / 3 && Vector2.Dot(q.n, n) > 0.9f); if (Real && inPlay && H < 40 && (C - c.dealer.at).magnitude < Zone) { Side(h, C, n, W, D, H, seed); if (H > 14) Slab(props, rim, C + n * (D / 2 + 0.12f), H - 0.15f, n, W + 0.3f, 0.5f, 0.35f); continue; } w.Quad(U(C + n * D / 2), U(n), W, 0, H, new Color(seed, H / 600, shop ? 1 : 0, Skin(fr, lane, slab, Real && !Plain && Hub(h))), u); float ua = u; u += W;
                if (!inPlay || H > 45) continue; if (Real && H <= 42) { if (!Plain && Hub(h)) continue; if (fr || lane) Cottage(C, n, W, D, H, seed, ua, shop); else Dress(C, n, W, D, H, seed, ua, shop); if (H > 14) Slab(props, rim, C + n * (D / 2 + 0.12f), H - 0.15f, n, W + 0.3f, 0.5f, 0.35f); continue; } var along = new Vector2(-n.y, n.x);
                // 空调外机、落水管
                for (float q = 2; q < W - 1; q += Rnd(2.6f, 5)) for (float y = shop ? 5.2f : 3.4f; y < H - 1.5f; y += 3.1f) if (rng.NextDouble() < 0.30) Slab(props, ac, C + n * (D / 2 + 0.2f) + along * (q - W / 2), y, n, 0.8f, 0.56f, 0.34f);
                if (rng.NextDouble() < 0.6) { var p = C + n * (D / 2 + 0.07f) + along * (W / 2 - 0.3f); props.Rod(pipe, U(p, 0), U(p, H), 0.055f, -1, 6); }
                if (H > 14) Slab(props, rim, C + n * (D / 2 + 0.12f), H - 0.15f, n, W + 0.3f, 0.5f, 0.35f); }
            if (!pal && !(Real && inPlay && H < 40 && (C - c.dealer.at).magnitude < Zone)) Relief(h, H, inPlay);
            Vector3 P(float a, float b, float y) => U(h.World(a, b), y); float hw = h.w / 2 + (gable ? 0.45f : 0), hd = h.d / 2 + (gable ? 0.45f : 0);
            if (gable)
            {
                float rise = Mathf.Min(h.w, h.d) * 0.28f; var m = lane ? Models.Mat("35363A", 0.12f) : fr ? Models.Mat(seed < 0.7f ? "8A4532" : "5A4038", 0.15f) : seed < 0.6f ? tile : tile2; bool X = h.w > h.d; Vector3 r0 = X ? P(-hw, 0, H + rise) : P(0, -hd, H + rise), r1 = X ? P(hw, 0, H + rise) : P(0, hd, H + rise); Vector3 A = P(-hw, -hd, H - 0.12f), B = P(hw, -hd, H - 0.12f), D2 = P(-hw, hd, H - 0.12f), E = P(hw, hd, H - 0.12f);
                void Both(Vector3 a, Vector3 b, Vector3 q, Vector3 d) { props.Poly(m, a, b, q, d).Poly(dark, d, q, b, a); } if (X) { Both(A, r0, r1, B); Both(E, r1, r0, D2); props.Poly(rim, A, D2, r0).Poly(rim, D2, A, r0).Poly(rim, B, E, r1).Poly(rim, E, B, r1); } else { Both(D2, r1, r0, A); Both(B, r0, r1, E); props.Poly(rim, A, B, r0).Poly(rim, B, A, r0).Poly(rim, D2, E, r1).Poly(rim, E, D2, r1); }
                if (inPlay && rng.NextDouble() < 0.5) { var q = h.World(Rnd(-0.3f, 0.3f) * h.w, Rnd(-0.3f, 0.3f) * h.d); props.Box(rim, U(q, H + rise * 0.7f + 0.5f), V(0.6f, 1.6f, 0.6f)); }
            }
            else { props.Poly(flat, P(-hw, -hd, H), P(-hw, hd, H), P(hw, hd, H), P(hw, -hd, H)); if (H > 16) for (int k = 0; k < 2; k++) { var q = h.World(Rnd(-0.25f, 0.25f) * h.w, Rnd(-0.25f, 0.25f) * h.d); props.Box(rim, U(q, H + 1.3f), V(Rnd(2, 5), 2.6f, Rnd(2, 4))); } }
        }
        if (c.HasWedge) Corner(w);
        foreach (var h in c.far) { if (Long()) yield return 0; var C = new Vector2(h.x, h.z); Seed(C); float seed = Rnd(0, 1); if (Real && (h.kind == 8 || Waterfront(h))) { Palace(h, w, h.h, false); continue; } if (Real && Backstreet(h)) { Stone(h, w, h.h, false); continue; } if (Real && (h.kind & 1) == 0 && h.h > 42 && Mathf.Min(h.w, h.d) > 8 && C.sqrMagnitude < 2800 * 2800) { Tower(h, w, h.h, seed, false, false); continue; } if ((h.kind & 1) == 0 && h.h > 45 && C.sqrMagnitude < 2500 * 2500) Relief(h, h.h, false); for (int s = 0; s < 4; s++) { var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); w.Quad(U(C + n * (s < 2 ? h.w : h.d) / 2), U(n), s < 2 ? h.d : h.w, 0, h.h, new Color(seed, h.h / 600, 0, Real && !Plain && Hub(h) ? 0.96f : Real && h.h < 42 && City.InFr(C + c.org) ? 0.9f : 1), s * 50); } }
        Yard.Do(() => { if (!facadeM) { facadeM = new Material(Resources.Load<Shader>("Facade")); facadeM.SetTexture("_Brick", Tex("brick_wall_006_diff_1k")); facadeM.SetTexture("_Plaster", Tex("plaster_grey_04_diff_1k")); facadeM.SetTexture("_Concrete", Tex("concrete_wall_008_diff_1k")); } }); w.Tiles("Facades", facadeM ? facadeM : Yard.Get(() => facadeM), root, Own);
    }
    /// 每块街区都一样的材质，只做一次
    static Material facadeM, leafM, floorM, holeM, deckM0, shopM, groundM;
    static Texture Tex(string n) => Resources.Load<Texture2D>("Tex/" + n);
    /// 贴着墙的盒子：n 朝外
    static void Slab(Shape s, Material m, Vector2 p, float y, Vector2 n, float w, float hgt, float depth)
    {
        Vector3 f = U(n) * depth / 2, r = Vector3.Cross(Vector3.up, U(n)) * w / 2, u = Vector3.up * hgt / 2, o = U(p, y); Vector3 Q(int a, int b, int e) => o + r * a + u * b + f * e;
        s.Poly(m, Q(-1, -1, 1), Q(1, -1, 1), Q(1, 1, 1), Q(-1, 1, 1)).Poly(m, Q(-1, 1, -1), Q(-1, 1, 1), Q(1, 1, 1), Q(1, 1, -1)).Poly(m, Q(-1, -1, -1), Q(1, -1, -1), Q(1, -1, 1), Q(-1, -1, 1)).Poly(m, Q(-1, -1, -1), Q(-1, -1, 1), Q(-1, 1, 1), Q(-1, 1, -1)).Poly(m, Q(1, -1, 1), Q(1, -1, -1), Q(1, 1, -1), Q(1, 1, 1));
    }

    // ───── 路 ─────
    IEnumerable<int> Streets()
    {
        Material white = Models.Mat("B9B9B2", 0.25f), yellow = Models.Mat("C99A2A", 0.25f), pole = Models.Mat("3B4046", 0.45f), lamp = Models.Mat("FFE2B0", 0.2f, 6), trunk = Models.Mat("6A6558", 0.1f); var warm = new Color(1, 0.78f, 0.53f); var leaves = new Walls(); var deg = new Dictionary<int, List<Road>>();
        var stoneM = Models.Mat("7E7C77", 0.12f);
        foreach (var r in c.roads) if (!r.over) foreach (int k in new[] { r.a, r.b }) { if (!deg.TryGetValue(k, out var l)) deg[k] = l = new List<Road>(); l.Add(r); }
        float Trim(Road r, int node) { var l = deg[node]; if (l.Count < 3) return 0; float m = 0; foreach (var o in l) if (o != r) m = Mathf.Max(m, o.half); return m + 1.2f; }
        void Bar(Material m, Vector2 p, Vector2 d, float w, float L, float y) { var s = new Vector2(d.y, -d.x) * w / 2; var e = d * L / 2; marks.Poly(m, U(p - s - e, y), U(p - s + e, y), U(p + s + e, y), U(p + s - e, y)); }
        foreach (var r in c.roads)
        {
            if (Long()) yield return 0; Seed(r.p[0]); if (r.over) { Viaduct(r); continue; }
            float t0 = Trim(r, r.a), t1 = r.len - Trim(r, r.b), next = t0 + 4, tree = t0 + 7; bool za = t0 > 0 && r.len > 26, zb = t1 < r.len && r.len > 26; int n = 0; float last = -9; Signals(r, pole, white); var rivals = Rivals(r);
            City.Along(r, 0.5f, (p, d, t) =>
            {
                var s = new Vector2(d.y, -d.x); float z0 = t0 + (za ? 5 : 0), z1 = t1 - (zb ? 5 : 0);
                foreach (var (on, at) in new[] { (za, t0 + 2f), (zb, t1 - 2f) }) if (on && Mathf.Abs(t - at) < 0.26f && Mathf.Abs(last - at) > 0.3f) { last = at; for (float q = -r.half + 0.5f; q < r.half - 0.3f; q += 0.95f) Bar(white, p + s * q, d, 0.48f, 3.2f, 0.013f); }
                foreach (var (on, at, side0) in new[] { (za && !r.one, t0 + 4.7f, -1), (zb, t1 - 4.7f, 1) }) if (on && t <= at && t + 0.5f > at) { float a0 = r.one ? -r.half + 0.4f : 0.2f, a1 = r.half - 0.4f; Bar(white, p + s * side0 * (a0 + a1) / 2, s, 0.32f, a1 - a0, 0.013f); }
                if (t > z0 && t < z1)
                {
                    if (!r.one && !Under(rivals, r, p, false)) Bar(yellow, p, d, 0.13f, 0.52f, 0.012f); bool dash = Mathf.Repeat(t, 9) < 4; int side = r.one ? 0 : 1; int tick = Mathf.RoundToInt(t * 2);
                    // 大路两侧的实线，和进路口前每条车道的箭头
                    if (r.cls < 4 && tick % 4 == 0) foreach (int q in new[] { 1, -1 }) if (!Under(rivals, r, p + s * q * (r.half - 0.35f), true)) Bar(r.one && q < 0 && r.lanes > 1 ? yellow : white, p + s * q * (r.half - 0.35f), d, 0.17f, 2.06f, 0.012f);
                    if (Real && !Under(rivals, r, p, false)) RoadText(r, p, d, s, t, t0, t1, yellow);
                    if (r.cls < 4 && r.len > 45) foreach (int fw in r.one ? new[] { 1 } : new[] { 1, -1 }) if (Mathf.Abs(t - (fw > 0 ? t1 - 16 : t0 + 16)) < 0.26f) {
                        var e = d * fw; var u = s * fw; int nd = fw > 0 ? r.b : r.a; bool L = false, S = false, R = false; foreach (var q in deg[nd]) { if (q == r || q.one && q.a != nd) continue; int m = q.p.Count - 1; var g = (q.a == nd ? q.p[1] - q.p[0] : q.p[m - 1] - q.p[m]).normalized; float a = -Vector2.SignedAngle(e, g); if (a < -35 && a > -150) L = true; else if (a > 35 && a < 150) R = true; else if (Mathf.Abs(a) <= 35) S = true; }
                        for (int k = 0; k < r.lanes; k++)
                        {
                            var o = p + u * (r.one ? (k + 0.5f) * 3.4f - r.lanes * 1.7f : (k + 0.5f) * 3.35f); bool left = L && k == 0, right = R && k == r.lanes - 1, on = S && (r.lanes == 1 || !(left && r.lanes > 2)); if (!left && !right) on = true; void Tip(Vector2 at, Vector2 to) { var w = new Vector2(to.y, -to.x) * (Mathf.Abs(Vector2.Dot(to, e)) > 0.5f ? 0.42f : 0.95f); marks.Poly(white, U(at + to * (Mathf.Abs(Vector2.Dot(to, e)) > 0.5f ? 1.25f : 0.8f), 0.012f), U(at + w, 0.012f), U(at - w, 0.012f)); }
                            Bar(white, o - e * 0.9f, d, 0.2f, 3.8f, 0.012f); if (on) { Bar(white, o + e * 1.4f, d, 0.15f, 0.9f, 0.012f); Tip(o + e * 1.8f, e); } foreach (int z in new[] { -1, 1 }) if (z < 0 ? left : right) { var v = u * z; var c0 = o + e * (on ? 0.1f : 0.95f); Bar(white, c0 + v * 0.27f, v, 0.42f, 0.55f, 0.012f); Tip(c0 + v * 0.5f, v); }
                        }
                    }
                    for (int k = 1; k < r.lanes; k++) foreach (int q in side == 0 ? new[] { 1 } : new[] { -1, 1 }) if ((dash || r.len > 45 && (q > 0 ? t1 - t < 34 : t - t0 < 34)) && !(Real && k == r.lanes - 1 && BusLane(r, t0, t1) && (q > 0 ? t - t0 : t1 - t) > 14 && (q > 0 ? t1 - t : t - t0) > 40) && !Under(rivals, r, p + s * (r.one ? -r.half + 0.25f + k * 3.4f : q * k * 3.3f), false)) Bar(white, p + s * (r.one ? -r.half + 0.25f + k * 3.4f : q * k * 3.3f), d, 0.17f, 0.52f, 0.012f);
                }
                if (City.Index(p) < 0) return;
                if (Real && Mathf.RoundToInt(t * 2) % 4 == 0 && t > t0 && t < t1) foreach (int q in new[] { 1, -1 }) { var o = p + s * q * (r.half + 0.13f); int kk = City.Index(o + s * q * 0.6f), k0 = City.Index(o); if (kk < 0 || k0 < 0 || c.cell[kk] == 3 || c.Wall(o, 1) < 0.5f || Mouth(o, 0.9f)) continue; Slab(props, stoneM, o, 0.055f, -s * q, 1.985f, 0.13f, 0.16f); }
                if (t >= next) { next = t + 27; int q = n++ % 2 == 0 ? 1 : -1; for (int k = 0; k < 2; k++, q = -q) { var o = p + s * q * (r.half + 0.9f); int ko = City.Index(o); if (!c.Free(o) || ko < 0 || c.cell[ko] == 3 || c.Kerb(o) < 0.4f || c.Roof(o, 1.5f, 12.5f) || Mouth(o, 1.5f)) continue; var arm = LampPost(o, -s * q, 0, r.cls < 3, r.cls < 3); Glow(o - s * q * (r.cls < 3 ? 4 : 2.2f), warm, Real ? (r.cls < 3 ? 1.7f : 0.95f) : 1.5f, r.cls < 3 ? 21 : 15); lamps.Add(arm); solids.Add(new Vector3(o.x, o.y, 0.2f)); break; } }
                if (t >= tree && t < t1 - 6) { bool arch = Real && City.InFr(p + c.org); tree = t + (arch ? 8.5f : 11); foreach (int q in new[] { 1, -1 }) { var o = p + s * q * (r.half + 1.5f); int k = City.Index(o); if (k < 0 || c.cell[k] != 2 || c.Wall(o, 3) < 2.2f || !c.Pavement(o, -s * q, 1.0f, 1.5f) || c.Roof(o, 2.5f, 12) || Mouth(o, 2) || rng.NextDouble() < 0.15 || solids.Any(z => (new Vector2(z.x, z.y) - o).magnitude < 3)) continue; if (arch) Plane(o, -s * q, r.half + 1.5f, leaves); else Tree(o, trunk, leaves); } }
            });
        }
        if (Real) { yield return 0; Promenade(trunk, leaves); yield return 0; Campus(trunk, leaves); yield return 0; Yards(trunk, leaves); yield return 0; Squares(leaves); }
        // 公园里的树：按绝对位置每 9 米一格
        yield return 0; { var green = c.Raster(City.GX0, City.GZ0, 1, City.GH, c.parks); int n = 0, wild = 0; for (int gz = Mathf.CeilToInt((City.GZ0 + c.org.y) / 9); gz * 9 < City.GZ0 + City.GH + c.org.y - 9; gz++) for (int gx = Mathf.CeilToInt((City.GX0 + c.org.x) / 9); gx * 9 < City.GX0 + City.GW + c.org.x - 9 && n < 260; gx++) { if (Long()) yield return 0; var o = new Vector2(gx * 9 - c.org.x, gz * 9 - c.org.y); Seed(o); if (rng.NextDouble() < 0.45) continue; o += new Vector2(Rnd(1, 8), Rnd(1, 8)); int k = City.Index(o); if (k < 0 || c.cell[k] != 2 || !green[k % City.GW + k / City.GW * City.GH] && (!Real || Plain || wild >= 420 || rng.NextDouble() > 0.13 || c.Kerb(o) < 90 || !Soft(o) || Airport(o + c.org)) || c.Wall(o, 3) < 2.5f || solids.Any(z => (new Vector2(z.x, z.y) - o).sqrMagnitude < 9)) continue; Tree(o, trunk, leaves); if (!green[k % City.GW + k / City.GW * City.GH]) { wild++; continue; } n++; if (n % 5 == 0) { var q = o + new Vector2(2.4f, 0); props.Rod(pole, U(q), U(q, 3.2f), 0.05f, 0.04f).Prism(lamp, U(q, 3.35f), V(0.26f, 0.3f, 0.26f), 0.8f, 0.8f); Glow(q, warm, 0.8f, 10); } } }
        yield return 0; if (!leafM) { Seed(Vector2.zero); var px = Enumerable.Repeat(new Color(0.23f, 0.27f, 0.10f, 0), 128 * 128).ToArray(); for (int k = 0; k < 30; k++) { float x = Rnd(16, 112), y = Rnd(16, 112), a = Rnd(0, 6.28f), L = Rnd(10, 15); var cc = Color.Lerp(new Color(0.09f, 0.15f, 0.05f, 1), new Color(0.26f, 0.24f, 0.08f, 1), Mathf.Pow(Rnd(0, 1), 3)); for (int j = 0; j < 128; j++) for (int i = 0; i < 128; i++) { float u = i - x, v = j - y, q = Mathf.Sqrt(u * u + v * v), t = Mathf.Atan2(v, u) - a, lobe = 0.52f + 0.30f * Mathf.Abs(Mathf.Cos(t * 2.5f)) + 0.10f * Mathf.Abs(Mathf.Cos(t * 7.5f)); if (Mathf.Abs(Mathf.DeltaAngle(t * Mathf.Rad2Deg, 180)) < 25) lobe *= 0.6f; if (q < L * lobe) px[i + j * 128] = cc * (0.78f + 0.22f * Mathf.Clamp01(Mathf.Abs(Mathf.Sin(t * 2.5f)) * 4)) + new Color(0, 0, 0, 1); } }
            for (int k = 0; k < px.Length; k++) px[k].a = Mathf.Clamp01(px[k].a); Yard.Wait(() => { var tx = new Texture2D(128, 128, TextureFormat.RGBA32, true); tx.SetPixels(px); tx.Apply(); var lm = new Material(Resources.Load<Shader>("Prop")) { mainTexture = tx, renderQueue = 2450 }; lm.SetFloat("_Cut", 0.45f); lm.EnableKeyword("CUTOUT"); lm.SetFloat("_Cull", 0); lm.SetFloat("_Gloss", 0.3f); lm.SetFloat("_Leaf", 0.55f); leafM = lm; }); } yield return 0; leaves.Tiles("Leaves", leafM, root, Own); yield return 0; BarkDone(); yield return 0; Decked();
    }

    public class Post
    {
        public City.Signal s; public Vector2 d, at; public int now = -1, turn = -1, sec = -1; public GameObject[] on = new GameObject[3], arrow; public MeshFilter tens, ones; public MeshRenderer tr, or; public GameObject[] walk; int foot = -1;
        public void Show(float t)
        {
            int st = s.State(d, t); if (st != now) { now = st; for (int k = 0; k < 3; k++) on[k].SetActive(k == st); tr.sharedMaterial = or.sharedMaterial = Lens(st == 2 ? 2 : 0); }
            if (arrow != null) { int a = s.State(d, t, -90); if (a != turn) { turn = a; for (int k = 0; k < 3; k++) arrow[k].SetActive(k == a); } }
            if (walk != null) { int go = st == 0 ? s.Left(d, t) : 0, w = go > 5 ? 1 : go > 0 && Mathf.Repeat(t, 1) < 0.5f ? 2 : go > 0 ? 1 : 0; if (w != foot) { foot = w; for (int k = 0; k < walk.Length; k++) walk[k].SetActive(k % 2 == w); } }
            int n = s.Left(d, t); if (n != sec) { sec = n; tr.enabled = n > 9; or.enabled = n > 0; if (n > 0) { tens.sharedMesh = Digit(n / 10 % 10); ones.sharedMesh = Digit(n % 10); } }
        }
    }
    public readonly List<Post> signals = new List<Post>();
    static readonly string[] LensHex = { "FF2A1E", "FFB01E", "1EE69A" }; static Material Lens(int k) => Models.Mat(LensHex[k], 0.2f, 3.2f);
    /// 倒计时的数字，七段灯条拼的，十个数字共用
    static readonly Mesh[] digits = new Mesh[10];
    static Mesh Digit(int n)
    {
        if (digits[n]) return digits[n]; int on = new[] { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F }[n]; var s = new Shape(); var m = Lens(0); const float X = 0.075f, Y = 0.15f, T = 0.032f; void Bar(int bit, float x, float y, bool flat) { if ((on >> bit & 1) != 0) s.Box(m, V(x, y, 0), flat ? V(X * 2 - T, T, 0.01f) : V(T, Y - T, 0.01f)); }
        Bar(0, 0, Y, true); Bar(1, X, Y / 2, false); Bar(2, X, -Y / 2, false); Bar(3, 0, -Y, true); Bar(4, -X, -Y / 2, false); Bar(5, -X, Y / 2, false); Bar(6, 0, 0, true); var g = s.Make("digit"); digits[n] = g.GetComponentInChildren<MeshFilter>().sharedMesh; UnityEngine.Object.Destroy(g); return digits[n];
    }
    /// 红绿灯：进路口的右手边立杆，横臂伸到车道上方
    void Signals(Road r, Material pole, Material white)
    {
        foreach (int fw in r.one ? new[] { 1 } : new[] { 1, -1 })
        {
            int n = fw > 0 ? r.b : r.a; if (r.len < 22 || c.Link(r) || !c.signals.TryGetValue(n, out var g)) continue; int m = r.p.Count - 1; var end = fw > 0 ? r.p[m] : r.p[0]; var d = (fw > 0 ? r.p[m] - r.p[m - 1] : r.p[0] - r.p[1]).normalized; var s = new Vector2(d.y, -d.x);
            var line = end - d * (g.trim + 5); float x0 = r.one ? -r.half + 0.4f : 0.2f, x1 = r.half - 0.4f; { var a = line + s * x0; var b = line + s * x1; var e = d * 0.2f; if (City.Index(line) >= 0) marks.Poly(white, U(a - e, 0.013f), U(a + e, 0.013f), U(b + e, 0.013f), U(b - e, 0.013f)); }
            var o = end - d * (g.trim + 1) + s * (r.half + 0.8f); for (int k = 0; k < 8 && c.Kerb(o) < 0.3f; k++) o += s * 0.6f - d * 0.3f; if (!c.Free(o) || c.Kerb(o) < 0.2f || signals.Any(q => (q.s == g || q.s.id == g.id) && Vector2.Dot(q.d, d) > 0.9f && (q.at - o).magnitude < 7)) continue; float reach = Mathf.Min(r.half * (r.one ? 1 : 0.6f), 5.5f); var tip = U(o - s * reach, 5.9f); solids.Add(new Vector3(o.x, o.y, 0.16f));
            Material grey = Models.Mat("8B9093", 0.45f, 0, 0.5f), black = Models.Mat("0E0F11", 0.25f); float arm = reach + (g.arrow ? 2.2f : 0.7f); props.Rod(grey, U(o), U(o, 0.35f), 0.2f, 0.16f, 10).Rod(grey, U(o, 0.35f), U(o, 6.45f), 0.13f, 0.1f, 10).Rod(grey, U(o, 6.3f), U(o - s * arm, 6.42f), 0.085f, 0.05f, 8);
            var p = new Post { s = g, d = d, at = new Vector2(tip.x, tip.z) }; var turnTo = Quaternion.LookRotation(U(d)); GameObject Put(string name, Shape h, bool show) { var q = Own(h.Make(name, root)); q.transform.SetPositionAndRotation(tip, turnTo); q.SetActive(show); return q; }
            // 局部坐标：x 向右，y 向上，司机看到的是 -z 这一面。横排从左到右红、黄、绿
            var box = new Shape(); void Case(Vector3 c, float w, float h) { box.Box(black, c + V(0, 0, 0.02f), V(w, h, 0.2f)); box.Box(grey, c + V(0, 0, 0.13f), V(w * 0.94f, h * 0.9f, 0.03f)); }
            void Disc(Shape h, Material m, Vector3 c, float rad) { var ring = new Vector3[18]; for (int k = 0; k < 18; k++) { float a = k * Mathf.PI / 9; ring[k] = c + V(Mathf.Sin(a) * rad, Mathf.Cos(a) * rad, 0); } h.Poly(m, ring); }
            void Hood(Vector3 c, float rad) { for (int k = 0; k < 8; k++) { float a = Mathf.Lerp(-105, 105, k / 8f) * Mathf.Deg2Rad, b = Mathf.Lerp(-105, 105, (k + 1) / 8f) * Mathf.Deg2Rad; Vector3 P(float q, float z) => c + V(Mathf.Sin(q) * rad, Mathf.Cos(q) * rad, z); float len = -0.2f; box.Poly(black, P(a, 0), P(b, 0), P(b, len), P(a, len)).Poly(black, P(a, len), P(b, len), P(b, 0), P(a, 0)); } }
            void Arrow(Shape h, Material m, Vector3 c, float q) { h.Poly(m, c + V(-q, 0, 0), c + V(-q * 0.15f, q * 0.75f, 0), c + V(-q * 0.15f, -q * 0.75f, 0)); h.Poly(m, c + V(-q * 0.2f, q * 0.24f, 0), c + V(q * 0.85f, q * 0.24f, 0), c + V(q * 0.85f, -q * 0.24f, 0), c + V(-q * 0.2f, -q * 0.24f, 0)); }
            string[] off = { "2A0806", "2A1D06", "062A1C" }; var shapes = new[] { new Shape(), new Shape(), new Shape() }; Case(V(0, 0, 0), 1.26f, 0.44f); Case(V(reach, -2.75f, 0), 0.36f, 1.04f); box.Box(grey, V(reach - 0.02f, -2.75f, 0.12f), V(0.1f, 0.8f, 0.1f));
            for (int k = 0; k < 3; k++) { Vector3 a = V(-0.4f + 0.4f * k, 0, -0.085f), b = V(reach, -2.75f + 0.33f - 0.33f * k, -0.085f); foreach (var (c0, rad) in new[] { (a, 0.15f), (b, 0.13f) }) { Disc(box, Models.Mat(off[k], 0.6f), c0, rad); Disc(shapes[k], Lens(k), c0 + V(0, 0, -0.006f), rad * 0.94f); Hood(c0, rad + 0.02f); } }
            Yard.Do(() => {
            for (int k = 0; k < 3; k++) p.on[k] = Put("Signal", shapes[k], false);
            if (g.arrow) { Case(V(-1.45f, 0, 0), 1.26f, 0.44f); p.arrow = new GameObject[3]; for (int k = 0; k < 3; k++) { var c0 = V(-1.85f + 0.4f * k, 0, -0.085f); var h = new Shape(); Disc(box, Models.Mat("08090A", 0.5f), c0, 0.15f); Arrow(h, Lens(k), c0 + V(0, 0, -0.006f), 0.125f); Hood(c0, 0.17f); p.arrow[k] = Put("Arrow", h, false); } }
            Case(V(0.98f, 0, 0), 0.52f, 0.44f); var plate = Put("SignalBox", box, true); (MeshFilter, MeshRenderer) Num(float x) { var q = new GameObject("Num"); q.transform.SetParent(plate.transform, false); q.transform.localPosition = V(x, 0, -0.092f); return (q.AddComponent<MeshFilter>(), q.AddComponent<MeshRenderer>()); } (p.tens, p.tr) = Num(0.98f - 0.115f); (p.ones, p.or) = Num(0.98f + 0.115f); });
            // 行人灯：斑马线两头各一个，上面红色小人站着，下面绿色小人走路；快变灯时绿人闪
            {
                var zb = end - d * (g.trim + 2.2f); var spots = new List<(Vector2 o, Vector2 f)>(); foreach (int q in new[] { 1, -1 }) { var e = zb + s * q * (r.half + 0.7f); for (int k = 0; k < 6 && c.Kerb(e) < 0.25f; k++) e += s * q * 0.3f; if (City.Index(e) >= 0 && c.Free(e) && c.Kerb(e) >= 0.2f && !solids.Any(z => (new Vector2(z.x, z.y) - e).sqrMagnitude < 0.36f)) spots.Add((e, s * q)); }
                if (spots.Count > 0)
                {
                    var body = new Shape(); body.Rod(grey, V(0, -2.35f, 0.12f), V(0, 0.32f, 0.12f), 0.05f, -1, 8).Box(black, V(0, 0, 0), V(0.3f, 0.6f, 0.14f)); var red = new Shape(); var green = new Shape();
                    void Man(Shape h, Material m, float y, bool stride) { const float z = -0.076f; Disc(h, m, V(0, y + 0.085f, z), 0.028f); void Bar(float x0, float y0, float x1, float y1, float w) { var a = V(x0, y + y0, z); var b = V(x1, y + y1, z); var u = Vector3.Cross((b - a).normalized, Vector3.forward) * w; h.Poly(m, a - u, a + u, b + u, b - u); h.Poly(m, b - u, b + u, a + u, a - u); } Bar(0, 0.05f, 0, -0.03f, 0.026f); if (stride) { Bar(0, -0.02f, 0.05f, -0.11f, 0.012f); Bar(0, -0.02f, -0.045f, -0.11f, 0.012f); Bar(0, 0.045f, 0.055f, -0.01f, 0.01f); Bar(0, 0.045f, -0.055f, -0.005f, 0.01f); } else { Bar(0.013f, -0.02f, 0.013f, -0.11f, 0.011f); Bar(-0.013f, -0.02f, -0.013f, -0.11f, 0.011f); Bar(0.035f, 0.05f, 0.04f, -0.03f, 0.009f); Bar(-0.035f, 0.05f, -0.04f, -0.03f, 0.009f); } }
                    Man(red, Lens(0), 0.14f, false); Man(green, Lens(2), -0.14f, true); foreach (var q in spots) solids.Add(new Vector3(q.o.x, q.o.y, 0.1f));
                    Yard.Do(() => { p.walk = new GameObject[spots.Count * 2]; GameObject At(Shape h, string nm, int k) { var q = Own(h.Make(nm, root)); q.transform.SetPositionAndRotation(U(spots[k].o, 2.35f), Quaternion.LookRotation(U(spots[k].f))); return q; } for (int k = 0; k < spots.Count; k++) { At(body, "WalkBox", k); p.walk[k * 2] = At(red, "WalkRed", k); p.walk[k * 2 + 1] = At(green, "WalkGreen", k); p.walk[k * 2 + 1].SetActive(false); } });
                }
            }
            signals.Add(p);
        }
    }

    /// 楼的立体细节：腰线、阳台、女儿墙、机房、航空障碍灯
    void Relief(House h, float H, bool near)
    {
        Material pale = Models.Mat("A39C90", 0.12f), dark = Models.Mat("2C2E31", 0.2f), rail = Models.Mat("C5C2BA", 0.2f), glass = Models.Mat("34454C", 0.8f), red = Models.Mat("FF2B1E", 0.3f, 7); var C = new Vector2(h.x, h.z);
        if (H > 24) { float a = Rnd(0.35f, 0.6f), t = Rnd(3, 6); void Top(float w, float d, float y, float hh, Material m) { for (int s = 0; s < 4; s++) { var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); float W = s < 2 ? d : w, D = s < 2 ? w : d; Slab(props, m, C + n * (D / 2 - 0.1f), y + hh / 2, n, W, hh, 0.2f); } } Top(h.w, h.d, H, 1.3f, pale); Top(h.w * a, h.d * a, H, t, dark); if (H > 90) { Top(h.w * 0.82f, h.d * 0.82f, H, Mathf.Min(9, H * 0.06f), pale); props.Box(red, U(C, H + t + 1.2f), Vector3.one * 0.7f); props.Rod(dark, U(C, H + t), U(C, H + t + 1), 0.08f, -1, 4); } }
        if (!near || H < 9 || H > 48) return; bool bal = !Real && H > 13 && rng.NextDouble() < 0.55, band = rng.NextDouble() < 0.6; int long0 = h.w > h.d ? 2 : 0; float cell = 3.1f;
        for (int s = 0; s < 4; s++)
        {
            var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); var al = new Vector2(-n.y, n.x); float W = s < 2 ? h.d : h.w, D = s < 2 ? h.w : h.d; var m = C + n * D / 2; if (!c.Free(m + n * 1.6f)) continue;
            if (band) for (float y = 4.35f; y < H - 1; y += cell * 2) Slab(props, pale, m + n * 0.09f, y, n, W + 0.2f, 0.18f, 0.18f);
            if (bal && s / 2 == long0 / 2 && W > 7) for (float x = -W / 2 + 2.6f; x < W / 2 - 2; x += 5.2f) for (float y = 6.25f; y < H - 2.4f; y += cell) { var o = m + al * x; Slab(props, pale, o + n * 0.6f, y - 0.05f, n, 2.7f, 0.14f, 1.2f); Slab(props, (int)(x * 7 + 99) % 3 == 0 ? glass : rail, o + n * 1.16f, y + 0.5f, n, 2.7f, 0.95f, 0.07f); if (rng.NextDouble() < 0.4) Slab(props, glass, o + n * 1.14f, y + 1.65f, n, 2.7f, 1.4f, 0.05f); }
        }
    }

    void Tree(Vector2 o, Material trunk, Walls leaves)
    {
        // 法国梧桐：斑驳的树干，三四根大枝，叶子一簇簇
        solids.Add(new Vector3(o.x, o.y, 0.24f)); float h = Rnd(3.0f, 3.8f); Bark(U(o), U(o, h), 0.21f, 0.15f); props.Box(Models.Mat("3E3B37", 0.1f), U(o, 0.02f), V(1.2f, 0.06f, 1.2f)); int n = rng.Next(3, 5); float a0 = Rnd(0, 6.28f);
        for (int k = 0; k < n; k++)
        {
            float a = a0 + k * 6.28f / n + Rnd(-0.3f, 0.3f); var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var e = U(o, h) + d * Rnd(1.2f, 1.9f) + Vector3.up * Rnd(1.6f, 2.8f); Bark(U(o, h - 0.15f), e, 0.11f, 0.035f); for (int j = 0; j < 3; j++) { var m0 = Vector3.Lerp(U(o, h), e, Rnd(0.4f, 0.9f)); Bark(m0, m0 + V(Rnd(-1, 1), Rnd(0.3f, 1.1f), Rnd(-1, 1)), 0.035f, 0.012f); }
            leaves.Room(256, 512); for (int j = 0; j < 26; j++) { var q = Vector3.Lerp(U(o, h + 0.9f), e, Rnd(0.35f, 1.25f)) + V(Rnd(-1.1f, 1.1f), Rnd(-0.5f, 1.2f), Rnd(-1.1f, 1.1f)); var nor = V(Rnd(-1, 1), Rnd(-0.2f, 0.9f), Rnd(-1, 1)).normalized; var r = Vector3.Cross(Vector3.up, nor).normalized; var up = Vector3.Cross(nor, r); float s = Rnd(0.5f, 0.8f); nor = Vector3.Slerp(nor, (q - U(o, h + 1.2f)).normalized, 0.6f); int b = leaves.v.Count; for (int i = 0; i < 4; i++) { float x = i == 1 || i == 2 ? 1 : -1, y = i > 1 ? 1 : -1; leaves.v.Add(q + r * x * s + up * y * s); leaves.n.Add(nor); leaves.uv.Add(new Vector2((x + 1) / 2, (y + 1) / 2)); leaves.col.Add(Color.white); } leaves.t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
        }
    }

    /// 隧道：敞口的引道、洞门、瓷砖墙、顶上两条灯带
    readonly Walls floor = new Walls(); readonly List<Vector3> hole = new List<Vector3>();
    Dictionary<int, List<Road>> mates; Dictionary<int, List<Road>> Mates { get { if (mates != null) return mates; var m = new Dictionary<int, List<Road>>(); foreach (var r in c.decks) if (r.p.Count > 1) foreach (int e in new[] { 0, r.p.Count - 1 }) if (r.y[e] < -0.5f) { int k = e == 0 ? r.a : r.b; if (!m.TryGetValue(k, out var l)) m[k] = l = new List<Road>(); l.Add(r); } return mates = m; } }
    /// 从路口 k 沿着这条路往外走的方向
    static Vector2 Away(Road r, int k) { int m = r.p.Count - 1; return (r.a == k ? r.p[1] - r.p[0] : r.p[m - 1] - r.p[m]).normalized; }
    /// 三条以上隧道碰头：相邻两条张开超过半圈的一侧是个缺角，补上墙、顶和地面
    void Corners()
    {
        Material tile = Models.Mat("B9C2BE", 0.55f, 0.20f), base0 = Models.Mat("2F5F66", 0.5f, 0.18f), roof = Models.Mat("35383A", 0.1f, 0.10f);
        foreach (var kv in Mates)
        {
            var l = kv.Value; if (l.Count < 3) continue; int k = kv.Key; var r0 = l[0]; int e0 = r0.a == k ? 0 : r0.p.Count - 1; var n = r0.p[e0]; float y = r0.y[e0]; if (y > -5.2f || n.x < -520 || n.x > 540 || n.y < -540 || n.y > 580) continue; float top = y + Mathf.Clamp(-y - 0.12f, 2.1f, 4.7f);
            var a = l.Select(r => (r, d: Away(r, k))).OrderBy(q => Mathf.Atan2(q.d.y, q.d.x)).ToList();
            for (int i = 0; i < a.Count; i++)
            {
                var (ra, da) = a[i]; var (rb, db) = a[(i + 1) % a.Count]; float th = Mathf.Repeat(Mathf.Atan2(db.y, db.x) - Mathf.Atan2(da.y, da.x), Mathf.PI * 2); if (th < Mathf.PI + 0.01f) continue;
                Vector2 p = n + new Vector2(-da.y, da.x) * ra.half, q = n + new Vector2(db.y, -db.x) * rb.half; if ((p - q).magnitude < 0.02f) continue; void Two(Material m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) => props.Poly(m, p0, p1, p2, p3).Poly(m, p3, p2, p1, p0);
                props.Poly(roof, U(n, top), U(p, top), U(q, top)).Poly(roof, U(q, top), U(p, top), U(n, top)); foreach (var tri in new[] { (n, q, p) }) { int b = floor.v.Count; foreach (var z in new[] { tri.Item1, tri.Item2, tri.Item3 }) { floor.v.Add(U(z, y + 0.01f)); floor.n.Add(Vector3.up); floor.uv.Add(z * 0.21f); floor.col.Add(Color.white); } bool up = Vector3.Cross(U(q) - U(n), U(p) - U(n)).y > 0; floor.t.Add(b); floor.t.Add(up ? b + 1 : b + 2); floor.t.Add(up ? b + 2 : b + 1); }
                if (c.Deck((p + q) / 2 + ((p + q) / 2 - n).normalized * 0.15f, y, 1.6f, out _, null)) continue; Two(base0, U(p, y), U(q, y), U(q, y + 0.9f), U(p, y + 0.9f)); Two(tile, U(p, y + 0.9f), U(q, y + 0.9f), U(q, top), U(p, top));
            }
        }
    }
    void Tunnel(Road r)
    {
        Material tile = Models.Mat("B9C2BE", 0.55f, 0.20f), base0 = Models.Mat("2F5F66", 0.5f, 0.18f), con = Models.Mat("7C7F80", 0.15f), roof = Models.Mat("35383A", 0.1f, 0.10f), lamp = Models.Mat("FFF1D6", 0.2f, 5), white = Models.Mat("C4C4BC", 0.25f, 0.40f), green = Models.Mat("20C070", 0.3f, 3), sign = Models.Mat("12402E", 0.4f, 0.5f); const float H = 4.7f; float t = 0, exit = 20;
        bool In(Vector2 p) => p.x > -520 && p.x < 540 && p.y > -540 && p.y < 580; bool Shut(int i) => r.lid[i]; float Up(float y) => y + Mathf.Clamp(-y - 0.12f, 2.1f, H);
        for (int i = 1; i < r.p.Count; i++)
        {
            Vector2 a = r.p[i - 1], b = r.p[i], d = b - a; float L = d.magnitude; if (L < 0.05f) continue; d /= L; if (!In((a + b) / 2)) { t += L; exit = Mathf.Max(exit, t); continue; }
            Vector2 Cut(int k) { var e = k > 0 ? (r.p[k] - r.p[k - 1]).normalized : Vector2.zero; if (k < r.p.Count - 1) e += (r.p[k + 1] - r.p[k]).normalized; if (e.sqrMagnitude < 0.01f) e = d; e.Normalize(); return new Vector2(e.y, -e.x); }
            // 和下一段路相接的地方：两段共用一条横切线，宽度也取一样，拐弯外侧才不会张开一条缝
            Vector2 End(int k, Vector2 cut) { if (k > 0 && k < r.p.Count - 1) return cut; int nd = k == 0 ? r.a : r.b; if (!Mates.TryGetValue(nd, out var l) || l.Count != 2) return cut; var o = l[0] == r ? l[1] : l[0]; if (o == r) return cut; var e = Away(r, nd) - Away(o, nd); if (e.magnitude < 1.2f) return cut; e.Normalize(); if (k > 0) e = -e; return new Vector2(e.y, -e.x) * (Mathf.Max(r.half, o.half) / r.half); }
            Vector2 sa = End(i - 1, Cut(i - 1)), sb = End(i, Cut(i)), side = new Vector2(d.y, -d.x); float ya = r.y[i - 1], yb = r.y[i], w = r.half, mid = (ya + yb) / 2; bool shut = Shut(i); Vector3 A(float o, float y) => U(a + sa * o, y); Vector3 B(float o, float y) => U(b + sb * o, y);
            { int k = floor.v.Count; foreach (var p in new[] { A(-w, ya + 0.02f), B(-w, yb + 0.02f), B(w, yb + 0.02f), A(w, ya + 0.02f) }) { floor.v.Add(p); floor.n.Add(Vector3.up); floor.uv.Add(new Vector2(p.x, p.z) * 0.21f); floor.col.Add(Color.white); } floor.t.Add(k); floor.t.Add(k + 1); floor.t.Add(k + 2); floor.t.Add(k); floor.t.Add(k + 2); floor.t.Add(k + 3); }
            void Two(Material m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) => props.Poly(m, p0, p1, p2, p3).Poly(m, p3, p2, p1, p0);
            // 墙、标线、灯带按 1.5 米一小段判断，只在真的和别的隧道相通的地方断开；连着的段合成一块画
            int cuts = Mathf.Max(1, Mathf.CeilToInt(L / 1.5f)); void Runs(System.Func<float, bool> ok, System.Action<float, float> draw) { int from = -1; for (int z = 0; z <= cuts; z++) { bool y = z < cuts && ok((z + 0.5f) / cuts); if (y && from < 0) from = z; if (!y && from >= 0) { draw(from / (float)cuts, z / (float)cuts); from = -1; } } }
            Vector3 Q3(float o, float y0, float y1, float f) => Vector3.Lerp(A(o, y0), B(o, y1), f); Vector2 At(float o, float f) { var v = Q3(o, 0, 0, f); return new Vector2(v.x, v.z); } float Yf(float f) => Mathf.Lerp(ya, yb, f);
            // 墙外再垫一圈深色的顶和底，岔口的尖角不会漏出地面上的街道
            if (shut && Mathf.Max(ya, yb) < -6.5f) foreach (int q in new[] { -1, 1 }) { float o0 = q * w, o1 = q * (w + 3.5f);
                // 旁边是另一条不一样高的隧道时不垫，免得从人家的路面或顶上冒出来
                bool clash(float f, bool top) { foreach (float o in new[] { w + 0.3f, w + 1.8f, w + 3.4f }) if (c.Deck(At(q * o, f), Yf(f) + (top ? 2.4f : -2.4f), 2.3f, out _, r)) return true; return false; }
                Runs(f => !clash(f, true), (f, g) => Two(roof, Q3(o0, Up(ya) + 0.05f, Up(yb) + 0.05f, f), Q3(o0, Up(ya) + 0.05f, Up(yb) + 0.05f, g), Q3(o1, Up(ya) + 0.05f, Up(yb) + 0.05f, g), Q3(o1, Up(ya) + 0.05f, Up(yb) + 0.05f, f))); Runs(f => !clash(f, false), (f, g) => Two(roof, Q3(o0, ya - 0.2f, yb - 0.2f, f), Q3(o0, ya - 0.2f, yb - 0.2f, g), Q3(o1, ya - 0.2f, yb - 0.2f, g), Q3(o1, ya - 0.2f, yb - 0.2f, f))); }
            // 最外面再立一圈深色背板，万一还有缝，看到的也是暗的，不是外面的天和楼
            if (shut) foreach (int q in new[] { -1, 1 }) { float o1 = q * (w + 3.5f); Runs(f => !c.Deck(At(o1, f), Yf(f), 4.7f, out _, r) && !c.Deck(At(q * (w + 1.8f), f), Yf(f), 4.7f, out _, r), (f, g) => Two(roof, Q3(o1, ya - 0.2f, yb - 0.2f, f), Q3(o1, ya - 0.2f, yb - 0.2f, g), Q3(o1, Up(ya) + 0.05f, Up(yb) + 0.05f, g), Q3(o1, Up(ya) + 0.05f, Up(yb) + 0.05f, f))); }
            if (!shut) { hole.Add(A(-w, 0)); hole.Add(B(-w, 0)); hole.Add(B(w, 0)); hole.Add(A(w, 0)); }
            else { Two(roof, A(-w, Up(ya)), B(-w, Up(yb)), B(w, Up(yb)), A(w, Up(ya))); foreach (int q in new[] { -1, 1 }) { float o = q * w * 0.45f; Runs(f => c.Mine(r, At(o, f), Yf(f)), (f, g) => Two(lamp, Q3(o - 0.09f, Up(ya) - 0.04f, Up(yb) - 0.04f, f), Q3(o - 0.09f, Up(ya) - 0.04f, Up(yb) - 0.04f, g), Q3(o + 0.09f, Up(ya) - 0.04f, Up(yb) - 0.04f, g), Q3(o + 0.09f, Up(ya) - 0.04f, Up(yb) - 0.04f, f))); } }
            foreach (int q in new[] { -1, 1 })
            {
                bool open(float f) => !c.Deck(At(q * (w + 0.1f), f), Yf(f), 1.6f, out _, r);
                Runs(open, (f, g) =>
                {
                    float ta = shut ? Up(ya) : 0.95f, tb = shut ? Up(yb) : 0.95f; float o9 = q * w, t0 = Mathf.Max(ta, ya + 0.9f), t1 = Mathf.Max(tb, yb + 0.9f); Two(base0, Q3(o9, ya, yb, f), Q3(o9, ya, yb, g), Q3(o9, ya + 0.9f, yb + 0.9f, g), Q3(o9, ya + 0.9f, yb + 0.9f, f)); if (ta > ya + 0.9f) Two(shut ? tile : con, Q3(o9, ya + 0.9f, yb + 0.9f, f), Q3(o9, ya + 0.9f, yb + 0.9f, g), Q3(o9, t0, t1, g), Q3(o9, t0, t1, f));
                    if (!shut) { float o = q * (w + 0.25f); Two(con, Q3(o, 0, 0, f), Q3(o, 0, 0, g), Q3(o, 0.95f, 0.95f, g), Q3(o, 0.95f, 0.95f, f)); Two(con, Q3(q * w, 0.95f, 0.95f, f), Q3(q * w, 0.95f, 0.95f, g), Q3(o, 0.95f, 0.95f, g), Q3(o, 0.95f, 0.95f, f)); }
                    if (shut && t >= exit && open(0.5f)) { if (q == 1) exit = t + 60; var m = (a + b) / 2 + side * q * (w - 0.04f); Slab(props, sign, m, mid + 2.3f, -side * q, 0.9f, 0.34f, 0.05f); Slab(props, green, m - side * q * 0.03f, mid + 2.3f, -side * q, 0.5f, 0.08f, 0.04f); }
                });
                { float o = q * (w - 0.45f); Runs(f => !c.Deck(At(o, f), Yf(f), 1.6f, out _, r), (f, g) => marks.Poly(white, Q3(o - 0.07f, ya + 0.04f, yb + 0.04f, f), Q3(o - 0.07f, ya + 0.04f, yb + 0.04f, g), Q3(o + 0.07f, ya + 0.04f, yb + 0.04f, g), Q3(o + 0.07f, ya + 0.04f, yb + 0.04f, f))); }
            }
            for (int k = 1; k < r.lanes * (r.one ? 1 : 2); k++) { float o = -w + 0.25f + k * 3.4f; bool center = !r.one && k == r.lanes; for (float z = Mathf.Floor(t / 15) * 15; z < t + L; z += 15) { float u = Mathf.Max(z, t), v = Mathf.Min(center ? z + 15 : z + 6, t + L); if (v <= u) continue; Vector3 X(float f, float e) => Vector3.Lerp(A(o + e, ya + 0.04f), B(o + e, yb + 0.04f), f); float f0 = (u - t) / L, f1 = (v - t) / L; if (!c.Mine(r, At(o, (f0 + f1) / 2), Yf((f0 + f1) / 2))) continue; marks.Poly(white, X(f0, -0.075f), X(f1, -0.075f), X(f1, 0.075f), X(f0, 0.075f)); } }
            // 洞门：敞口和盖板交界的地方竖一面墙，上沿一条蓝绿灯
            foreach (int e in new[] { i - 1, i + 1 }) { if (!shut || e < 1 || e >= r.p.Count || Shut(e)) continue; bool head = e < i; float y0 = Up(head ? ya : yb); Vector3 Q(float o, float y) => head ? A(o, y) : B(o, y); Two(con, Q(-w - 0.3f, y0), Q(w + 0.3f, y0), Q(w + 0.3f, 1.3f), Q(-w - 0.3f, 1.3f)); props.Rod(Models.Mat("30E0C8", 0.3f, 5), Q(-w, y0 + 0.12f), Q(w, y0 + 0.12f), 0.05f, -1, 5); }
            t += L;
        }
    }

    /// 高架：桥面、护栏、车道线、墩子、路灯，都跟着真实路线和高度走
    readonly Walls deck = new Walls();
    void Viaduct(Road r)
    {
        if (r.y == null) return; if (r.y.Min() < 0) { Tunnel(r); return; } Material con = Models.Mat("6B6E72", 0.15f), rail = Models.Mat("85888A", 0.2f, 0.16f), blue = Models.Mat("2F7BFF", 0.2f, 3.5f), pole = Models.Mat("3B4046", 0.45f), lamp = Models.Mat("FFE2B0", 0.2f, 6), white = Models.Mat("C4C4BC", 0.25f, 0.30f);
        float t = 0, light = 14, pier = 10; int q0 = 1; bool In(Vector2 p) => p.x > -520 && p.x < 540 && p.y > -540 && p.y < 580;
        for (int i = 1; i < r.p.Count; i++)
        {
            Vector2 a = r.p[i - 1], b = r.p[i], d = b - a; float L = d.magnitude; if (L < 0.05f) continue; d /= L; if (!In((a + b) / 2)) { t += L; light = Mathf.Max(light, t); pier = Mathf.Max(pier, t); continue; }
            // 拐弯处两段共用同一条横切线，桥面才不会裂开
            Vector2 Cut(int k) { var e = k > 0 ? (r.p[k] - r.p[k - 1]).normalized : Vector2.zero; if (k < r.p.Count - 1) e += (r.p[k + 1] - r.p[k]).normalized; if (e.sqrMagnitude < 0.01f) e = d; e.Normalize(); return new Vector2(e.y, -e.x); }
            Vector2 sa = Cut(i - 1), sb = Cut(i); float ya = r.y[i - 1] + 0.02f, yb = r.y[i] + 0.02f, w = r.half; float fa = 0, fb = 1; Vector3 A(float o, float y) => fa == 0 ? U(a + sa * o, ya + y) : Vector3.Lerp(U(a + sa * o, ya + y), U(b + sb * o, yb + y), fa); Vector3 B(float o, float y) => fb == 1 ? U(b + sb * o, yb + y) : Vector3.Lerp(U(a + sa * o, ya + y), U(b + sb * o, yb + y), fb);
            { int k = deck.v.Count; foreach (var p in new[] { A(-w, 0), B(-w, 0), B(w, 0), A(w, 0) }) { deck.v.Add(p); deck.n.Add(Vector3.up); deck.uv.Add(new Vector2(p.x, p.z) * 0.21f); deck.col.Add(Color.white); } deck.t.Add(k); deck.t.Add(k + 1); deck.t.Add(k + 2); deck.t.Add(k); deck.t.Add(k + 2); deck.t.Add(k + 3); }
            float mid = (ya + yb) / 2; if (mid > 1.2f) props.Poly(con, A(w * 0.46f, -1.75f), B(w * 0.46f, -1.75f), B(-w * 0.46f, -1.75f), A(-w * 0.46f, -1.75f)); bool city = r.cls < 2 && mid > 4; var mp = (a + b) / 2 + c.org; bool wallOn = city && Fr(Mathf.Sin(Mathf.Floor(mp.x / 90) * 12.9f + Mathf.Floor(mp.y / 90) * 78.2f) * 4375.5f) < 0.45f;
            foreach (int q in new[] { -1, 1 })
            {
                void Face(Material m, float o1, float y1, float o2, float y2) { Vector3 p0 = A(o1 * q, y1), p1 = B(o1 * q, y1), p2 = B(o2 * q, y2), p3 = A(o2 * q, y2); props.Poly(m, p0, p1, p2, p3).Poly(m, p3, p2, p1, p0); }
                Face(con, w, -0.32f, w, 0); if (mid > 1.2f) { Face(con, w, -0.32f, w * 0.60f, -0.62f); Face(con, w * 0.60f, -0.62f, w * 0.46f, -1.75f); } else Face(con, w, -1.3f, w, -0.32f); // 汇入口：两条桥之间的窄缝补上路面
                if (mid > 0.5f) { var runs = c.Fence(r, i, q); float from = 0; for (int z = 0; z <= runs.Count; z++) { float till = z < runs.Count ? runs[z].x : 1; if (till > from + 0.001f) { fa = from; fb = till; int k = deck.v.Count; float e0 = (w - 0.05f) * q, e1 = (w + 1.2f) * q; foreach (var p in new[] { A(e0, -0.012f), B(e0, -0.012f), B(e1, -0.012f), A(e1, -0.012f) }) { deck.v.Add(p); deck.n.Add(Vector3.up); deck.uv.Add(new Vector2(p.x, p.z) * 0.21f); deck.col.Add(Color.white); } foreach (int t3 in q > 0 ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }) deck.t.Add(k + t3); } if (z < runs.Count) from = runs[z].y; } fa = 0; fb = 1; }
                // 隔音屏只立在最外侧，两条桥中间不要
                bool wallQ = wallOn; if (wallQ) foreach (float far in new[] { 2f, 6, 11 }) wallQ &= !c.Deck((a + b) / 2 + new Vector2(d.y, -d.x) * q * (w + far), mid, 5, out _, r);
                foreach (var run in c.Fence(r, i, q)) { fa = run.x; fb = run.y; Face(rail, w, 0, w, 0.95f); Face(rail, w - 0.24f, 0, w - 0.2f, 0.95f); Face(rail, w - 0.2f, 0.95f, w, 0.95f); if (r.cls < 2) Face(blue, w + 0.02f, -0.26f, w + 0.02f, -0.18f);
                    var steelM = Models.Mat("9AA0A3", 0.5f, 0, 0.5f); if (!wallQ) { props.Rod(steelM, A((w - 0.1f) * q, 1.22f), B((w - 0.1f) * q, 1.22f), 0.045f, -1, 5); if (Mathf.Floor(t / 4) != Mathf.Floor((t + L) / 4)) props.Rod(steelM, B((w - 0.1f) * q, 0.95f), B((w - 0.1f) * q, 1.22f), 0.035f, -1, 4); }
                    if (city && !wallQ) { var hedge = Models.Mat("3C5A2C", 0.05f); Face(Models.Mat("6E6F6B", 0.1f), w + 0.03f, 0.42f, w + 0.34f, 0.42f); Face(Models.Mat("6E6F6B", 0.1f), w + 0.34f, 0.42f, w + 0.34f, 0.72f); Face(hedge, w + 0.36f, 0.66f, w + 0.22f, 1.04f); Face(hedge, w + 0.22f, 1.04f, w + 0.02f, 0.98f); }
                    if (wallQ) { Material panel = Models.Mat("8FA6AA", 0.35f), low = Models.Mat("6F8488", 0.25f); Face(low, w - 0.1f, 0.95f, w - 0.1f, 1.75f); Face(panel, w - 0.1f, 1.75f, w - 0.1f, 2.9f); Face(panel, w - 0.1f, 2.9f, w - 0.65f, 3.45f); int np = Mathf.Max(1, Mathf.RoundToInt(L * (fb - fa) / 2.5f)); for (int z = 0; z < np; z++) { float f = (z + 0.5f) / np; Vector3 X(float o, float y) => Vector3.Lerp(A(o * q, y), B(o * q, y), f); props.Rod(steelM, X(w - 0.16f, 0.95f), X(w - 0.16f, 2.9f), 0.06f, -1, 4).Rod(steelM, X(w - 0.16f, 2.9f), X(w - 0.7f, 3.45f), 0.06f, -1, 4); } } }
                fa = 0; fb = 1; void Line(float o1, float o2) => marks.Poly(white, A(o1, 0.02f), B(o1, 0.02f), B(o2, 0.02f), A(o2, 0.02f)); if (mid > 0.1f) { float o = q * (w - 0.5f); void Piece(float u, float v) { if (v - u < 0.001f) return; fa = u; fb = v; Line(o - 0.07f, o + 0.07f); fa = 0; fb = 1; } if (mid <= 0.5f) Piece(0, 1); else { var runs = c.Fence(r, i, q); foreach (var run in runs) Piece(run.x, run.y); int np = Mathf.Max(1, Mathf.CeilToInt(L / 2)); for (int z = 0; z < np; z++) { float f = (z + 0.5f) / np; if (Mathf.Repeat(t + f * L, 6) > 2.4f) continue; bool fenced = false; foreach (var run in runs) fenced |= f > run.x && f < run.y; var m2 = (a + d * (f * L)) + new Vector2(d.y, -d.x) * o; if (!fenced && c.Mine(r, m2, mid) && c.Mine(r, m2 + new Vector2(d.y, -d.x) * q * 1.2f, mid)) Piece(z / (float)np, (z + 1f) / np); } } }
            }
            // 车道虚线：高架上 6 米实 9 米空
            if (mid > 0.1f || c.Kerb((a + b) / 2, false) > 0.3f) for (int k = 1; k < r.lanes * (r.one ? 1 : 2); k++) { float o = -w + 0.5f + k * 3.4f - 0.25f; bool center = !r.one && k == r.lanes; for (float z = Mathf.Floor(t / 15) * 15; z < t + L; z += 15) { float u = Mathf.Max(z, t), v = Mathf.Min(center ? z + 15 : z + 6, t + L); if (v <= u) continue; if (mid > 0.5f) { var m3 = a + d * ((u + v) / 2 - t) + new Vector2(d.y, -d.x) * o; if (!c.Mine(r, m3, mid)) continue; } float f0 = (u - t) / L, f1 = (v - t) / L; Vector3 X(float f, float e) => Vector3.Lerp(A(o + e, 0.02f), B(o + e, 0.02f), f); marks.Poly(white, X(f0, -0.1f), X(f1, -0.1f), X(f1, 0.1f), X(f0, 0.1f)); }
            if (r.cls < 2 && r.one && mid > 2 && L > 0.5f && Mathf.Floor((t + 60) / 180) != Mathf.Floor((t + 60 + L) / 180)) for (int ln = 0; ln < r.lanes; ln++) Paint(ln == 0 ? "80" : "60", U(b + new Vector2(d.y, -d.x) * ((ln + 0.5f) * 3.4f - r.lanes * 1.7f), yb + 0.03f), d, 1.5f, new Color(0.75f, 0.75f, 0.72f), Quaternion.LookRotation(Vector3.down, U(d))); }
            if (Mathf.Floor(t / 26) != Mathf.Floor((t + L) / 26) && mid > 2 && c.Mine(r, b + new Vector2(d.y, -d.x) * (w - 0.5f), mid) && c.Mine(r, b - new Vector2(d.y, -d.x) * (w - 0.5f), mid)) { var jm = Models.Mat("17181A", 0.4f); marks.Poly(jm, B(-w + 0.3f, 0.015f), B(-w + 0.3f, 0.015f) + U(d) * 0.22f, B(w - 0.3f, 0.015f) + U(d) * 0.22f, B(w - 0.3f, 0.015f)); }
            if (mid > 3.8f && t >= pier) { var m = (a + b) / 2; int k = City.Index(m); if (k >= 0 && c.cell[k] != 3 && !c.InWater(m) && c.Wall(m, 2) > 1.2f && !c.Roof(m, w * 0.62f, mid - 1)) { pier = t + 26; var s = new Vector2(d.y, -d.x); Pier(m, s, mid - 1.75f, w); foreach (int z in w > 7.5f ? new[] { -1, 1 } : new[] { 0 }) { var o = m + s * z * w * 0.36f; solids.Add(new Vector3(o.x, o.y, 1.1f)); c.Block(o, 1.2f); } } }
            if (city && L > 0.5f && Mathf.Floor((t + 130) / 330) != Mathf.Floor((t + 130 + L) / 330)) Gantry(b, d, yb, w, Mathf.FloorToInt(t / 330) + r.a);
            if (mid > 2 && t >= light) { light = t + 32; q0 = -q0; var s = new Vector2(d.y, -d.x) * q0; var o = (a + b) / 2 + s * (w - 0.1f); if (c.Fence(r, i, q0).Exists(z => z.x < 0.5f && z.y > 0.5f)) { lamps.Add(LampPost(o, -s.normalized, mid + 0.9f, true, false)); High(o - s.normalized * 2.6f, 19); } }
            t += L;
        }
        // 跨江大桥：岸边立一对桥塔，斜拉索扇形拉住桥面（造型是自己设计的）
        if (r.y.Max() > 38) for (int i = 1; i < r.p.Count; i++)
        {
            if (r.y[i] < 36 || !In(r.p[i]) || c.InWater(r.p[i]) == c.InWater(r.p[i - 1])) continue; var m = r.p[i]; float y = r.y[i], w = r.half + 0.9f, top = y + 62; var d = (r.p[i] - r.p[i - 1]).normalized; var s = new Vector2(d.y, -d.x); var steel = Models.Mat("A9B0B4", 0.35f, 0.22f); var glow = Models.Mat("FF9A5A", 0.2f, 2.5f);
            foreach (int q in new[] { -1, 1 })
            {
                props.Rod(steel, U(m + s * q * (w + 3)), U(m + s * q * w, y + 6), 2.0f, 1.6f, 8).Rod(steel, U(m + s * q * w, y + 6), U(m + s * q * 1.2f, top), 1.6f, 0.9f, 8).Rod(glow, U(m + s * q * (w + 0.4f), y + 8), U(m + s * q * 2.2f, top - 2), 0.14f, -1, 4);
                foreach (int way in new[] { -1, 1 }) for (int k = 1; k <= 9; k++) { float want = k * 15, run = 0; int j = i; while (j + way >= 0 && j + way < r.p.Count && run < want) { run += (r.p[j + way] - r.p[j]).magnitude; j += way; } if (run < want) break; var from = r.p[j - way]; float L = (r.p[j] - from).magnitude, f = L < 0.01f ? 1 : 1 - (run - want) / L; props.Rod(steel, U(m + s * q * 1.5f, top - 3 - (9 - k) * 3.2f), U(Vector2.Lerp(from, r.p[j], f) + s * q * (r.half - 0.1f), Mathf.Lerp(r.y[j - way], r.y[j], f) + 0.9f), 0.09f, -1, 4); }
            }
            props.Rod(steel, U(m - s * w, y - 2.2f), U(m + s * w, y - 2.2f), 1.1f, -1, 6);
        }
        if (r.cls < 2) for (float z = 0; z < r.len; z += 24) { float u = z; for (int i = 1; i < r.p.Count; i++) { float L = (r.p[i] - r.p[i - 1]).magnitude; if (u <= L) { Glow(Vector2.Lerp(r.p[i - 1], r.p[i], u / Mathf.Max(L, 0.1f)), new Color(0.2f, 0.45f, 1), 0.3f, 18); break; } u -= L; } }
    }
    void Decked()
    {
        Corners();
        if (floor.v.Count > 0) Yard.Do(() => { if (!floorM) { var f = new Material(Resources.Load<Shader>("Prop")) { mainTexture = Tex("asphalt_02_diff_1k"), color = new Color(0.62f, 0.62f, 0.64f) }; f.SetTexture("_BumpMap", Tex("asphalt_02_nor_gl_1k")); f.SetFloat("_Gloss", 0.3f); f.SetFloat("_Lit", 0.75f); floorM = f; } Own(floor.Make("Tunnels", floorM, root)).layer = 4; });
        if (hole.Count > 0) Yard.Do(() => { var g = new GameObject("Holes") { layer = 4 }; g.transform.SetParent(root, false); var m0 = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m0.SetVertices(hole); m0.SetTriangles(Enumerable.Range(0, hole.Count / 4).SelectMany(k => new[] { 4 * k, 4 * k + 1, 4 * k + 2, 4 * k, 4 * k + 2, 4 * k + 3 }).ToArray(), 0); g.AddComponent<MeshFilter>().sharedMesh = m0; g.AddComponent<MeshRenderer>().sharedMaterial = holeM ? holeM : holeM = new Material(Resources.Load<Shader>("Hole")); Own(g); });
        if (deck.v.Count == 0) return; Yard.Do(() => { if (!deckM0) { var m = new Material(Resources.Load<Shader>("Prop")) { mainTexture = Tex("asphalt_02_diff_1k") }; m.SetTexture("_BumpMap", Tex("asphalt_02_nor_gl_1k")); m.SetFloat("_Gloss", 0.32f); m.SetFloat("_Lit", 0.34f); m.color = new Color(0.62f, 0.62f, 0.64f); deckM0 = m; } Own(deck.Make("Decks", deckM0, root)).layer = 4; });
    }

    // ───── 店铺和招牌 ─────
    static readonly (string bg, string fg, float glow, string lamp)[] Look = { ("8E1512", "FFD24A", 0.8f, "FF8A4A"), ("F1EDE2", "C4160F", 1.3f, "FFE9C8"), ("15171C", "5FF0E4", 0.0f, "7FE8E0"), ("12603A", "FFF6DA", 0.8f, "C8F5C0"), ("C96A12", "FFFFFF", 1.0f, "FFB45A"), ("1B3F8F", "FFFFFF", 0.9f, "A9C8FF") };
    /// 店里摆什么：0 百货货架 1 饭店 2 水果 3 办事的店（墙上贴海报）4 挂衣服
    static int Goods(Shop s) => s.food ? 1 : s.name.Contains("水果") ? 2 : new[] { "理发", "打印", "彩票", "足浴", "中介", "维修", "车行" }.Any(s.name.Contains) ? 3 : new[] { "裁缝", "洗衣" }.Any(s.name.Contains) ? 4 : 0;
    IEnumerable<int> Shops()
    {
        var w = new Walls(); Material shut = Models.Mat("7D8286", 0.4f, 0, 0.3f), shut2 = Models.Mat("5F6468", 0.4f, 0, 0.3f), frame = Models.Mat("2B2D30", 0.4f), stool = Models.Mat("C22A22", 0.45f), stool2 = Models.Mat("2A62B8", 0.45f), carton = Models.Mat("A67C4A", 0.1f), warm = Models.Mat("FFDFA8", 0.2f, 5); string all = ""; foreach (var s in c.shops) all += s.name; { string need = all + "快达出租里坊乐春号0123456789住宿理发面地铁下道站路落脚上海慢来江鸥汽车安静公交专用出口米直行保持距减速靠右驶前汇入深夜馆为你留灯早点回家外滩人民广场陆嘴寺徐汇五角虹桥川沙"; Yard.Do(() => Signs.Face.RequestCharactersInTexture(need, 64, FontStyle.Bold)); }
        foreach (var s in c.shops.OrderBy(q => (q.at - c.dealer.at).sqrMagnitude))
        {
            if (Long()) yield return 0; Seed(s.wall); if (real.Contains(s)) { Front(s); continue; }
            var look = Look[(int)(s.seed * 997) % Look.Length]; var n = U(s.n); var tint = s.food ? new Color(1, 0.80f, 0.55f) : Color.Lerp(new Color(1, 0.92f, 0.78f), new Color(0.80f, 0.92f, 1), s.seed); var al = new Vector2(-s.n.y, s.n.x);
            Slab(props, frame, s.wall + s.n * 0.05f, 1.5f, s.n, s.width + 0.2f, 3.0f, 0.12f);
            if (!s.open) { for (float y = 0.12f; y < 2.8f; y += 0.18f) Slab(props, ((int)(y / 0.18f) & 1) == 0 ? shut : shut2, s.wall + s.n * 0.13f, y, s.n, s.width - 0.1f, 0.17f, 0.05f); }
            else { w.Quad(U(s.wall + s.n * 0.14f, 0.08f), n, s.width - 0.1f, 0, 2.85f, new Color(tint.r, tint.g, tint.b, (s.width - 0.1f) / 12 + 2 * Goods(s)), 0); Glow(s.wall + s.n * 1.8f, tint, s.food ? 1.15f : 0.85f, 7.5f); }
            // 灯箱
            float hgt = 0.95f, y0 = 3.52f; bool on = s.open || s.seed < 0.35f; bool pale = look.bg.StartsWith("F"); var bg = Models.Mat(look.bg, 0.4f, on ? look.glow * (pale ? 0.14f : 0.40f) : 0.02f); float ink = pale ? 0.85f : 1.7f; Slab(props, bg, s.wall + s.n * 0.24f, y0, s.n, s.width, hgt, 0.28f); Slab(props, frame, s.wall + s.n * 0.24f, y0 + hgt / 2 + 0.03f, s.n, s.width + 0.08f, 0.06f, 0.34f); Slab(props, frame, s.wall + s.n * 0.24f, y0 - hgt / 2 - 0.03f, s.n, s.width + 0.08f, 0.06f, 0.34f);
            float th = Mathf.Min(0.62f, (s.width - 0.5f) / s.name.Length); Sign(s.name, th, Hex(look.fg), on ? ink : 0.18f, U(s.wall + s.n * 0.395f, y0), Quaternion.LookRotation(-n)); if (on) Glow(s.wall + s.n * 1.2f, Hex(look.lamp), 0.55f, 6);
            // 伸出来的竖招牌
            if (on && s.street && rng.NextDouble() < 0.30) { string v = s.name.Length > 4 ? s.name.Substring(0, 4) : s.name; float vh = v.Length * 0.62f + 0.3f; var p = s.wall + s.n * 0.85f + al * (s.width / 2 - 0.1f); float y = 4.6f + vh / 2; Slab(props, bg, p, y, al, 0.86f, vh, 0.16f); Slab(props, bg, p, y, -al, 0.86f, vh, 0.16f); props.Rod(frame, U(p - s.n * 0.9f, y + vh / 3), U(p, y + vh / 3), 0.03f, -1, 5); foreach (int k in new[] { 1, -1 }) { Sign(string.Join("\n", v.ToCharArray()), 0.52f, Hex(look.fg), ink, U(p + al * k * 0.095f, y), Quaternion.LookRotation(-U(al) * k)); } }
            if (Real) Front2(s, look.bg);
            if (s.open && s.food) { steam.Add(s.wall + s.n * 0.5f + al * (s.width * 0.36f)); for (int k = 0; k < 3; k++) { var p = s.wall + s.n * 0.55f + al * (s.width * (-0.42f + k * 0.12f)); float hh = 0.45f; props.Prism(s.seed < 0.5f ? stool : stool2, U(p, hh / 2), V(0.30f, hh, 0.30f), 0.75f, 0.75f); } for (int k = -1; k <= 1; k++) props.Prism(warm, U(s.wall + s.n * 0.75f + al * k * s.width * 0.3f, 2.72f), V(0.11f, 0.13f, 0.11f), 0.6f, 0.6f); }
            else if (s.open && rng.NextDouble() < 0.5) for (int k = 0; k < 3; k++) props.Box(carton, U(s.wall + s.n * 0.45f + al * (s.width * 0.4f - k * 0.5f), 0.2f + (k == 0 ? 0.02f : 0)), V(0.42f, 0.40f, 0.34f));
        }
        w.Tiles("ShopFronts", Yard.Get(() => shopM ? shopM : shopM = new Material(Resources.Load<Shader>("Shop"))), root, Own);
    }

    /// 防汛墙、桥栏杆、马路中间的隔离栏，还有停在江面的船
    void Edges(Material wire, Material bulb)
    {
        Material stone = Models.Mat("8B877E", 0.12f), cap = Models.Mat("A8A399", 0.18f), rail = Models.Mat("D6D8D8", 0.35f), post = Models.Mat("4A5056", 0.4f); int i = 0;
        foreach (var e in c.edges)
        {
            if (e.kind == 3) continue; i++; var o = (e.a + e.b) / 2; var d = (e.b - e.a).normalized; float L = (e.b - e.a).magnitude + 0.04f;
            if (e.kind == 0) { Slab(props, stone, o, 0.45f, e.n, L, 0.9f, 0.4f); Slab(props, stone, o, 0.45f, -e.n, L, 0.9f, 0.4f); Slab(props, cap, o, 0.96f, e.n, L, 0.12f, 0.56f); Slab(props, cap, o, 0.96f, -e.n, L, 0.12f, 0.56f); Seed(e.a); if (rng.NextDouble() < 0.16) { var q = e.a + e.n * 1.1f; props.Rod(wire, U(q), U(q, 3.4f), 0.06f, 0.04f).Prism(bulb, U(q, 3.6f), V(0.34f, 0.42f, 0.34f), 0.8f, 0.8f); Glow(q, new Color(1, 0.72f, 0.42f), 1.1f, 13); } }
            else { bool B = e.kind == 1; var m = B ? cap : rail; float top = B ? 1.1f : 0.95f; props.Rod(m, U(e.a, top), U(e.b, top), B ? 0.06f : 0.03f, -1, 5).Rod(m, U(e.a, 0.3f), U(e.b, 0.3f), 0.025f, -1, 4); for (float x = 0; x < L; x += B ? 0.35f : 0.5f) props.Rod(m, U(e.a + d * x, 0.3f), U(e.a + d * x, top), 0.013f, -1, 3); props.Rod(B ? cap : post, U(e.a), U(e.a, top + 0.06f), B ? 0.1f : 0.05f, -1, 6); }
        }
        Material hull = Models.Mat("26343B", 0.35f), deckM = Models.Mat("6A4A3A", 0.2f), cabin = Models.Mat("C9C6BC", 0.3f), lamp = Models.Mat("FFE2B0", 0.2f, 5), red = Models.Mat("FF2B1E", 0.3f, 6); const int G = 110; bool W(Vector2 p) => City.Index(p) >= 0 ? c.Wet(City.Index(p)) : c.InWater(p);
        for (int gz = Mathf.CeilToInt((-420 + c.org.y) / G); gz * G < 460 + c.org.y; gz++) for (int gx = Mathf.CeilToInt((-470 + c.org.x) / G); gx * G < 420 + c.org.x; gx++)
        {
            var o = new Vector2(gx * G - c.org.x, gz * G - c.org.y); Seed(o); o += new Vector2(Rnd(0, 60), Rnd(0, 60)); if (rng.NextDouble() < 0.4 || !W(o)) continue; float best = 0; var f = Vector2.up; for (int a = 0; a < 8; a++) { var d = new Vector2(Mathf.Cos(a * 0.3927f), Mathf.Sin(a * 0.3927f)); float m = 0; while (m < 60 && W(o + d * m) && W(o - d * m)) m += 4; if (m > best) { best = m; f = d; } } var s = new Vector2(f.y, -f.x); if (best < 26 || !W(o + s * 9) || !W(o - s * 9)) continue; float L = Mathf.Min(38, best * 1.1f);
            var g = new Shape(); g.Prism(hull, V(0, 0.7f, 0), V(7, 1.8f, L), 1.05f, 1.03f).Box(deckM, V(0, 1.63f, L * 0.08f), V(6.2f, 0.1f, L * 0.72f)).Box(cabin, V(0, 3, -L * 0.38f), V(5, 2.8f, L * 0.14f)).Box(cabin, V(0, 5.2f, -L * 0.38f), V(3.6f, 1.7f, L * 0.09f)).Box(lamp, V(0, 5.3f, -L * 0.38f + L * 0.046f), V(3, 0.7f, 0.05f)).Rod(wire, V(0, 1.6f, L * 0.42f), V(0, 5, L * 0.42f), 0.06f).Box(lamp, V(0, 5.1f, L * 0.42f), V(0.3f, 0.3f, 0.3f)).Box(red, V(-3.4f, 2.2f, L * 0.3f), V(0.2f, 0.2f, 0.2f)); Yard.Wait(() => { var t = Own(g.Make("Boat", root)).transform; t.position = U(o); t.rotation = Quaternion.LookRotation(U(f)); });
        }
    }

    IEnumerable<int> Extras()
    {
        Material bulb = Models.Mat("FFD9A0", 0.2f, 5), door = Models.Mat("2A1C16", 0.4f), stone = Models.Mat("9A948A", 0.15f), wire = Models.Mat("0D0D0E", 0.2f), pole = Models.Mat("8D8F90", 0.4f), plate = Models.Mat("1E4F9E", 0.4f, 0.4f), blue = Models.Mat("1F5FA8", 0.3f), white = Models.Mat("D6D8D8", 0.3f); string[] cloth = { "D8D3C8", "8FA9C4", "B5534A", "3C4B63", "C9B26A", "6E8A72" };
        foreach (var d in c.doors)
        {
            // 石库门：石框、黑漆木门、门灯、蓝门牌
            Slab(props, stone, d.wall + d.n * 0.08f, 1.45f, d.n, 1.9f, 2.9f, 0.16f); Slab(props, door, d.wall + d.n * 0.12f, 1.18f, d.n, 1.35f, 2.36f, 0.12f); Slab(props, stone, d.wall + d.n * 0.16f, 3.05f, d.n, 2.3f, 0.3f, 0.34f); var al = new Vector2(-d.n.y, d.n.x); Slab(props, plate, d.wall + al * 1.2f + d.n * 0.03f, 2.05f, d.n, 0.44f, 0.26f, 0.03f);
            props.Prism(bulb, U(d.wall + d.n * 0.38f, 2.76f), V(0.14f, 0.16f, 0.14f), 0.6f, 0.6f); Glow(d.at, new Color(1, 0.76f, 0.50f), 1.0f, 9);
        }
        // 弄堂：横拉的电线、晾衣杆、隔一段一盏壁灯
        foreach (var h in c.houses)
        {
            if (Long()) yield return 0; var C = new Vector2(h.x, h.z); if (City.Index(C) < 0 || h.h > 24) continue; Seed(C + Vector2.one);
            for (int s = 0; s < 4; s++)
            {
                var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); float W = s < 2 ? h.d : h.w, D = s < 2 ? h.w : h.d; var al = new Vector2(-n.y, n.x); var m = C + n * D / 2; if (!c.Free(m + n * 1.2f)) continue; float gap = 0; for (float q = 1; q < 11; q += 0.5f) if (c.Wall(m + n * q, 3) < 0.1f) { gap = q; break; }
                if (gap > 1.5f && gap < 9.5f && h.h > 5)
                {
                    for (int k = 0; k < 2; k++) { var a = m + al * Rnd(-0.4f, 0.4f) * W; float y = Rnd(4.2f, Mathf.Min(7, h.h)); Vector3 p0 = U(a, y), p1 = U(a + n * gap + al * Rnd(-2, 2), y + Rnd(-0.4f, 0.4f)), last = p0; for (int i = 1; i <= 6; i++) { float t = i / 6f; var q = Vector3.Lerp(p0, p1, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.45f); props.Rod(wire, last, q, 0.013f, -1, 3); last = q; } }
                    if (rng.NextDouble() < 0.55) { var a = m + al * Rnd(-0.35f, 0.35f) * W; float y = Rnd(3.9f, 5.2f), L = Mathf.Min(gap - 0.3f, 2.7f); props.Rod(pole, U(a, y), U(a + n * L, y + 0.1f), 0.018f, -1, 5); for (float q = 0.5f; q < L - 0.3f; q += 0.55f) if (rng.NextDouble() < 0.75) { var cl = Models.Mat(cloth[rng.Next(cloth.Length)], 0.05f); float ln = Rnd(0.5f, 0.95f); Vector3 o = U(a + n * q, y), e = U(n) * 0.22f, dn = Vector3.down * ln; props.Poly(cl, o - e, o + e, o + e + dn, o - e + dn).Poly(cl, o - e + dn, o + e + dn, o + e, o - e); } }
                }
                if (gap > 1.5f && rng.NextDouble() < 0.75) { var p = m + al * Rnd(-0.3f, 0.3f) * W + n * 0.35f; props.Rod(wire, U(p - n * 0.35f, 3.7f), U(p, 3.75f), 0.02f, -1, 5).Prism(bulb, U(p, 3.6f), V(0.16f, 0.18f, 0.16f), 0.5f, 0.5f); Glow(p + n * 0.8f, new Color(1, 0.74f, 0.46f), 1.1f, 11); }
            }
        }
        // 批发店的货堆
        { var m = Models.Mat("B0834C", 0.12f); for (int y = 0; y < 3; y++) for (int x = -1; x <= 1; x++) if (y < 2 || x == 0) if (Real) Stuff("cardboard_box_01", U(c.pile + new Vector2(x * 0.56f, 0), y * 0.34f), Rnd(-9, 9)); else props.Box(m, U(c.pile + new Vector2(x * 0.5f, 0.03f * y), 0.18f + y * 0.33f), V(0.46f, 0.32f, 0.36f)); solids.Add(new Vector3(c.pile.x, c.pile.y, 0.5f)); }
        // 停着的车
        foreach (var h in c.parked)
        {
            if (Long()) yield return 0; Seed(new Vector2(h.x, h.z)); int car = rng.Next(99);
            float deg = -h.r * Mathf.Rad2Deg; if (h.kind == 10) { Yard.Wait(() => { var t = Vehicles.MakeCar(Vehicles.Paints[car++ % Vehicles.Paints.Length], false, false); t.SetParent(root, false); t.SetPositionAndRotation(V(h.x, 0, h.z), Quaternion.Euler(0, deg, 0)); Blob(t, 2.5f, 5.2f); parked[h] = t; Layer(t, 9); }); }
            else for (float u = -h.w / 2 + 0.45f; u < h.w / 2 - 0.2f; u += 0.72f) if (rng.NextDouble() < 0.82) { string bp = new[] { "B8BCC0", "22252A", "7C1D20", "2F5A8C", "D9D4C4", "2F6B55" }[rng.Next(6)]; bool bc = rng.NextDouble() < 0.12; bikes.Bike(bp, bc, Matrix4x4.TRS(U(h.World(u, 0)), Quaternion.Euler(0, deg + Rnd(-7, 7), 0) * Quaternion.Euler(0, 0, 9), Vector3.one)); }
        }
        if (Real) { yield return 0; Kerbside(); }
        yield return 0; Edges(wire, bulb); yield return 0; Stations();
    }

    public readonly List<(Vector2 at, Vector2 n, bool metro)> stations = new List<(Vector2, Vector2, bool)>();
    /// 路边人行道上找一块空地：o 路缘内侧的中心，n 朝向马路，w 沿路长，d 深
    bool Clear(Vector2 o, Vector2 n, float w, float d)
    {
        if (c.Roof(o, w / 2 + 0.5f, 5)) return false; var side = new Vector2(-n.y, n.x); foreach (float u in new[] { -w / 2, 0, w / 2 }) if (!c.Pavement(o + side * u, n, d / 2 + 0.2f, d / 2 + 2)) return false;
        var al = new Vector2(-n.y, n.x); for (float u = -w / 2; u <= w / 2 + 0.01f; u += w / 6) for (float v = -d / 2; v <= d / 2 + 0.01f; v += d / 2) { var p = o + al * u + n * v; int k = City.Index(p); if (k < 0 || c.cell[k] != 2 || !c.Free(p) || c.Wall(p, 3) < 0.7f) return false; }
        float R = w / 2 + 0.8f; foreach (var q in solids) if ((new Vector2(q.x, q.y) - o).sqrMagnitude < (R + q.z) * (R + q.z)) return false; foreach (var h in c.parked) if ((new Vector2(h.x, h.z) - o).magnitude < R + h.w / 2) return false; foreach (var q in c.shops) if ((q.at - o).magnitude < w / 2 + 1) return false; foreach (var q in c.doors) if ((q.at - o).magnitude < w / 2 + 1.2f) return false; foreach (var q in stations) if ((q.at - o).magnitude < 60 && !q.metro) return false; return true;
    }
    static (string n, float x, float z)[] metro; public static (string n, float x, float z)[] Metro => metro ??= Yard.Get(() => Resources.Load<TextAsset>("metro").text).Split('\n').Select(l => l.Split('|')).Where(l => l.Length == 3).Select(l => (l[0], float.Parse(l[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(l[2], System.Globalization.CultureInfo.InvariantCulture))).ToArray();
    /// 地铁口的位置和站名
    public readonly List<(Vector2 at, string name)> mouths = new List<(Vector2, string)>();
    void Stations()
    {
        Material steel = Models.Mat("4B5157", 0.5f), dark = Models.Mat("1D2226", 0.5f), glassy = Models.Mat("5F7780", 0.95f, 0.10f), white = Models.Mat("E9EEF0", 0.3f, 1.5f), teal = Models.Mat("0B6F6B", 0.4f, 0.4f), wood = Models.Mat("6E4B30", 0.2f), ad = Models.Mat("B98A4A", 0.3f, 0.45f), ad2 = Models.Mat("3E7C96", 0.3f, 0.45f), step = Models.Mat("77736B", 0.15f), deep = Models.Mat("D9D2C2", 0.2f, 0.7f);
        IEnumerable<(Vector2 o, Vector2 n, Road r)> Sides(float back) { foreach (var r in c.roads) { if (r.over || r.y != null || r.cls > 4) continue; for (int i = 1; i < r.p.Count; i++) { var e = r.p[i] - r.p[i - 1]; float L = e.magnitude; if (L < 20) continue; var f = e / L; var m = new Vector2(f.y, -f.x); for (float x = 14; x < L - 12; x += 9) foreach (int sd in new[] { 1, -1 }) yield return (r.p[i - 1] + f * x + m * sd * (r.half + back), -m * sd, r); } } }
        // 地铁口：玻璃罩、往下的台阶、发光的站名
        foreach (var st in Metro)
        {
            var g = new Vector2(st.x, st.z) - c.org; if (City.Index(g) < 0) continue; var best = Sides(2.6f).Where(q => (q.o - g).magnitude < 230).OrderBy(q => (q.o - g).sqrMagnitude).FirstOrDefault(q => Clear(q.o, q.n, 7, 2.6f)); if (best.r == null) continue;
            var o = best.o; var n = best.n; var al = new Vector2(-n.y, n.x); stations.Add((o, n, true)); mouths.Add((o, st.n)); Vector2 A(float u, float v) => o + al * u + n * v;
            foreach (int k in new[] { -1, 1 }) { Slab(props, step, A(0, k * 1.2f), 0.45f, n, 6.4f, 0.9f, 0.16f); Slab(props, step, A(0, k * 1.2f), 0.45f, -n, 6.4f, 0.9f, 0.16f); Slab(props, glassy, A(0, k * 1.2f), 1.6f, n * k, 6.3f, 1.4f, 0.04f); for (int j = 0; j < 4; j++) props.Rod(steel, U(A(-3.1f + j * 2.07f, k * 1.2f)), U(A(-3.1f + j * 2.07f, k * 1.2f), 2.75f), 0.05f, -1, 6); }
            Slab(props, step, A(3.2f, 0), 1.3f, al, 2.5f, 2.6f, 0.16f); Slab(props, deep, A(3.1f, 0), 1.25f, -al, 2.2f, 2.3f, 0.05f); for (int j = 0; j < 7; j++) Slab(props, step, A(2.7f - j * 0.36f, 0), 0.07f + (6 - j) * 0.012f, -al, 2.2f, 0.10f, 0.05f); props.Box(steel, U(o, 2.85f), al.x * al.x > 0.5f ? V(6.8f, 0.16f, 2.9f) : V(2.9f, 0.16f, 6.8f));
            foreach (int k in new[] { -1, 1 }) { Slab(props, teal, A(0, k * 1.42f), 3.36f, n * k, 5.4f, 0.62f, 0.12f); string nm = "地铁  " + st.n + (st.n.EndsWith("站") ? "" : "站"); Yard.Do(() => Signs.Face.RequestCharactersInTexture(nm, 64, FontStyle.Bold)); Sign(nm, Mathf.Min(0.42f, 5f / nm.Length), Color.white, 2.2f, U(A(0, k * 1.52f), 3.36f), Quaternion.LookRotation(-U(n) * k)); }
            var pole = A(-3.9f, 0.9f); props.Rod(steel, U(pole), U(pole, 3.6f), 0.06f, -1, 8); foreach (int k in new[] { -1, 1 }) { Slab(props, teal, pole, 3.9f, al * k, 0.9f, 0.9f, 0.1f); Sign("地下\n铁道", 0.34f, Color.white, 2.2f, U(pole + al * k * 0.07f, 3.9f), Quaternion.LookRotation(-U(al) * k)); }
            Glow(o, new Color(0.8f, 0.95f, 1), 1.3f, 10); foreach (int k in new[] { -1, 1 }) for (float u = -3; u <= 3.1f; u += 0.8f) { var p = A(u, k * 1.2f); solids.Add(new Vector3(p.x, p.y, 0.4f)); } solids.Add(new Vector3(A(3.1f, 0).x, A(3.1f, 0).y, 0.44f));
        }
        // 公交站：雨棚、长椅、灯箱、站牌
        int made = 0; foreach (var q in Sides(1.9f)) { if (made > 26) break; if (q.r.len < 120) continue; Seed(q.o); if (rng.NextDouble() < 0.6 || !Clear(q.o, q.n, 5.6f, 1.4f)) continue; made++; stations.Add((q.o, q.n, false)); Bus(q.o, q.n); }
        void Bus(Vector2 o, Vector2 n)
        {
            var al = new Vector2(-n.y, n.x); Vector2 A(float u, float v) => o + al * u + n * v; foreach (int k in new[] { -1, 1 }) props.Rod(dark, U(A(k * 2.2f, -0.55f)), U(A(k * 2.2f, -0.55f), 2.5f), 0.06f, -1, 6); Slab(props, dark, A(0, 0), 2.55f, n, 5, 0.12f, 1.5f); Slab(props, dark, A(0, 0), 2.55f, -n, 5, 0.12f, 1.5f); Slab(props, white, A(0, 0.1f), 2.47f, n, 4.2f, 0.04f, 0.12f);
            Slab(props, glassy, A(-0.7f, -0.6f), 1.35f, n, 2.9f, 1.8f, 0.04f); Slab(props, glassy, A(-0.7f, -0.6f), 1.35f, -n, 2.9f, 1.8f, 0.04f); Slab(props, wood, A(-0.7f, -0.25f), 0.46f, n, 2.5f, 0.06f, 0.36f); Slab(props, wood, A(-0.7f, -0.25f), 0.46f, -n, 2.5f, 0.06f, 0.36f); foreach (int k in new[] { -1, 1 }) props.Rod(dark, U(A(-0.7f + k * 1.05f, -0.25f)), U(A(-0.7f + k * 1.05f, -0.25f), 0.45f), 0.04f, -1, 5);
            var m = rng.NextDouble() < 0.5 ? ad : ad2; foreach (int k in new[] { -1, 1 }) { Slab(props, dark, A(1.6f, -0.55f), 1.3f, n * k, 1.3f, 2.0f, 0.18f); Slab(props, m, A(1.6f, -0.55f + k * 0.08f), 1.32f, n * k, 1.14f, 1.8f, 0.04f); Sign(new[] { "落脚上海\n慢慢来", "江鸥汽车\n安静出发", "深夜面馆\n为你留灯", "早点回家" }[rng.Next(4)], 0.22f, new Color(1, 0.97f, 0.88f), 1.5f, U(A(1.6f, -0.55f + k * 0.115f), 1.5f), Quaternion.LookRotation(-U(n) * k)); }
            var pole = A(-2.75f, 0.35f); props.Rod(steel, U(pole), U(pole, 2.9f), 0.04f, -1, 6); string line = $"{rng.Next(11, 980)}路"; foreach (int k in new[] { -1, 1 }) { Slab(props, teal, pole, 2.6f, al * k, 0.62f, 0.5f, 0.05f); Sign(line, 0.2f, Color.white, 1.8f, U(pole + al * k * 0.04f, 2.6f), Quaternion.LookRotation(-U(al) * k)); }
            Glow(o, new Color(0.9f, 0.95f, 1), 0.9f, 7); foreach (float u in new[] { -2.2f, 1.2f, 2.0f }) { var p = A(u, -0.55f); solids.Add(new Vector3(p.x, p.y, 0.3f)); }
        }
    }

    static Material blob; public static void Blob(Transform p, float w, float d, float dark = 0.85f)
    {
        if (!blob) { var t = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float q = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32; t.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01(1.25f * (1 - q * q)))); } t.Apply(); blob = new Material(Resources.Load<Shader>("TextLit")) { mainTexture = t }; }
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.Destroy(g.GetComponent<Collider>()); g.name = "Shade"; g.layer = 4; g.transform.SetParent(p, false); g.transform.localPosition = V(0, 0.022f, 0); g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = V(w, d, 1); var m = g.GetComponent<MeshFilter>().mesh; m.colors = Enumerable.Repeat(new Color(0, 0, 0, dark), 4).ToArray(); g.GetComponent<MeshRenderer>().sharedMaterial = blob;
    }

    // ───── 地面 ─────
    IEnumerable<int> Ground()
    {
        var job = System.Threading.Tasks.Task.Run(() => (Land(), HalfLight(), Far())); while (!job.IsCompleted) { if (rush) job.Wait(); else yield return 0; } var (land, lit, far) = job.Result;
        Texture2D T(ushort[] q) => Yard.Get(() => { var t = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixelData(q, 0); t.Apply(false, true); own.Add(t); return t; });
        Hold("_Ground", T(land)); yield return 0; Hold("_CityLight", T(lit)); yield return 0; var hb = hi.Select(v => (byte)(Mathf.Clamp01(v) * 255)).ToArray(); Yard.Wait(() => { high = new Texture2D(HN, HN, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp }; high.SetPixelData(hb, 0); high.Apply(false, true); own.Add(high); }); Yard.Wait(() => { var ft = new Texture2D(512, 512, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp }; ft.SetPixelData(far, 0); ft.Apply(false, true); Hold("_FarWater", ft); own.Add(ft); });
        Yard.Wait(() => { var o = new GameObject("Ground") { layer = 4 }; o.transform.SetParent(root, false); var me = new Mesh { vertices = new[] { V(-6000, 0, -6000), V(-6000, 0, 6000), V(6000, 0, 6000), V(6000, 0, -6000) }, normals = Enumerable.Repeat(Vector3.up, 4).ToArray(), triangles = new[] { 0, 1, 2, 0, 2, 3 } }; o.AddComponent<MeshFilter>().sharedMesh = me;
        if (!groundM) { var gm = new Material(Resources.Load<Shader>("Ground")); gm.SetTexture("_Asph", Tex("asphalt_02_diff_1k")); gm.SetTexture("_AsphN", Tex("asphalt_02_nor_gl_1k")); gm.SetTexture("_Pave", Tex("concrete_wall_008_diff_1k")); gm.SetTexture("_Grass", Tex("leafy_grass_diff_1k")); groundM = gm; } o.AddComponent<MeshRenderer>().sharedMaterial = groundM; own.Add(me); });
    }
    // 这几块大内存每次搭都要用，留着反复用
    static readonly ushort[] halfA = new ushort[N * N * 4], halfB = new ushort[N * N * 4]; static readonly Color[] land0 = new Color[N * N];
    static ushort[] HalfLight() { var o = halfB; ushort one = Mathf.FloatToHalf(1); System.Threading.Tasks.Parallel.For(0, N, z => { for (int k = z * N; k < z * N + N; k++) { var l = light[k]; o[4 * k] = Mathf.FloatToHalf(l.x); o[4 * k + 1] = Mathf.FloatToHalf(l.y); o[4 * k + 2] = Mathf.FloatToHalf(l.z); o[4 * k + 3] = one; } }); return o; }
    static ushort[] Half(Color[] q) { var o = halfA; System.Threading.Tasks.Parallel.For(0, N, z => { for (int k = z * N; k < z * N + N; k++) { o[4 * k] = Mathf.FloatToHalf(q[k].r); o[4 * k + 1] = Mathf.FloatToHalf(q[k].g); o[4 * k + 2] = Mathf.FloatToHalf(q[k].b); o[4 * k + 3] = Mathf.FloatToHalf(q[k].a); } }); return o; }
    byte[] Far() => c.Raster(-4500, -4500, 9000 / 512f, 512).Select(q => q ? (byte)255 : (byte)0).ToArray();
    ushort[] Land()
    {
        var g = land0; float px = Size / N; for (int k = 0; k < g.Length; k++) g[k] = new Color(9, 0, 3, 0);
        foreach (var r in c.roads) if (!r.over) for (int i = 1; i < r.p.Count; i++)
        {
            Vector2 a = r.p[i - 1], d = r.p[i] - a; float L = Mathf.Max(0.01f, d.sqrMagnitude), m = r.half + 5; int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, r.p[i].x) - m - RX) / px)), x1 = Mathf.Min(N - 1, (int)((Mathf.Max(a.x, r.p[i].x) + m - RX) / px)), z0 = Mathf.Max(0, (int)((Mathf.Min(a.y, r.p[i].y) - m - RZ) / px)), z1 = Mathf.Min(N - 1, (int)((Mathf.Max(a.y, r.p[i].y) + m - RZ) / px));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var p = new Vector2(RX + (x + 0.5f) * px, RZ + (z + 0.5f) * px) - a; float t = Mathf.Clamp01(Vector2.Dot(p, d) / L), q = (p - d * t).magnitude - r.half; int k = x + z * N; if (q < g[k].r) g[k].r = q; }
        }
                var wet = c.Raster(RX, RZ, px, N); var lawn = c.Raster(RX, RZ, px, N, c.parks); System.Threading.Tasks.Parallel.For(0, N, z => { for (int x = 0; x < N; x++) { var p = new Vector2(RX + (x + 0.5f) * px, RZ + (z + 0.5f) * px); int k = x + z * N; g[k].b = Mathf.Max(0, c.Wall(p, 3, true)); g[k].a = lawn[k] ? 1 : 0; if (wet[k] && !c.OnBridge(p)) { g[k].g = 1; g[k].r = 9; } if (x == 0 || z == 0 || z == N - 1) g[k].r = 9; } }); if (Real && !Plain) Greens(g, px);
        return Half(g);
    }

    IEnumerable<int> Map()
    {
        var job = System.Threading.Tasks.Task.Run(Plan); while (!job.IsCompleted) { if (rush) job.Wait(); else yield return 0; } Yard.Wait(() => { map = new Texture2D(City.GW, City.GH, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; map.SetPixels32(job.Result); map.Apply(); own.Add(map); });
    }
    Color32[] Plan()
    {
        var px = new Color[City.GW * City.GH]; for (int k = 0; k < px.Length; k++) { var p = City.Pos(k); px[k] = c.Wet(k) ? new Color(0.02f, 0.06f, 0.11f) : c.cell[k] == 3 ? new Color(0.17f, 0.18f, 0.20f) : c.Wall(p, 1) < 0 ? new Color(0.012f, 0.013f, 0.017f) : new Color(0.045f, 0.048f, 0.058f); } foreach (var r in c.decks) City.Along(r, 1, (p, d, t) => { if (r.lid != null && !c.Open(p)) return; for (int j = -(int)r.half; j <= r.half; j++) for (int i = -(int)r.half; i <= r.half; i++) { int k = City.Index(p + new Vector2(i, j)); if (k >= 0 && i * i + j * j <= r.half * r.half) px[k] = new Color(0.30f, 0.27f, 0.20f); } }); return px.Select(q => (Color32)q).ToArray();
    }
}
