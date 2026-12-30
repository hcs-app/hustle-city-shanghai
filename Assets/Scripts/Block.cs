using System.Linq;
using UnityEngine;

/// 普通街道的轻量细节：窗的位置按外墙着色器同一套算法算出来，凸出来的东西正好对上窗
public partial class World
{
    static float Fr(float x) => x - Mathf.Floor(x);
    /// 单面竖条，两个三角形
    void Bar(Material m, Vector2 p, float y0, float y1, Vector2 n, float w) { Vector3 r = Vector3.Cross(Vector3.up, U(n)) * w / 2, a = U(p, y0), b = U(p, y1); Face(fine, m, a - r, a + r, b + r, b - r, U(n)); }

    void Dress(Vector2 C, Vector2 n, float W, float D, float H, float seed, float u0, bool shop)
    {
        var m = C + n * D / 2; if (!c.Free(m + n * 1.6f)) return; var r = new Vector2(n.y, -n.x); float cw = Mathf.Lerp(2.5f, 3.5f, Fr(seed * 7.13f)), hw = Mathf.Lerp(0.22f, 0.34f, Fr(seed * 3.7f)) * cw, hh = Mathf.Lerp(0.27f, 0.34f, Fr(seed * 5.1f)) * 3.1f, low = shop ? 4.4f : 0.7f; float style = Fr(seed * 31.3f); bool balc = style > 0.42f && H > 13; float cage = style < 0.55f ? 0.34f : 0.05f, hood = Fr(seed * 17.9f) < 0.5f ? 0.45f : 0.06f;
        Material sill = Models.Mat(seed < 0.5f ? "A39C90" : "8C877E", 0.15f), iron = Models.Mat("8F9496", 0.5f, 0, 0.5f), rust = Models.Mat("5A4030", 0.2f), white = Models.Mat("CFCFC8", 0.3f), dark = Models.Mat("1B1D1F", 0.3f), tin = Models.Mat(new[] { "3F6E8C", "4E7A57", "8A8E90" }[(int)(style * 2.99f)], 0.3f), pot = Models.Mat("8A4A30", 0.15f), leaf = Models.Mat("3D5A2A", 0.05f), pipe = Models.Mat("8E8A80", 0.25f);
        for (int i = Mathf.CeilToInt(u0 / cw); (i + 1) * cw <= u0 + W; i++)
        {
            float s = (i + 0.5f) * cw - u0 - W / 2; for (int f = 0; f < 7; f++)
            {
                float my = (f + 0.55f) * 3.1f, y0 = my - hh, y1 = my + hh; if (y0 < low || y1 > H - 1) continue; var p = m + r * s; float id = Rnd(0, 1), q2 = Rnd(0, 1);
                Slab(fine, sill, p + n * 0.09f, y0 - 0.05f, n, hw * 2 + 0.22f, 0.09f, 0.18f);
                if (balc && f > 0 && (i & 1) == 0)
                {
                    float yb = y0 - 0.62f, bw = hw * 2 + 0.75f; Slab(fine, sill, p + n * 0.55f, yb, n, bw, 0.13f, 1.1f); bool closed = Fr(id * 5.3f) < 0.5f; var pan = seed < 0.4f ? sill : tin; Slab(fine, pan, p + n * 1.05f, yb + 0.5f, n, bw, 0.9f, 0.07f); foreach (int z in new[] { -1, 1 }) Slab(fine, pan, p + r * z * bw / 2 + n * 0.53f, yb + 0.5f, r * z, 1.04f, 0.9f, 0.06f);
                    if (closed) { var gl = Models.Mat("3A4A50", 0.85f); Slab(fine, gl, p + n * 1.05f, yb + 1.62f, n, bw, 1.34f, 0.04f); foreach (int z in new[] { -1, 1 }) Slab(fine, gl, p + r * z * bw / 2 + n * 0.53f, yb + 1.62f, r * z, 1.04f, 1.34f, 0.04f); for (int j = 0; j <= 4; j++) Bar(white, p + r * (j / 4f - 0.5f) * (bw - 0.05f) + n * 1.08f, yb + 0.95f, yb + 2.3f, n, 0.05f); Slab(fine, white, p + n * 0.56f, yb + 2.33f, n, bw + 0.1f, 0.08f, 1.16f); }
                    else if (q2 < 0.6f) for (float x = -hw; x < hw; x += 0.5f) { var cl = Models.Mat(new[] { "D8D3C8", "8FA9C4", "B5534A", "3C4B63", "C9B26A" }[rng.Next(5)], 0.05f); Slab(fine, cl, p + r * x + n * 0.8f, yb + 1.55f, n, 0.36f, Rnd(0.5f, 0.8f), 0.02f); } continue;
                }
                if (f > 0 && id < cage)
                {
                    var g = id < cage * 0.4f ? rust : iron; const float o = 0.40f; int k = Mathf.Max(5, Mathf.RoundToInt(hw * 2 / 0.19f)); for (int j = 0; j <= k; j++) Bar(g, p + r * (j / (float)k - 0.5f) * (hw * 2 + 0.1f) + n * o, y0 - 0.08f, y1 + 0.08f, n, 0.022f);
                    foreach (float yy in new[] { y0 - 0.08f, my, y1 + 0.08f }) Slab(fine, g, p + n * o, yy, n, hw * 2 + 0.12f, 0.03f, 0.025f); foreach (int z in new[] { -1, 1 }) for (int j = 0; j < 3; j++) Bar(g, p + r * z * (hw + 0.05f) + n * (0.08f + j * 0.14f), y0 - 0.08f, y1 + 0.08f, r * z, 0.022f);
                    Slab(fine, tin, p + n * 0.22f, y1 + 0.12f, n, hw * 2 + 0.2f, 0.03f, 0.48f); if (q2 < 0.6f) for (float x = -hw + 0.2f; x < hw; x += 0.45f) { var t = U(p + r * x + n * 0.24f, y0); fine.Prism(pot, t + Vector3.up * 0.02f, V(0.17f, 0.16f, 0.17f), 1.2f, 1.2f).Prism(leaf, t + Vector3.up * 0.23f, V(0.26f, 0.26f, 0.26f), 0.5f, 0.5f); }
                }
                else if (f > 0 && q2 < hood) { Vector3 a = U(p - r * (hw + 0.12f), y1 + 0.34f), b = U(p + r * (hw + 0.12f), y1 + 0.34f), o = U(n) * 0.55f + Vector3.down * 0.26f; Face(fine, tin, a, b, b + o, a + o, Vector3.up); Face(fine, tin, a, b, b + o, a + o, Vector3.down); }
                if (f > 0 && Fr(id * 7.7f) < 0.42f && cw - hw * 2 > 0.8f)
                {
                    // 空调外机：箱体、风扇、支架、软管
                    var e = p + r * cw / 2 + n * 0.24f; Slab(fine, white, e, y0 + 0.28f, n, 0.78f, 0.54f, 0.30f); var ce = U(e + n * 0.157f - r * 0.1f, y0 + 0.28f); var R = U(r); var fan = new Vector3[10]; for (int j = 0; j < 10; j++) fan[j] = ce + (R * Mathf.Cos(j * 0.6283f) + Vector3.up * Mathf.Sin(j * 0.6283f)) * 0.20f; if (Vector3.Dot(Vector3.Cross(fan[1] - fan[0], fan[2] - fan[0]), U(n)) < 0) System.Array.Reverse(fan); fine.Poly(dark, fan);
                    foreach (int z in new[] { -1, 1 }) Slab(fine, rust, e + r * z * 0.26f - n * 0.03f, y0 - 0.02f, n, 0.04f, 0.04f, 0.42f); Bar(white, e + r * 0.44f - n * 0.21f, y0 - 1.0f, y0 + 0.3f, n, 0.05f);
                }
            }
        }
        // 楼层腰线、落水管、墙上的电线
        if (H > 7) foreach (float s in new[] { -W / 2 + 0.3f, W / 2 - 0.3f }) if (rng.NextDouble() < 0.6) { var p = m + r * s + n * 0.08f; fine.Rod(pipe, U(p, 0.05f), U(p, H), 0.05f, -1, 6); for (float y = 1.2f; y < H; y += 3.1f) Slab(fine, rust, p, y, n, 0.16f, 0.04f, 0.13f); }
        if (H > 5 && W > 5) for (int k = 0; k < 3; k++) { float y = 4.38f + k * 0.06f; var last = U(m - r * W / 2 + n * 0.06f, y); for (float s = -W / 2 + 1.6f; s < W / 2 + 1.6f; s += 1.6f) { var q = U(m + r * Mathf.Min(s, W / 2) + n * 0.06f, y - Rnd(0, 0.10f)); fine.Rod(dark, last, q, 0.013f, -1, 3); last = q; } }
        if (!shop && rng.NextDouble() < 0.7) Slab(fine, white, m + r * Rnd(-0.3f, 0.3f) * W + n * 0.1f, 1.45f, n, 0.55f, 0.75f, 0.2f);
    }

    /// 普通店面补的东西：雨棚、门框、台阶、立牌
    void Front2(Shop s, string bg)
    {
        var n = s.n; var r = new Vector2(n.y, -n.x); float W = s.width; Material frame = Models.Mat("33363A", 0.5f, 0, 0.4f), step = Models.Mat("8A867D", 0.15f), pale = Models.Mat("D8D2C2", 0.1f), col = Models.Mat(bg, 0.15f), board = Models.Mat("23282A", 0.2f), chalk = Models.Mat("E8E2D0", 0.1f);
        Slab(fine, step, s.wall + n * 0.32f, 0.06f, n, W, 0.12f, 0.5f); if (s.open) { int k = Mathf.Max(2, Mathf.RoundToInt(W / 1.2f)); for (int i = 0; i <= k; i++) Slab(fine, frame, s.wall + r * ((i / (float)k - 0.5f) * (W - 0.12f)) + n * 0.17f, 1.5f, n, 0.06f, 2.85f, 0.07f); Slab(fine, frame, s.wall + n * 0.17f, 2.25f, n, W - 0.1f, 0.06f, 0.07f); Slab(fine, frame, s.wall + r * W * 0.08f + n * 0.23f, 1.1f, n, 0.03f, 0.5f, 0.04f); }
        if (Fr(s.seed * 13.7f) < 0.45f) { int k = Mathf.Max(4, Mathf.RoundToInt(W / 0.4f)); for (int i = 0; i < k; i++) { Vector2 a = s.wall + r * ((i / (float)k - 0.5f) * W), b = s.wall + r * (((i + 1) / (float)k - 0.5f) * W); var m = i % 2 == 0 ? col : pale; Vector3 a0 = U(a + n * 0.4f, 3.0f), b0 = U(b + n * 0.4f, 3.0f), a1 = U(a + n * 1.45f, 2.62f), b1 = U(b + n * 1.45f, 2.62f), d = Vector3.down * 0.2f; Face(fine, m, a0, b0, b1, a1, Vector3.up); Face(fine, m, a0, b0, b1, a1, Vector3.down); Face(fine, m, a1, b1, b1 + d, a1 + d, U(n)); Face(fine, m, a1, b1, b1 + d, a1 + d, -U(n)); } }
        if (s.open && Fr(s.seed * 41.3f) < 0.35f) { var p = s.wall + r * (W / 2 - 0.4f) + n * 1.5f; foreach (int z in new[] { 1, -1 }) { Slab(fine, board, p + n * z * 0.14f, 0.5f, n * z, 0.55f, 0.95f, 0.03f); for (int i = 0; i < 4; i++) Slab(fine, chalk, p + n * z * 0.16f, 0.78f - i * 0.15f, n * z, 0.40f - (i % 2) * 0.12f, 0.03f, 0.01f); } }
    }

    /// 人行道上靠马路一侧的小东西
    void Kerbside()
    {
        Material bin = Models.Mat("2F6B4A", 0.35f), bin2 = Models.Mat("3A5F8F", 0.35f), steel = Models.Mat("9A9FA2", 0.5f, 0, 0.6f), box = Models.Mat("7C8A82", 0.3f), red = Models.Mat("A8241C", 0.4f), yellow = Models.Mat("C99A2A", 0.3f), dark = Models.Mat("26292C", 0.3f), paper = Models.Mat("D8D3C6", 0.1f);
        foreach (var road in c.roads) if (!road.over && road.cls < 6) City.Along(road, 1, (p, d, t) =>
        {
            if (t < 9 || t > road.len - 9 || Mathf.Repeat(t, 8) >= 1) return; var s = new Vector2(d.y, -d.x); foreach (int q in new[] { 1, -1 })
            {
                var o = p + s * q * (road.half + 0.75f); Seed(o + Vector2.one * 5); float k = Rnd(0, 1); int id = City.Index(o); if (k > 0.62f || id < 0 || c.cell[id] != 2 || !c.Pavement(o, -s * q, 0.5f, 3.5f) || c.Wall(o, 2) < 1.4f || c.Roof(o, 0.6f, 2.5f) || solids.Any(z => (new Vector2(z.x, z.y) - o).sqrMagnitude < 2.2f) || c.shops.Any(z => (z.at - o).sqrMagnitude < 2) || c.doors.Any(z => (z.at - o).sqrMagnitude < 3)) continue; var n = -s * q; float R = 0.35f;
                if (k < 0.13f) { foreach (int z in new[] { -1, 1 }) { var e = o + d * z * 0.27f; Slab(fine, z < 0 ? bin : bin2, e, 0.5f, -n, 0.5f, 0.9f, 0.42f); Slab(fine, z < 0 ? bin : bin2, e, 0.5f, n, 0.5f, 0.9f, 0.42f); Slab(fine, dark, e - n * 0.215f, 0.78f, -n, 0.32f, 0.12f, 0.01f); } Slab(fine, steel, o, 1.0f, n, 1.12f, 0.07f, 0.5f); }
                else if (k < 0.23f) { Slab(fine, box, o, 0.62f, n, 0.95f, 1.24f, 0.42f); Slab(fine, box, o, 0.62f, -n, 0.95f, 1.24f, 0.42f); Slab(fine, dark, o - n * 0.215f, 0.62f, -n, 0.015f, 1.1f, 0.01f); for (int z = 0; z < 3; z++) Slab(fine, paper, o - n * 0.218f + d * Rnd(-0.32f, 0.32f), Rnd(0.5f, 1.0f), -n, 0.16f, 0.22f, 0.006f); R = 0.5f; }
                else if (k < 0.29f) { fine.Rod(red, U(o), U(o, 0.62f), 0.10f, 0.09f, 8).Rod(red, U(o, 0.62f), U(o, 0.74f), 0.12f, 0.04f, 8).Rod(red, U(o - d * 0.18f, 0.45f), U(o + d * 0.18f, 0.45f), 0.055f, -1, 6); R = 0.2f; }
                else if (k < 0.45f) { for (int z = -1; z <= 1; z++) { var e = o + d * z * 1.3f; if (!c.Free(e) || c.Kerb(e) < 0.25f) continue; fine.Rod(steel, U(e), U(e, 0.85f), 0.055f, -1, 7).Rod(yellow, U(e, 0.62f), U(e, 0.74f), 0.058f, -1, 7); solids.Add(new Vector3(e.x, e.y, 0.12f)); } continue; }
                else { foreach (int z in new[] { -1, 1 }) fine.Rod(steel, U(o + d * z * 0.45f), U(o + d * z * 0.45f, 0.8f), 0.028f, -1, 6); fine.Rod(steel, U(o - d * 0.45f, 0.8f), U(o + d * 0.45f, 0.8f), 0.028f, -1, 6); R = 0.3f; }
                solids.Add(new Vector3(o.x, o.y, R));
            }
        });
    }
}
