using System.Linq;
using UnityEngine;

/// 江边第一排的石头老楼：位置和体量来自地图，外形是自己设计的
public partial class World
{
    static readonly float[] RivZ = { -1000, -800, -600, -500, -400, -300, -200, -100, 0, 100, 200, 300, 400, 650 }, RivX = { 1375, 1180, 985, 840, 730, 625, 535, 460, 400, 355, 315, 290, 275, 275 };
    static float River(float z) { for (int i = 1; i < RivZ.Length; i++) if (z < RivZ[i]) return Mathf.Lerp(RivX[i - 1], RivX[i], Mathf.InverseLerp(RivZ[i - 1], RivZ[i], z)); return RivX[RivX.Length - 1]; }
    /// 沿江这一段、离水不远、不是高楼
    bool Waterfront(House h) { var p = new Vector2(h.x, h.z) + c.org; if (p.y < -470 || p.y > 650 || h.h < 14 || h.h > 60 || h.kind == 9 || Mathf.Min(h.w, h.d) < 10) return false; float gap = River(p.y) - p.x; return gap > 20 && gap < 190; }

    void Palace(House h, Walls w, float H, bool near)
    {
        var C = new Vector2(h.x, h.z); Seed(C + Vector2.one * 3); float seed = Rnd(0, 1), kind = Rnd(0.34f, 1); var mark = h.kind == 8 ? Landmark.At(C.x + c.org.x, C.y + c.org.y) : null; if (mark != null) { seed = mark.tone; kind = mark.top == "dome" || mark.top == "clock" || mark.top == "deco" || mark.top == "pyramid" || mark.top == "eaves" || mark.top == "broadway" || mark.top == "hip" || mark.top == "signal" ? 0.9f : 0.5f; } Material stone = Models.Mat(seed < 0.5f ? "A2937A" : "99958C", 0.12f, 0.42f), deep = Models.Mat(seed < 0.5f ? "7F735F" : "77746D", 0.12f, 0.24f), copper = Models.Mat("4E7468", 0.3f, 0.22f, 0.2f), face = Models.Mat("FFF1CF", 0.3f, 1.6f), hand = Models.Mat("1A1A1A", 0.3f); var east = new Vector2(1, 0.25f).normalized; int best = 0; float bd = -9;
        for (int s = 0; s < 4; s++) { var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); float q = Vector2.Dot(n, east); if (q > bd) { bd = q; best = s; } }
        if (mark != null) { var fn = best < 2 ? h.Dir(best == 0 ? 1 : -1, 0) : h.Dir(0, best == 2 ? 1 : -1); Crown(mark, h, fn, best < 2 ? h.d : h.w, best < 2 ? h.w : h.d, H, stone, deep); }
        for (int s = 0; s < 4; s++)
        {
            var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); var al = new Vector2(-n.y, n.x); float W = s < 2 ? h.d : h.w, D = s < 2 ? h.w : h.d; var m = C + n * D / 2; int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.4f)); float bay = W / bays;
            w.Quad(U(m), U(n), W, 0, H, new Color(seed, H / 600, 0, 0.5f), 0); int k0 = w.uv.Count - 4; for (int i = 0; i < 4; i++) { var q = w.uv[k0 + i]; q.x = Mathf.Round(q.x / W) * bays * 3.2f; w.uv[k0 + i] = q; }
            // 檐口三道：底层、柱头、屋顶
            Slab(props, deep, m + n * 0.10f, 0.45f, n, W + 0.3f, 0.9f, 0.24f); Slab(props, stone, m + n * 0.20f, 5.15f, n, W + 0.5f, 0.42f, 0.42f); Slab(props, stone, m + n * 0.32f, H - 2.0f, n, W + 0.9f, 0.38f, 0.66f); Slab(props, deep, m + n * 0.18f, H - 2.42f, n, W + 0.5f, 0.42f, 0.38f); Slab(props, stone, m + n * 0.24f, H - 0.12f, n, W + 0.6f, 0.36f, 0.5f);
            if (!near || !c.Free(m + n * 2)) continue;
            bool front = s == best; float y0 = 5.4f, y1 = H - 2.6f; if (y1 - y0 > 5) for (int i = 0; i <= bays; i++) { var p = m + al * (i * bay - W / 2 + (i == 0 ? 0.35f : i == bays ? -0.35f : 0)); if (front && i > 0 && i < bays && kind < 0.75f) { var o = p + n * 0.42f; props.Rod(stone, U(o, y0 + 0.4f), U(o, y1 - 0.45f), 0.40f, 0.34f, 10); Slab(props, deep, o, y0 + 0.2f, n, 1.0f, 0.4f, 0.9f); Slab(props, stone, o, y1 - 0.22f, n, 1.0f, 0.44f, 0.9f); } else Slab(props, stone, p + n * 0.10f, (y0 + y1) / 2, n, 0.62f, y1 - y0, 0.22f); }
            // 女儿墙上的栏杆
            for (float x = -W / 2 + 0.3f; x < W / 2; x += 0.55f) Slab(props, stone, m + al * x + n * 0.05f, H + 0.42f, n, 0.18f, 0.72f, 0.18f); Slab(props, stone, m + n * 0.05f, H + 0.86f, n, W + 0.2f, 0.16f, 0.34f);
            if (!front) { continue; }
            // 大门：台阶、门洞、雨棚
            for (int k = 0; k < 3; k++) Slab(props, deep, m + n * (0.9f - k * 0.3f), 0.08f + k * 0.15f, n, 5.2f - k * 0.5f, 0.16f, 1.8f - k * 0.6f); Slab(props, hand, m + n * 0.13f, 2.2f, n, 2.7f, 3.5f, 0.1f); Slab(props, stone, m + n * 0.35f, 4.3f, n, 4.0f, 0.5f, 0.8f); foreach (int k in new[] { -1, 1 }) props.Rod(stone, U(m + al * k * 1.7f + n * 0.55f, 0.4f), U(m + al * k * 1.7f + n * 0.55f, 4.1f), 0.28f, 0.24f, 10);
            for (float x = -W / 2 + 3; x < W / 2; x += 6) Glow(m + al * x + n * 1.2f, new Color(1, 0.70f, 0.36f), 0.55f, 9);
            if (mark != null) continue; var N = U(n); var R = U(al);
            if (kind < 0.34f)
            {
                // 钟楼：方座、钟面、鼓座、铜绿穹顶
                var t = m - n * 4.2f + al * (seed < 0.4f ? 0 : (seed < 0.7f ? 1 : -1) * Mathf.Max(0, W / 2 - 4.5f)); float b = Mathf.Clamp(H * 0.30f, 6, 11); for (int q = 0; q < 4; q++) { var v = q == 0 ? n : q == 1 ? al : q == 2 ? -n : -al; Slab(props, stone, t + v * 2.9f, H + b / 2, v, 6, b, 0.3f); Slab(props, deep, t + v * 3.05f, H + b, v, 6.6f, 0.5f, 0.6f); var o = U(t + v * 3.08f, H + b * 0.62f); props.Rod(face, o, o + U(v) * 0.10f, 1.35f, -1, 24); var up = o + U(v) * 0.13f; var side = Vector3.Cross(Vector3.up, U(v)); props.Rod(hand, up, up + Vector3.up * 1.0f, 0.05f, -1, 4).Rod(hand, up, up + side * 0.68f, 0.065f, -1, 4); }
                var top = U(t, H + b); props.Rod(stone, top, top + Vector3.up * 2.2f, 2.5f, 2.4f, 16); float r = 2.7f, y = 2.2f; for (int k = 0; k < 6; k++) { float a0 = k * 15 * Mathf.Deg2Rad, a1 = (k + 1) * 15 * Mathf.Deg2Rad; props.Rod(copper, top + Vector3.up * (y + r * Mathf.Sin(a0)), top + Vector3.up * (y + r * Mathf.Sin(a1)), r * Mathf.Cos(a0), Mathf.Max(0.05f, r * Mathf.Cos(a1)), 16); } props.Rod(copper, top + Vector3.up * (y + r), top + Vector3.up * (y + r + 3.4f), 0.16f, 0.03f, 6);
            }
            else if (kind < 0.62f)
            {
                // 三角山花
                float half = Mathf.Min(W * 0.28f, 9), rise = half * 0.38f; Vector3 o = U(m + n * 0.45f, H + 0.95f), A = o - R * half, B = o + R * half, T = o + Vector3.up * rise, back = -N * 1.6f; props.Poly(stone, A, B, T).Poly(stone, B, A, T).Poly(deep, A, T, T + back, A + back).Poly(deep, A + back, T + back, T, A).Poly(deep, T, B, B + back, T + back).Poly(deep, T + back, B + back, B, T); props.Rod(stone, A, T, 0.2f, -1, 6).Rod(stone, B, T, 0.2f, -1, 6);
            }
            else { Slab(props, stone, m - n * 1.4f, H + 1.9f, n, W * 0.5f, 3.4f, 2.4f); Slab(props, deep, m - n * 1.2f, H + 3.7f, n, W * 0.5f + 0.6f, 0.35f, 2.9f); }
        }
    }

    /// 江边步道：花坛、长椅、第二排树
    void Promenade(Material trunk, Walls leaves)
    {
        Material curb = Models.Mat("8B8780", 0.15f), soil = Models.Mat("2E241B", 0.05f), wood = Models.Mat("6A4A30", 0.3f), iron = Models.Mat("26292C", 0.4f); string[] green = { "2F4A22", "3B5A2A", "466630" }, bloom = { "B8372F", "D9A53A", "C9C3D6", "B25A86" };
        bool Ok(Vector2 p, float r) { int k = City.Index(p); if (k < 0 || c.cell[k] != 2 || c.Wall(p, 4) < r) return false; for (int i = 0; i < 6; i++) { int q = City.Index(p + new Vector2(Mathf.Cos(i * 1.047f), Mathf.Sin(i * 1.047f)) * 3.4f); if (q < 0 || c.cell[q] != 2) return false; } return !solids.Any(z => (new Vector2(z.x, z.y) - p).magnitude < r + z.z + 0.6f); }
        for (int i = -34; i <= 46; i++)
        {
            float z = i * 14; var a = new Vector2(River(z), z); var t = (new Vector2(River(z + 14), z + 14) - a).normalized; var w = new Vector2(t.y, -t.x); a -= c.org; Seed(a + c.org); float yaw = Mathf.Atan2(w.x, w.y) * Mathf.Rad2Deg; var turn = Quaternion.Euler(0, yaw, 0);
            void Block(Material m, Vector2 p, float y, Vector3 size) => Slab(props, m, p, y, w, size.x, size.y, size.z);
            foreach (float back in new[] { 13f, 27f, 41f })
            {
                var p = a - w * back; if (back == 13f) { foreach (float o in new[] { -3f, 4f }) { var b = p + t * o; if (!Ok(b, 0.7f)) continue; Block(wood, b, 0.45f, V(1.7f, 0.06f, 0.46f)); Block(wood, b - w * 0.24f, 0.74f, V(1.7f, 0.36f, 0.05f)); foreach (int k in new[] { -1, 1 }) Block(iron, b + t * k * 0.7f, 0.22f, V(0.06f, 0.44f, 0.42f)); solids.Add(new Vector3(b.x, b.y, 0.6f)); } continue; }
                if (!Ok(p, 1.6f)) continue; Block(curb, p + w * 1.2f, 0.22f, V(8.4f, 0.44f, 0.22f)); Block(curb, p - w * 1.2f, 0.22f, V(8.4f, 0.44f, 0.22f)); foreach (int k in new[] { -1, 1 }) Block(curb, p + t * k * 4.1f, 0.22f, V(0.22f, 0.44f, 2.6f)); Block(soil, p, 0.17f, V(8f, 0.34f, 2.3f));
                string fl = bloom[rng.Next(4)]; for (int k = 0; k < 46; k++) { var q = p + t * Rnd(-3.8f, 3.8f) + w * Rnd(-1, 1); float r = Rnd(0.22f, 0.42f); props.Prism(Models.Mat(green[rng.Next(3)], 0.05f), U(q, 0.36f + r * 0.4f), V(r * 2, r * 1.3f, r * 2), 0.45f, 0.45f); if (k % 3 == 0) props.Prism(Models.Mat(fl, 0.1f), U(q + new Vector2(0.1f, 0.05f), 0.42f + r), V(0.13f, 0.09f, 0.13f), 0.6f, 0.6f); }
                for (int k = -2; k <= 2; k++) { var q = p + t * k * 1.8f; solids.Add(new Vector3(q.x, q.y, 1.2f)); } Tree(p, trunk, leaves);
            }
        }
    }
}
