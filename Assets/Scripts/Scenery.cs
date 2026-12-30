using System.Linq;
using UnityEngine;

/// 街区性格：按楼在上海的绝对位置决定风格。这里先做外滩后面的老街
public partial class World
{
    /// 对比照片用：-plain 时全部按老样子
    public static bool Plain;
    /// 外滩后面几条街里的多层老楼（沿江第一排归 Waterfront 管）
    bool Backstreet(House h) { if (Plain || h.kind >= 8 || h.h < 8 || h.h > 42 || Mathf.Min(h.w, h.d) < 7) return false; var p = new Vector2(h.x, h.z) + c.org; return p.y > -330 && p.y < 520 && p.x > -300 && p.x < River(p.y) - 20; }

    /// 和外墙着色器里挑石色的规则一致：0 暖石 1 灰水刷石 2 浅灰 3 清水砖
    static int Tone(float seed) { float v = Fr(seed * 5.7f); return v < 0.28f ? 0 : v < 0.55f ? 1 : v < 0.82f ? 2 : 3; }

    /// 后街的石头楼：勒脚、壁柱、腰线、檐口、女儿墙、门洞、壁灯；比江边那排朴素
    void Stone(House h, Walls w, float H, bool near)
    {
        var C = new Vector2(h.x, h.z); Seed(C + Vector2.one * 7); float seed = Rnd(0, 1), kind = Rnd(0, 1); int tone = Tone(seed); Material stone = Models.Mat(new[] { "9A8C75", "87878A", "B3AFA4", "A89C88" }[tone], 0.12f), deep = Models.Mat(new[] { "766A58", "646567", "8A877E", "7A7062" }[tone], 0.12f), iron = Models.Mat("23282A", 0.35f), wood = Models.Mat(kind < 0.5f ? "3E2A1E" : "24382F", 0.3f), lamp = Models.Mat("FFE2B0", 0.3f, 2);
        for (int s = 0; s < 4; s++)
        {
            var n = s < 2 ? h.Dir(s == 0 ? 1 : -1, 0) : h.Dir(0, s == 2 ? 1 : -1); var al = new Vector2(-n.y, n.x); float W = s < 2 ? h.d : h.w, D = s < 2 ? h.w : h.d; var m = C + n * D / 2; int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.4f)); float bay = W / bays;
            var mine = c.shops.Where(q => q.street && Vector2.Dot(q.n, n) > 0.9f && Mathf.Abs(Vector2.Dot(q.wall - m, n)) < 1 && Mathf.Abs(Vector2.Dot(q.wall - m, al)) < W / 2 + 1).ToList(); bool shop = mine.Count > 0;
            w.Quad(U(m), U(n), W, 0, H, new Color(seed, H / 600, shop ? 1 : 0, 0.65f), 0); int k0 = w.uv.Count - 4; for (int i = 0; i < 4; i++) { var q = w.uv[k0 + i]; q.x = Mathf.Round(q.x / W) * bays * 3.2f; w.uv[k0 + i] = q; }
            Slab(props, stone, m + n * 0.24f, H - 1.0f, n, W + 0.7f, 0.34f, 0.5f); Slab(props, deep, m + n * 0.14f, H - 1.34f, n, W + 0.4f, 0.32f, 0.3f); Slab(props, stone, m + n * 0.02f, H + 0.35f, n, W + 0.1f, 0.9f, 0.3f);
            if (!near || !c.Free(m + n * 1.6f)) continue;
            Slab(fine, stone, m + n * 0.14f, 4.85f, n, W + 0.3f, 0.32f, 0.3f); if (!shop) Slab(fine, deep, m + n * 0.08f, 0.4f, n, W + 0.16f, 0.8f, 0.18f);
            if (H > 11 && kind < 0.7f) for (int i = 0; i <= bays; i++) { if (kind > 0.35f && i > 0 && i < bays && i % 2 == 1) continue; var p = m + al * (i * bay - W / 2 + (i == 0 ? 0.3f : i == bays ? -0.3f : 0)); Slab(fine, stone, p + n * 0.08f, (5 + H - 1.5f) / 2, n, 0.5f, H - 6.5f, 0.17f); }
            // 窗台；第二层隔间挑出小铁栏杆
            for (int i = 0; i < bays; i++) { var p = m + al * ((i + 0.5f) * bay - W / 2); for (int f = 1; (f + 1) * 4.3f < H - 1; f++) { float y = f * 4.3f + 0.80f; Slab(fine, stone, p + n * 0.1f, y, n, bay * 0.56f, 0.12f, 0.24f); Slab(fine, stone, p + n * 0.09f, y + 3.02f, n, bay * 0.56f, 0.22f, 0.18f); foreach (int z in new[] { -1, 1 }) Slab(fine, stone, p + al * z * bay * 0.245f + n * 0.07f, y + 1.45f, n, 0.14f, 2.75f, 0.14f); if (f == 1 && kind > 0.4f && i % 2 == 0) { Slab(fine, deep, p + n * 0.36f, y - 0.05f, n, bay * 0.62f, 0.12f, 0.72f); Slab(fine, iron, p + n * 0.68f, y + 0.82f, n, bay * 0.62f, 0.05f, 0.05f); for (float x = -bay * 0.3f; x <= bay * 0.3f; x += 0.16f) Bar(iron, p + al * x + n * 0.68f, y, y + 0.82f, n, 0.03f); } } }
            // 十来栋里有一栋在修：脚手架和围挡，只搭在没有店面的一侧
            if (!shop && Fr(seed * 31.7f) < 0.09f) { Material pipe = Models.Mat("8A8F92", 0.45f, 0, 0.5f), panel = Models.Mat("C9CCCB", 0.3f), band = Models.Mat("2F6FA3", 0.3f); Slab(fine, panel, m + n * 0.95f, 1.1f, n, W, 2.2f, 0.06f); Slab(fine, band, m + n * 0.99f, 0.3f, n, W, 0.5f, 0.02f); for (float x = -W / 2; x <= W / 2; x += 2.2f) props.Rod(pipe, U(m + al * x + n * 0.85f, 0), U(m + al * x + n * 0.85f, H + 0.8f), 0.03f, -1, 4); for (float y = 2.4f; y < H + 1; y += 2) { props.Rod(pipe, U(m - al * W / 2 + n * 0.85f, y), U(m + al * W / 2 + n * 0.85f, y), 0.03f, -1, 4); Slab(fine, deep, m + n * 0.5f, y - 0.08f, n, W, 0.05f, 0.6f); } }
            // 大门：避开店面
            float dx = Mathf.Round((Rnd(0.2f, 0.8f) - 0.5f) * bays) * bay; var g = m + al * dx; if (Mathf.Abs(dx) + 1.5f < W / 2 && !mine.Any(q => Mathf.Abs(Vector2.Dot(q.wall - g, al)) < q.width / 2 + 1.5f)) { Slab(fine, stone, g + n * 0.12f, 1.85f, n, 2.7f, 3.7f, 0.24f); Slab(fine, wood, g + n * 0.20f, 1.5f, n, 1.7f, 2.9f, 0.12f); Slab(fine, iron, g + n * 0.27f, 1.5f, n, 0.04f, 2.9f, 0.03f); Slab(fine, deep, g + n * 0.40f, 3.8f, n, 3.1f, 0.26f, 0.8f); Slab(fine, deep, g + n * 0.35f, 0.07f, n, 2.4f, 0.14f, 0.7f); }
            for (float x = -W / 2 + 2.4f; x < W / 2 - 1; x += 9) { var p = m + al * x; Slab(fine, iron, p + n * 0.22f, 4.3f, n, 0.07f, 0.07f, 0.4f); fine.Prism(iron, U(p + n * 0.42f, 4.28f), V(0.26f, 0.1f, 0.26f), 0.3f, 0.3f).Prism(lamp, U(p + n * 0.42f, 4.09f), V(0.13f, 0.26f, 0.13f), 1.5f, 1.5f).Prism(iron, U(p + n * 0.42f, 3.94f), V(0.1f, 0.04f, 0.1f), 1, 1); Glow(p + n * 1.1f, new Color(1, 0.72f, 0.40f), 0.35f, 6); }
        }
        props.Poly(Models.Mat("3A3B3E", 0.1f), U(h.World(-h.w / 2, -h.d / 2), H), U(h.World(-h.w / 2, h.d / 2), H), U(h.World(h.w / 2, h.d / 2), H), U(h.World(h.w / 2, -h.d / 2), H));
    }
}
