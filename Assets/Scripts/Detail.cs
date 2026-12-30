using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 车行门口那条街的细致版：窗户真的凹进去，店里真的有东西
public partial class World
{
    public static bool Real = true; const float Zone = 62; readonly HashSet<Shop> real = new HashSet<Shop>(); readonly Dictionary<Shop, float> deep = new Dictionary<Shop, float>(); readonly Walls stone = new Walls(), panes = new Walls(), bark = new Walls(); readonly Shape fine = new Shape(), clear = new Shape();
    public static void Layer(Transform t, int l) { foreach (var q in t.GetComponentsInChildren<Transform>(true)) if (q.gameObject.layer != 4) q.gameObject.layer = l; }
    static Material M(string h, float g = 0.2f, float glow = 0, float metal = 0) => Models.Mat(h, g, glow, metal);
    /// 四边形，保证正面朝 n
    static void Face(Shape s, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) s.Poly(m, d, c, b, a); else s.Poly(m, a, b, c, d); }

    void Side(House h, Vector2 C, Vector2 n, float W, float D, float H, float seed)
    {
        var m = C + n * D / 2; var r = new Vector2(n.y, -n.x); var col = new Color(seed, 0, 0, 1); Vector2 At(float s, float o = 0) => m + r * s + n * o; void Wall(float s0, float s1, float y0, float y1) { if (s1 - s0 > 0.01f && y1 - y0 > 0.01f) stone.Quad(U(At((s0 + s1) / 2)), U(n), s1 - s0, y0, y1, col, s0 + W / 2 + seed * 13); }
        var shops = c.shops.Where(q => q.street && Vector2.Dot(q.n, n) > 0.95f && Mathf.Abs(Vector2.Dot(q.wall - m, n)) < 0.3f && Mathf.Abs(Vector2.Dot(q.wall - m, r)) < W / 2).OrderBy(q => Vector2.Dot(q.wall, r)).ToList(); float y = 0;
        if (shops.Count > 0) { float x = -W / 2; foreach (var q in shops) { real.Add(q); deep[q] = Mathf.Min(5.2f, D * 0.46f); float s = Vector2.Dot(q.wall - m, r), w = q.width / 2 - 0.05f; Wall(x, s - w, 0, 2.95f); x = s + w; } Wall(x, W / 2, 0, 2.95f); Wall(-W / 2, W / 2, 2.95f, 4.3f); y = 4.3f; }
        var doors = c.doors.Where(q => Vector2.Dot(q.n, n) > 0.95f && Mathf.Abs(Vector2.Dot(q.wall - m, n)) < 0.3f).Select(q => Vector2.Dot(q.wall - m, r)).ToList();
        int bays = Mathf.Max(1, Mathf.RoundToInt(W / 3.1f)); float bw = W / bays, fh = 3.05f, ww = Mathf.Min(bw - 0.9f, 1.45f + 0.5f * Mathf.Repeat(seed * 3.7f, 1)), wh = 1.55f; string fr = seed < 0.35f ? "D8D9D6" : seed < 0.7f ? "4A3A2E" : "6F7478"; Material frame = M(fr, 0.45f), sill = M("A09A90", 0.2f), jamb = M("7E776C", 0.15f), iron = M("8F9496", 0.55f, 0, 0.6f), rust = M("5A4030", 0.25f), pipe = M("9A968C", 0.3f), white = M("D2D3CE", 0.35f), black = M("121314", 0.25f), hose = M("BDB7A6", 0.2f);
        for (; y + fh <= H + 0.4f; y += fh)
        {
            float top = Mathf.Min(H, y + fh), y0 = y + 0.95f, y1 = Mathf.Min(y0 + wh, top - 0.25f); if (y1 - y0 < 0.8f) break;
            for (int b = 0; b < bays; b++)
            {
                float s = -W / 2 + (b + 0.5f) * bw; if (y < 1 && doors.Any(q => Mathf.Abs(q - s) < bw / 2 + 1)) { Wall(s - bw / 2, s + bw / 2, y, top); continue; } float w = ww * (rng.NextDouble() < 0.15 ? 0.6f : 1), hw = w / 2, id = Rnd(0, 1); bool lit = rng.NextDouble() < (y < 1 ? 0.25f : 0.42f);
                Wall(s - bw / 2, s - hw, y, top); Wall(s + hw, s + bw / 2, y, top); Wall(s - hw, s + hw, y, y0); Wall(s - hw, s + hw, y1, top); const float dp = 0.17f;
                Vector3 a = U(At(s - hw), y0), e = U(At(s + hw), y0), up = Vector3.up * (y1 - y0), back = -U(n) * dp; Face(fine, jamb, a, a + up, a + up + back, a + back, U(r)); Face(fine, jamb, e, e + up, e + up + back, e + back, -U(r)); Face(fine, jamb, a, e, e + back, a + back, Vector3.up); Face(fine, jamb, a + up, e + up, e + up + back, a + up + back, Vector3.down);
                panes.Quad(U(At(s, -dp)) + Vector3.up * y0, U(n), w, 0, y1 - y0, new Color(id, lit ? 1 : 0, w / 10, (y1 - y0) / 10), 0); float my = (y0 + y1) / 2, hh = y1 - y0;
                foreach (float x in new[] { -hw + 0.03f, -0.02f, 0.03f, hw - 0.03f }) Slab(fine, frame, At(s + x, -dp + 0.03f), my, n, 0.05f, hh, 0.06f); foreach (float yy in new[] { y0 + 0.025f, y1 - 0.025f, y1 - 0.42f }) Slab(fine, frame, At(s, -dp + 0.03f), yy, n, w, 0.05f, 0.055f); Slab(fine, sill, At(s, 0.05f), y0 - 0.04f, n, w + 0.24f, 0.08f, 0.2f); if (seed > 0.4f) Slab(fine, sill, At(s, 0.03f), y1 + 0.08f, n, w + 0.2f, 0.16f, 0.09f);
                if (y > 1 && id < 0.42f)
                {
                    // 防盗窗：伸出去一截的铁栏，里面常堆着花盆杂物
                    var gm = id < 0.2f ? rust : iron; const float o = 0.42f; for (float x = -hw - 0.05f; x <= hw + 0.06f; x += 0.13f) Slab(fine, gm, At(s + x, o), my, n, 0.014f, hh + 0.2f, 0.014f); foreach (float yy in new[] { y0 - 0.1f, my, y1 + 0.1f }) { Slab(fine, gm, At(s, o), yy, n, w + 0.14f, 0.025f, 0.02f); foreach (int k in new[] { -1, 1 }) Slab(fine, gm, At(s + k * (hw + 0.06f), o / 2), yy, n, 0.02f, 0.025f, o); } for (float x = -hw; x <= hw; x += 0.16f) Slab(fine, gm, At(s + x, o / 2), y0 - 0.1f, n, 0.02f, 0.015f, o); foreach (int k in new[] { -1, 1 }) for (float q = 0.14f; q < o; q += 0.14f) Slab(fine, gm, At(s + k * (hw + 0.06f), q), my, n, 0.012f, hh + 0.2f, 0.012f);
                    for (float x = -hw + 0.2f; x < hw - 0.1f; x += Rnd(0.3f, 0.7f)) { var p = U(At(s + x, 0.24f), y0 - 0.02f); fine.Prism(M("8A4A30", 0.15f), p + Vector3.up * 0.02f, V(0.16f, 0.16f, 0.16f), 1.25f, 1.25f); for (int k = 0; k < 5; k++) fine.Prism(M(k % 2 == 0 ? "3D5A2A" : "55702F", 0.2f), p + V(Rnd(-0.09f, 0.09f), Rnd(0.14f, 0.32f), Rnd(-0.09f, 0.09f)), V(0.12f, 0.10f, 0.12f), 0.4f, 0.5f); }
                }
                if (rng.NextDouble() < 0.5f && y > 1) Condenser(At(s + hw + 0.55f, 0.02f), y + 0.55f, n, r, white, black, iron, hose);
            }
        }
        if (y < H) Wall(-W / 2, W / 2, y, H); if (H > 7) { foreach (float s in new[] { -W / 2 + 0.25f, W / 2 - 0.25f }) if (rng.NextDouble() < 0.7f) { var p = At(s, 0.09f); fine.Rod(pipe, U(p, 0.1f), U(p, H), 0.055f, -1, 8); for (float q = 1; q < H; q += 2.4f) Slab(fine, iron, p, q, n, 0.17f, 0.035f, 0.14f); } }
        // 沿墙的电线束
        if (shops.Count > 0) for (int k = 0; k < 4; k++) { float yy = 4.45f + k * 0.05f; Vector3 last = U(At(-W / 2, 0.06f + k * 0.015f), yy); for (float s = -W / 2 + 0.7f; s <= W / 2; s += 0.7f) { var q = U(At(s, 0.06f + k * 0.015f), yy + (((int)(s * 1.43f) & 1) == 0 ? 0.03f : -0.05f - 0.015f * k)); fine.Rod(black, last, q, 0.011f, -1, 4); last = q; } }
    }

    void Condenser(Vector2 p, float y, Vector2 n, Vector2 r, Material white, Material black, Material iron, Material hose)
    {
        var o = p + n * 0.22f; Slab(fine, white, o, y, n, 0.80f, 0.54f, 0.28f); var f = U(p + n * 0.365f - r * 0.12f, y); Vector3 R = U(r); int N = 18; var ring = new Vector3[N]; for (int k = 0; k < N; k++) ring[k] = f + (R * Mathf.Cos(k * 6.2832f / N) + Vector3.up * Mathf.Sin(k * 6.2832f / N)) * 0.215f; if (Vector3.Dot(Vector3.Cross(ring[1] - ring[0], ring[2] - ring[0]), U(n)) < 0) Array.Reverse(ring); fine.Poly(black, ring); for (int k = 0; k < 6; k++) { float a = k * 0.5236f; var d = (R * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 0.215f; fine.Rod(iron, f - d + U(n) * 0.012f, f + d + U(n) * 0.012f, 0.005f, -1, 4); } for (int k = 0; k < 7; k++) Slab(fine, iron, p + n * 0.365f + r * 0.27f, y - 0.2f + k * 0.065f, n, 0.18f, 0.02f, 0.01f);
        foreach (int k in new[] { -1, 1 }) { Slab(fine, iron, p + n * 0.2f + r * k * 0.27f, y - 0.29f, n, 0.04f, 0.04f, 0.42f); fine.Rod(iron, U(p + r * k * 0.27f, y - 0.62f), U(p + n * 0.38f + r * k * 0.27f, y - 0.3f), 0.014f, -1, 5); } var h0 = U(p + n * 0.1f + r * 0.41f, y - 0.1f); var h1 = U(p + n * 0.05f + r * 0.52f, y - 0.35f); fine.Rod(hose, h0, h1, 0.022f, -1, 6).Rod(hose, h1, h1 + Vector3.up * 1.1f, 0.022f, -1, 6);
    }

    // ───── 店面 ─────
    static readonly string[] Pack = { "B4342C", "D9A53A", "2F5E9A", "E6E0D0", "3D7A4C", "8C4A2A", "C9582E", "5A3F74", "D8D9D8", "20465A", "E2C27A", "7A1F2C" };
    void Stuff(string id, Vector3 p, float yaw, float scale = 1) => Yard.Do(() => Piece(id, p, yaw, scale));
    GameObject Piece(string id, Vector3 p, float yaw, float scale = 1) { var f = Resources.Load<GameObject>("Street/" + id); if (!f) return null; var g = UnityEngine.Object.Instantiate(f, root); g.transform.localScale = f.transform.localScale * scale; g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0) * f.transform.rotation); Layer(g.transform, 8); if (id != "rollershutter_door") Batch.Lod(g); return g; }

    void Front(Shop s)
    {
        Vector2 n = s.n, r = new Vector2(n.y, -n.x); float W = s.width - 0.1f, D = deep[s], H = 2.95f, face = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg; Vector2 At(float x, float o) => s.wall + r * x + n * o; Vector3 Q(float x, float y, float o) => U(At(x, o), y); var look = Look[(int)(s.seed * 997) % Look.Length]; bool cars = s == c.dealer; Vector3 N = U(n), R = U(r);
        Material frame = M(s.seed < 0.5f ? "2C2E31" : "A8ACAE", 0.55f, 0, 0.6f), floor = M(cars ? "4A4C50" : s.food ? "9A8468" : "B9B4AA", cars ? 0.8f : 0.55f), wall = M(cars ? "3A3D42" : s.food ? "D8CBB0" : "D9DAD4", 0.25f), ceil = M("C8C8C2", 0.1f), panel = M(s.food ? "FFDDAE" : "F2F5FF", 0.2f, 3.2f), rubber = M("1A1A1B", 0.2f);
        if (!s.open) { if (Yard.Get(() => { var g = Piece("rollershutter_door", Q(0, 0, 0.02f), face); if (!g) return false; Fit(g, s, W, H); return true; })) { } else for (float y = 0.05f; y < H; y += 0.12f) Slab(fine, frame, At(0, -0.02f), y, n, W, 0.115f, 0.05f); Slab(fine, M("25272A", 0.3f), At(0, -0.12f), H / 2, n, W, H, 0.04f); }
        else
        {
            var tint = s.food ? new Color(1, 0.82f, 0.60f) : new Color(1, 0.95f, 0.86f); Glow(At(0, -D * 0.45f), tint, cars ? 1.3f : 1.7f, 6.5f); Glow(At(0, 1.6f), tint, 0.9f, 7);
            Face(fine, floor, Q(-W / 2, 0.05f, 0), Q(W / 2, 0.05f, 0), Q(W / 2, 0.05f, -D), Q(-W / 2, 0.05f, -D), Vector3.up); Face(fine, ceil, Q(-W / 2, H, 0), Q(W / 2, H, 0), Q(W / 2, H, -D), Q(-W / 2, H, -D), Vector3.down); Face(fine, wall, Q(-W / 2, 0, -D), Q(W / 2, 0, -D), Q(W / 2, H, -D), Q(-W / 2, H, -D), N); Face(fine, wall, Q(-W / 2, 0, 0), Q(-W / 2, 0, -D), Q(-W / 2, H, -D), Q(-W / 2, H, 0), R); Face(fine, wall, Q(W / 2, 0, 0), Q(W / 2, 0, -D), Q(W / 2, H, -D), Q(W / 2, H, 0), -R);
            for (float o = -1.0f; o > -D + 0.4f; o -= 1.5f) foreach (int k in W > 3.4f ? new[] { -1, 1 } : new[] { 0 }) Slab(fine, panel, At(k * W * 0.24f, o), H - 0.02f, n, 1.1f, 0.03f, 0.16f); for (float x = -W / 2 + 0.6f; x < W / 2; x += 0.6f) fine.Rod(M("8C877C", 0.2f), Q(x, 0.052f, 0), Q(x, 0.052f, -D), 0.004f, -1, 3); for (float o = -0.6f; o > -D; o -= 0.6f) fine.Rod(M("8C877C", 0.2f), Q(-W / 2, 0.052f, o), Q(W / 2, 0.052f, o), 0.004f, -1, 3);
            if (cars) { Yard.Wait(() => { var g = GullR.Make("2B4C63"); g.SetParent(root, false); g.SetPositionAndRotation(Q(0, 0.05f, -D / 2 - 0.05f), Quaternion.Euler(0, face + 12, 0)); Layer(g, 8); }); Slab(fine, M("E8ECEE", 0.4f, 1.1f), At(0, -D + 0.04f), 2.1f, n, 2.6f, 0.7f, 0.05f); Board("江鸥  试驾请进", 0.26f, Q(0, 2.1f, -D + 0.08f), n, new Color(0.02f, 0.05f, 0.08f), 1); }
            else if (s.food) Diner(s, W, D, H, At, Q, n, face); else { Grocery(s, W, D, H, At, Q, n); Guest(Q(-W * 0.18f, 0.05f, -1.9f), face - 90, false); }
            // 门窗框和玻璃，中间一扇门
            float door = 0.95f, dx = W * 0.22f; foreach (float x in new[] { -W / 2 + 0.03f, dx - door / 2, dx + door / 2, W / 2 - 0.03f }) Slab(fine, frame, At(x, -0.03f), H / 2, n, 0.06f, H, 0.09f); if (dx - door / 2 + W / 2 > 2.2f) Slab(fine, frame, At((dx - door / 2 - W / 2) / 2, -0.03f), H / 2, n, 0.05f, H, 0.07f); Slab(fine, frame, At(0, -0.03f), 2.32f, n, W, 0.06f, 0.09f); Slab(fine, frame, At(0, -0.03f), H - 0.03f, n, W, 0.06f, 0.09f); Slab(fine, frame, At((dx - door / 2 - W / 2) / 2, -0.03f), 0.22f, n, dx - door / 2 + W / 2, 0.34f, 0.07f); fine.Rod(M("C6CACC", 0.8f, 0, 0.9f), Q(dx - door / 2 + 0.12f, 0.85f, 0.05f), Q(dx - door / 2 + 0.12f, 1.35f, 0.05f), 0.014f);
            var gl = Pane(); Face(clear, gl, Q(-W / 2, 0.1f, -0.03f), Q(W / 2, 0.1f, -0.03f), Q(W / 2, H, -0.03f), Q(-W / 2, H, -0.03f), N); Board("推", 0.11f, Q(dx + 0.25f, 1.25f, 0.0f), n, new Color(0.9f, 0.9f, 0.9f), 0.8f); if (s.food) Board("堂食 · 外带", 0.15f, Q(-W * 0.2f, 1.95f, 0.0f), n, new Color(0.95f, 0.25f, 0.12f), 0.9f);
        }
        // 门头：铝扣板底、立体字、小射灯
        bool on = s.open || s.seed < 0.35f, pale = look.bg.StartsWith("F"); float y0 = 3.60f, hg = 1.05f; Material bg = M(look.bg, 0.45f, on ? look.glow * (pale ? 0.07f : 0.13f) : 0.01f); Slab(fine, bg, At(0, 0.13f), y0, n, W + 0.1f, hg, 0.22f); for (float x = -W / 2 + 0.3f; x < W / 2; x += 0.3f) Slab(fine, M("16171A", 0.3f), At(x, 0.242f), y0, n, 0.008f, hg, 0.004f); foreach (float yy in new[] { y0 - hg / 2, y0 + hg / 2 }) Slab(fine, frame, At(0, 0.14f), yy, n, W + 0.16f, 0.05f, 0.27f);
        string name = s.name; float th = Mathf.Min(0.60f, (W - 0.7f) / name.Length); var fg = Hex(look.fg); for (int k = 0; k < 4; k++) Board(name, th, Q(0, y0 + 0.03f, 0.255f + k * 0.012f), n, k == 3 ? fg : fg * 0.25f + new Color(0, 0, 0, 1), k == 3 ? on ? (pale ? 0.8f : 1.7f) : 0.25f : 0.5f); if (on) { Glow(At(0, 1.1f), Hex(look.lamp), 0.5f, 5.5f); for (float x = -W / 2 + 0.8f; x < W / 2 - 0.4f; x += 1.4f) { fine.Rod(rubber, Q(x, y0 + hg / 2, 0.15f), Q(x, y0 + hg / 2 + 0.22f, 0.55f), 0.012f, -1, 5); Slab(fine, M("FFF0D0", 0.3f, 4), At(x, 0.55f), y0 + hg / 2 + 0.2f, n, 0.14f, 0.04f, 0.09f); } }
        if (s.open && s.food)
        {
            steam.Add(At(-W * 0.3f, 0.5f)); if (s.seed > 0.4f) { Material a = M(s.seed < 0.7f ? "7E2A22" : "2F5A46", 0.12f), b = M("CFC6B0", 0.12f); int k = 0; for (float x = -W / 2; x < W / 2 - 0.05f; x += 0.35f, k++) { float x2 = Mathf.Min(W / 2, x + 0.35f); var m = k % 2 == 0 ? a : b; Face(fine, m, Q(x, 3.02f, 0.05f), Q(x2, 3.02f, 0.05f), Q(x2, 2.72f, 1.05f), Q(x, 2.72f, 1.05f), Vector3.up); Face(fine, m, Q(x, 3.01f, 0.05f), Q(x2, 3.01f, 0.05f), Q(x2, 2.71f, 1.05f), Q(x, 2.71f, 1.05f), Vector3.down); Face(fine, m, Q(x, 2.72f, 1.05f), Q(x2, 2.72f, 1.05f), Q(x2, 2.56f, 1.05f), Q(x, 2.56f, 1.05f), N); Face(fine, m, Q(x, 2.72f, 1.045f), Q(x2, 2.72f, 1.045f), Q(x2, 2.56f, 1.045f), Q(x, 2.56f, 1.045f), -N); } }
            for (int k = 0; k < 4; k++) Stool(Q(-W * 0.42f + k * 0.38f, 0, 0.42f), s.seed < 0.5f ? "B02A24" : "2A5FA8"); if (rng.NextDouble() < 0.6) Stuff("metal_trash_can", Q(W * 0.44f, 0, 0.38f), Rnd(0, 360)); if (rng.NextDouble() < 0.6) Stuff("trashbag", Q(W * 0.32f, 0, 0.34f), Rnd(0, 360));
        }
        else if (s.open && !cars) { if (s == c.market || rng.NextDouble() < 0.6) for (int k = 0; k < (s == c.market ? 6 : 2); k++) Stuff(k % 2 == 0 ? "plastic_crate_01" : "cardboard_box_01", Q(-W * 0.42f + (k % 3) * 0.55f, k > 2 ? 0.34f : 0, 0.40f), face + Rnd(-12, 12)); } else if (!s.open && rng.NextDouble() < 0.5) Stuff("cardboard_box_01", Q(W * 0.35f, 0, 0.4f), Rnd(0, 360));
        if (s.street && rng.NextDouble() < 0.35 && on) { string v = name.Length > 4 ? name.Substring(0, 4) : name; float vh = v.Length * 0.56f + 0.3f, y = 4.7f + vh / 2; var p = At(W / 2, 0.75f); var al = r; Slab(fine, frame, p, y, al, 0.84f, vh + 0.08f, 0.14f); foreach (int k in new[] { 1, -1 }) { Slab(fine, M(look.bg, 0.4f, look.glow * 0.5f + 0.05f), p + al * k * 0.075f, y, al * k, 0.76f, vh, 0.02f); Sign(string.Join("\n", v.ToCharArray()), 0.48f, fg, 2, U(p + al * k * 0.095f, y), Quaternion.LookRotation(-U(al) * k)); } foreach (float q in new[] { -0.3f, 0.3f }) fine.Rod(frame, U(At(W / 2, 0), y + vh * q), U(p, y + vh * q), 0.022f, -1, 6); }
    }
    /// 把一组静止的东西做旧：复制材质再加脏，不影响车和人用的同色材质
    static void Age(GameObject g) { foreach (var q in g.GetComponentsInChildren<MeshRenderer>()) { var m = q.sharedMaterial; if (!m || !m.HasProperty("_Dirt") || m.GetFloat("_Glow") > 1) continue; q.sharedMaterial = new Material(m); q.sharedMaterial.SetFloat("_Dirt", 0.9f); } }
    /// 店里的人：坐着吃的、站着挑东西的
    public readonly List<Person> guests = new List<Person>();
    void Guest(Vector3 p, float yaw, bool sit) { if (guests.Count >= 30) return; string[] all = { "Male_Adult_01", "Male_Adult_02", "Female_Adult_03", "Female_Adult_05" }; string who = all[rng.Next(all.Length)]; Yard.Wait(() => { var g = Person.Make(who, root); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); g.seated = sit; Layer(g.transform, 11); guests.Add(g); }); }
    static Material pane; static Material Pane() => pane ? pane : Yard.Get(() => pane = new Material(Resources.Load<Shader>("Glass")));
    static Bounds Box(GameObject g) { var b = new Bounds(); bool f = true; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; } return b; }
    /// 把卷帘门拉到店面大小
    void Fit(GameObject g, Shop s, float W, float H) { var p = new GameObject("Shutter").transform; p.SetParent(root, false); var f = Resources.Load<GameObject>("Street/rollershutter_door"); g.transform.SetParent(p, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = f.transform.rotation; var b = Box(g); g.transform.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z); p.localScale = new Vector3(W / b.size.x, H / b.size.y, 1); p.SetPositionAndRotation(U(s.wall - s.n * 0.04f), Quaternion.LookRotation(U(s.n))); }
    void Board(string t, float h, Vector3 p, Vector2 n, Color c, float boost) => Sign(t, h, c, boost, p, Quaternion.LookRotation(-U(n)));
    void Stool(Vector3 p, string hex) { var m = M(hex, 0.45f); fine.Prism(m, p + Vector3.up * 0.45f, V(0.28f, 0.03f, 0.28f), 0.95f, 0.95f).Prism(m, p + Vector3.up * 0.41f, V(0.30f, 0.05f, 0.30f), 0.93f, 0.93f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) fine.Rod(m, p + V(x * 0.16f, 0, z * 0.16f), p + V(x * 0.12f, 0.42f, z * 0.12f), 0.018f, -1, 5); fine.Box(m, p + Vector3.up * 0.2f, V(0.26f, 0.02f, 0.02f)).Box(m, p + Vector3.up * 0.2f, V(0.02f, 0.02f, 0.26f)); }

    void Diner(Shop s, float W, float D, float H, Func<float, float, Vector2> At, Func<float, float, float, Vector3> Q, Vector2 n, float face)
    {
        Material wood = M("7A4F2C", 0.45f), steel = M("A9ADB0", 0.65f, 0, 0.7f), red = M("8E2A1E", 0.3f), pot = M("5A5D60", 0.6f, 0, 0.6f), bowl = M("E4E2DA", 0.6f), menu = M("F4DDB0", 0.3f, 1.1f), dark = M("2A2420", 0.3f);
        Slab(fine, steel, At(0, -D + 0.9f), 0.5f, n, W * 0.8f, 0.9f, 0.6f); Slab(fine, wood, At(0, -D + 1.24f), 0.55f, n, W * 0.8f, 1.0f, 0.05f); for (int k = 0; k < 3; k++) { var p = Q(-W * 0.26f + k * W * 0.24f, 0.98f, -D + 0.9f); fine.Rod(pot, p, p + Vector3.up * 0.28f, 0.19f, 0.2f, 14).Rod(dark, p + Vector3.up * 0.281f, p + Vector3.up * 0.285f, 0.17f, -1, 14); }
        int cnt = Mathf.Max(2, (int)(W / 1.2f)); for (int k = 0; k < cnt; k++) { float x = (k - (cnt - 1) / 2f) * W * 0.92f / cnt; Slab(fine, menu, At(x, -D + 0.05f), 2.2f, n, W * 0.92f / cnt - 0.06f, 0.75f, 0.05f); string[] dish = { "鲜肉馄饨 14", "葱油拌面 12", "大排面 22", "生煎四只 10", "酸辣汤 8", "炒年糕 18", "辣肉面 20", "豆浆 4" }; for (int j = 0; j < 3; j++) Board(dish[(k * 3 + j + (int)(s.seed * 50)) % dish.Length], 0.12f, Q(x, 2.42f - j * 0.21f, -D + 0.085f), n, new Color(0.45f, 0.05f, 0.02f), 0.8f); } Slab(fine, red, At(0, -D + 0.03f), 1.72f, n, W, 0.08f, 0.03f);
        for (float o = -0.95f; o > -D + 2.0f; o -= 1.35f) foreach (int k in W > 3.6f ? new[] { -1, 1 } : new[] { 0 }) { float x = k * W * 0.26f; Slab(fine, wood, At(x, o), 0.74f, n, 1.05f, 0.04f, 0.62f); foreach (int a in new[] { -1, 1 }) { fine.Rod(dark, Q(x + a * 0.45f, 0.05f, o - 0.24f), Q(x + a * 0.45f, 0.72f, o - 0.24f), 0.02f, -1, 5).Rod(dark, Q(x + a * 0.45f, 0.05f, o + 0.24f), Q(x + a * 0.45f, 0.72f, o + 0.24f), 0.02f, -1, 5); Stool(Q(x + a * 0.25f, 0.05f, o + 0.48f), "7A4F2C"); Stool(Q(x + a * 0.25f, 0.05f, o - 0.48f), "7A4F2C"); if (rng.NextDouble() < 0.65) { int z = rng.Next(2) * 2 - 1; Guest(Q(x + a * 0.25f, 0.05f, o + z * 0.48f), face + (z > 0 ? 180 : 0), true); } } var p = Q(x + 0.2f, 0.76f, o); fine.Rod(bowl, p, p + Vector3.up * 0.07f, 0.05f, 0.09f, 12); fine.Rod(M("B8322A", 0.4f), Q(x - 0.2f, 0.76f, o), Q(x - 0.2f, 0.90f, o), 0.035f, -1, 10).Rod(wood, Q(x - 0.32f, 0.76f, o + 0.1f), Q(x - 0.32f, 0.94f, o + 0.1f), 0.03f, 0.04f, 8); }
        for (int k = 0; k < 3; k++) { var p = Q(-W * 0.3f + k * W * 0.3f, 0, -1.6f); fine.Rod(dark, p + Vector3.up * 2.35f, p + Vector3.up * H, 0.006f, -1, 4).Prism(M("C8241A", 0.3f, 0.9f), p + Vector3.up * 2.22f, V(0.26f, 0.24f, 0.26f), 0.8f, 0.8f).Prism(M("E0B040", 0.3f), p + Vector3.up * 2.08f, V(0.05f, 0.12f, 0.05f), 1, 1); }
    }

    void Grocery(Shop s, float W, float D, float H, Func<float, float, Vector2> At, Func<float, float, float, Vector3> Q, Vector2 n)
    {
        Material rack = M("C4C7C6", 0.4f), back = M("9FA3A3", 0.3f), cold = M("EAF4FF", 0.4f, 2.2f), dark = M("1E2022", 0.4f); var r = new Vector2(n.y, -n.x);
        // 一排货架：从 a 点沿 d 方向，货朝 f
        void Rack(Vector2 a, Vector2 d, Vector2 f, float len, float top, bool chill)
        {
            var mid = a + d * len / 2; Slab(fine, chill ? cold : back, mid - f * 0.18f, top / 2, f, len, top, 0.03f); for (float y = 0.18f; y < top - 0.15f; y += 0.36f)
            {
                Slab(fine, rack, mid, y, f, len, 0.025f, 0.36f); Slab(fine, M("E9E4D0", 0.3f, 0.2f), mid + f * 0.185f, y, f, len, 0.04f, 0.008f); float x = 0.04f; while (x < len - 0.12f) { float w = Rnd(0.07f, 0.2f), h = Rnd(0.12f, 0.29f); int same = rng.Next(1, 5); string hex = Pack[rng.Next(Pack.Length)], lab = Pack[rng.Next(Pack.Length)]; bool round = rng.NextDouble() < 0.4; for (int k = 0; k < same && x + w < len; k++, x += w + 0.012f) { if (rng.NextDouble() < 0.06) continue; var p = a + d * (x + w / 2) + f * Rnd(0.02f, 0.06f); if (round) { float q = Mathf.Min(w, 0.1f) / 2; var b = U(p, y + 0.013f); fine.Rod(M(hex, 0.6f), b, b + Vector3.up * h * 0.75f, q, -1, 9).Rod(M(lab, 0.4f), b + Vector3.up * h * 0.2f, b + Vector3.up * h * 0.5f, q * 1.03f, -1, 9).Rod(M(hex, 0.6f), b + Vector3.up * h * 0.75f, b + Vector3.up * h, q * 0.8f, q * 0.35f, 9); } else { Slab(fine, M(hex, 0.35f), p, y + 0.013f + h / 2, f, w, h, 0.16f); Slab(fine, M(lab, 0.35f), p + f * 0.081f, y + 0.013f + h * 0.55f, f, w * 0.7f, h * 0.32f, 0.003f); } } x += 0.01f; }
            }
        }
        Rack(At(-W / 2 + 0.2f, -0.6f), -n, r, D - 1.1f, 2.0f, false); Rack(At(W / 2 - 0.2f, -1.6f), -n, -r, D - 2.1f, 2.0f, false); Rack(At(-W / 2 + 0.45f, -D + 0.22f), r, n, W - 0.9f, 2.15f, true); if (W > 4.2f) { Rack(At(-0.35f, -1.5f), -n, -r, D - 2.9f, 1.35f, false); Rack(At(0.05f, -1.5f), -n, r, D - 2.9f, 1.35f, false); }
        Slab(fine, M("6B4A30", 0.4f), At(W / 2 - 0.55f, -1.0f), 0.5f, n, 0.95f, 0.95f, 0.5f); Slab(fine, dark, At(W / 2 - 0.5f, -1.0f), 1.18f, n, 0.36f, 0.26f, 0.05f); Slab(fine, dark, At(W / 2 - 0.5f, -1.0f), 1.0f, n, 0.12f, 0.1f, 0.12f);
    }

    // ───── 树皮 ─────
    void Bark(Vector3 a, Vector3 b, float r0, float r1)
    {
        int N = r0 > 0.15f ? 9 : r0 > 0.05f ? 5 : 3, S = r0 > 0.15f ? 3 : r0 > 0.05f ? 2 : 1; var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x); float L = (b - a).magnitude; int n0 = bark.v.Count; var bend = r0 > 0.05f ? (x * Rnd(-1, 1) + y * Rnd(-1, 1)) * L * 0.05f : Vector3.zero;
        bark.Room(64, 192); for (int j = 0; j <= S; j++) { float t = j / (float)S, r = Mathf.Lerp(r0, r1, t) * (j == 0 && a.y < 0.1f ? 1.35f : 1); var c0 = Vector3.Lerp(a, b, t) + bend * Mathf.Sin(t * Mathf.PI); for (int k = 0; k <= N; k++) { float q = k * 6.2832f / N; var o = x * Mathf.Cos(q) + y * Mathf.Sin(q); float bump = r0 > 0.15f && k < N ? 1 + 0.06f * Mathf.Sin(q * 3 + j) : r0 > 0.15f ? 1 + 0.06f * Mathf.Sin(j) : 1; bark.v.Add(c0 + o * r * bump); bark.n.Add(o); bark.uv.Add(new Vector2(k / (float)N, t * L * 0.45f + a.x)); bark.col.Add(Color.white); } }
        for (int j = 0; j < S; j++) for (int k = 0; k < N; k++) { int p = n0 + j * (N + 1) + k, u = p + N + 1; if (Vector3.Dot(Vector3.Cross(bark.v[p + 1] - bark.v[p], bark.v[u] - bark.v[p]), bark.n[p]) > 0) bark.t.AddRange(new[] { p, p + 1, u, p + 1, u + 1, u }); else bark.t.AddRange(new[] { p, u, p + 1, p + 1, u, u + 1 }); }
    }
    /// 法桐树皮：灰绿底上一块块剥落的浅斑
    static Material barkM, wallM, windowM;
    void BarkDone()
    {
        if (!barkM) Yard.Wait(() => {
        const int S = 256; var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { anisoLevel = 6 }; float P(float x, float y, float f) { float A(float u, float v) => Mathf.PerlinNoise(u * f, v * f); float a = x / S, b = y / S; return Mathf.Lerp(Mathf.Lerp(A(a, b), A(a + 1, b), 1 - a), Mathf.Lerp(A(a, b + 1), A(a + 1, b + 1), 1 - a), 1 - b); }
        var px = new Color[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float a = P(x, y, 7), b = P(x + 90, y + 40, 9), g = P(x, y, 40); var c0 = new Color(0.27f, 0.26f, 0.20f); if (a > 0.52f) c0 = new Color(0.47f, 0.45f, 0.34f); if (b > 0.60f) c0 = new Color(0.62f, 0.59f, 0.47f); if (Mathf.Abs(a - 0.52f) < 0.02f) c0 *= 0.6f; c0 *= 0.78f + 0.4f * g; c0.a = 1; px[x + y * S] = c0; } t.SetPixels(px); t.Apply(); var m = new Material(Resources.Load<Shader>("Prop")) { mainTexture = t }; m.SetFloat("_Gloss", 0.18f); barkM = m; }); bark.Tiles("Bark", barkM, root, Own);
    }

    void Finish()
    {
        Yard.Do(() => { if (!wallM) { var wm = new Material(Resources.Load<Shader>("Wall")); foreach (var (k, f) in new[] { ("_Brick", "brick_wall_006"), ("_Plaster", "plaster_grey_04"), ("_Concrete", "concrete_wall_008") }) { wm.SetTexture(k, Tex(f + "_diff_1k")); wm.SetTexture(k + "N", Tex(f + "_nor_gl_1k")); } wallM = wm; windowM = new Material(Resources.Load<Shader>("Window")); } }); var wm0 = Yard.Get(() => wallM);
        stone.Tiles("Stone", wm0, root, g => { g.GetComponent<MeshFilter>().sharedMesh.RecalculateTangents(); return Own(g); }); panes.Tiles("Panes", windowM, root, Own); Yard.Do(() => Own(clear.Make("Clear", root)));
        // 路边：井盖、配电箱、电线杆上的线
        var d = c.dealer; var al = new Vector2(-d.n.y, d.n.x); int cnt = 0; foreach (var r in c.roads) if (!r.over && r.cls < 5) City.Along(r, 1, (p, dir, t) => { if ((p - d.at).magnitude > Zone || Mathf.Repeat(t, 23) >= 1) return; var s = new Vector2(dir.y, -dir.x); Stuff("water_manhole_cover", U(p + s * 1.4f, 0.004f), Rnd(0, 360)); var o = p + s * (r.half + 1.0f); if (cnt++ % 2 == 0 && c.Free(o) && c.Pavement(o, -s, 0.5f, 2.5f) && !solids.Any(z => (new Vector2(z.x, z.y) - o).magnitude < 2.2f)) { Stuff(cnt % 4 == 1 ? "utility_box_01" : "utility_box_02", U(o), Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg); solids.Add(new Vector3(o.x, o.y, 0.4f)); } });
    }
}
