using System.Linq;
using UnityEngine;

/// 外滩：每栋老楼的位置、朝向、占地来自公开地图（OpenStreetMap），屋顶造型照各自的特征做
public class Landmark
{
    public string no, top; public float x, z, w, d, r, h, tone;
    public Landmark(string no, float x, float z, float w, float d, float r, float h, float tone, string top) { this.no = no; this.x = x; this.z = z; this.w = w; this.d = d; this.r = r; this.h = h; this.tone = tone; this.top = top; }
    // tone 小于 0.5 是暖色石头，大于是灰石头
    public static readonly Landmark[] Bund = {
        new Landmark("1 亚细亚大楼", 341, -60.5f, 39.7f, 40.3f, 0.293f, 32, 0.7f, "attic"), new Landmark("2 上海总会", 321, -24.3f, 55.6f, 36.8f, 0.287f, 25, 0.8f, "twin"), new Landmark("3 有利大楼", 298.7f, 7.4f, 72.5f, 30.9f, 0.339f, 31, 0.6f, "corner"), new Landmark("5 日清大楼", 280.8f, 42.8f, 61.3f, 25.1f, 0.341f, 29, 0.75f, "attic"), new Landmark("6 通商银行", 273.4f, 73.8f, 39, 38.1f, 0.429f, 21, 0.65f, "gables"), new Landmark("7 电报大楼", 264.5f, 117.8f, 24, 29.3f, 0.427f, 22, 0.55f, "slate"), new Landmark("9 招商局", 248.4f, 150.5f, 18.6f, 29.8f, 0.314f, 15, 0.2f, "pediment"),
        new Landmark("12 汇丰银行", 207, 218, 60, 84, 0.17f, 29, 0.3f, "dome"), new Landmark("13 海关大楼", 215.5f, 290.3f, 23.4f, 36.4f, 0.114f, 38, 0.72f, "clock"), new Landmark("14 交通银行", 197.9f, 336.1f, 60.8f, 28.3f, 0.244f, 30, 0.85f, "deco"), new Landmark("15 华俄道胜", 196.8f, 396.5f, 42.5f, 34.7f, 0.241f, 22, 0.6f, "attic"), new Landmark("16 台湾银行", 189.4f, 432.3f, 50.5f, 18.4f, 0.277f, 19, 0.8f, "plain"), new Landmark("17 字林大楼", 184.6f, 453.7f, 53.2f, 17.3f, 0.298f, 38, 0.7f, "turrets"), new Landmark("18 麦加利银行", 177.9f, 483, 60.1f, 30.9f, 0.284f, 24, 0.6f, "plain"), new Landmark("19 汇中饭店", 160.3f, 510.5f, 90.7f, 27.6f, 0.217f, 27, 0.1f, "kiosks"),
        new Landmark("20 沙逊大厦", 184, 567, 46, 27, 0.21f, 55, 0.9f, "pyramid"), new Landmark("23 中国银行", 199.4f, 610.2f, 20.1f, 28, -0.121f, 58, 0.65f, "eaves"), new Landmark("24 横滨正金", 180.5f, 654.2f, 72, 44.3f, -0.147f, 27, 0.75f, "attic"), new Landmark("26 扬子大楼", 205.2f, 667, 34, 18.5f, -0.13f, 28, 0.6f, "corner"), new Landmark("27 怡和洋行", 204, 708, 49.5f, 53.3f, -0.12f, 31, 0.8f, "attic"), new Landmark("28 格林邮船", 200, 761.4f, 68.3f, 31.8f, -0.009f, 29, 0.7f, "lantern"), new Landmark("29 东方汇理", 200.6f, 781.3f, 67, 22.1f, -0.016f, 19, 0.4f, "pediment"),
        new Landmark("33 英领馆", 102.9f, 920.5f, 49.4f, 42.4f, 0.391f, 10, 0.9f, "hip"), new Landmark("上海大厦", 220.8f, 1145.5f, 71.7f, 31.5f, -0.185f, 45, 0.15f, "broadway"), new Landmark("信号台", 439, -93.3f, 7.4f, 20.1f, 0.634f, 10, 0.2f, "signal") };
    /// 地图数据里的同一栋楼让位
    public static bool Covers(float px, float pz, int kind) { if (px < 40 || px > 480 || pz < -150 || pz > 1200) return false; foreach (var b in Bund) { float dx = px - b.x, dz = pz - b.z, c = Mathf.Cos(b.r), s = Mathf.Sin(b.r), g = kind == 3 ? 9 : 3; if (Mathf.Abs(dx * c + dz * s) < b.w / 2 + g && Mathf.Abs(-dx * s + dz * c) < b.d / 2 + g) return true; } return false; }
    public static Landmark At(float px, float pz) { Landmark best = null; float d = 625; foreach (var b in Bund) { float q = (b.x - px) * (b.x - px) + (b.z - pz) * (b.z - pz); if (q < d) { d = q; best = b; } } return best; }
}

public partial class World
{
    /// 老楼的屋顶：n 朝江，al 沿着外滩。远近都画，江对岸也认得出是哪一栋
    void Crown(Landmark b, House h, Vector2 n, float W, float D, float H, Material stone, Material deep)
    {
        var C = new Vector2(h.x, h.z); var al = new Vector2(-n.y, n.x); Vector3 N = U(n), A = U(al), up = Vector3.up; Vector3 P(float u, float v, float y) => U(C + n * u + al * v, y); float F = D / 2, G = W / 2;
        Material copper = Models.Mat("4E7468", 0.3f, 0.35f, 0.2f), slate = Models.Mat("2E3134", 0.25f, 0.1f), face = Models.Mat("FFF1CF", 0.3f, 1.8f), hand = Models.Mat("1A1A1A", 0.3f), flat = Models.Mat("3A3B3E", 0.1f), gilt = Models.Mat("C99A45", 0.6f, 0.5f, 0.7f), teal = Models.Mat("4F7F86", 0.5f, 0.35f), brick = Models.Mat("7A4536", 0.12f, 0.2f), lit = Models.Mat("FFD9A0", 0.3f, 1.6f);
        props.Poly(flat, P(-F, -G, H), P(-F, G, H), P(F, G, H), P(F, -G, H));
        void Block(Material m, float u, float v, float y, float su, float hgt, float sv) => Slab(props, m, C + n * u + al * v, y + hgt / 2, n, sv, hgt, su);
        Vector3[] Ring(Vector3 o, float r, int k = 20) { var p = new Vector3[k]; for (int i = 0; i < k; i++) { float a = -i * Mathf.PI * 2 / k; p[i] = o + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); } return p; }
        void Dome(Material m, float u, float v, float y, float r, float drum, float squash = 1, float spike = 1.2f)
        {
            var o = P(u, v, y); int cols = r > 5 ? 20 : 8; props.Loft(stone, Ring(o, r * 1.08f), Ring(o + up * 0.5f, r * 1.08f), Ring(o + up * 0.5f, r * 0.86f), Ring(o + up * (drum - 0.5f), r * 0.86f), Ring(o + up * (drum - 0.5f), r * 1.1f), Ring(o + up * drum, r * 1.12f), Ring(o + up * drum, r));
            for (int k = 0; k < cols; k++) { float a = k * Mathf.PI * 2 / cols; var q = o + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; props.Rod(stone, q + up * 0.5f, q + up * (drum - 0.5f), r * 0.07f, -1, 6); } var rings = new Vector3[9][]; for (int k = 0; k < 9; k++) { float a = k / 8f * Mathf.PI / 2; rings[k] = Ring(o + up * (drum + r * squash * Mathf.Sin(a)), Mathf.Max(0.02f, r * Mathf.Cos(a)), 24); } props.Loft(m, rings);
            var t = o + up * (drum + r * squash); props.Rod(stone, t - up * 0.2f, t + up * r * 0.28f, r * 0.13f, r * 0.10f, 8).Rod(m, t + up * r * 0.28f, t + up * r * (0.28f + spike * 0.4f), r * 0.10f, 0.03f, 8);
        }
        void Pyr(Material m, float u, float v, float y, float su, float sv, float hgt, float top = 0.02f) { Vector3 a = P(u - su / 2, v - sv / 2, y), b2 = P(u - su / 2, v + sv / 2, y), c2 = P(u + su / 2, v + sv / 2, y), d = P(u + su / 2, v - sv / 2, y), o = P(u, v, y + hgt); Vector3 T(Vector3 q) { var e = q - P(u, v, y); return o + e * top; } props.Poly(m, a, T(a), T(d), d).Poly(m, d, T(d), T(c2), c2).Poly(m, c2, T(c2), T(b2), b2).Poly(m, b2, T(b2), T(a), a).Poly(m, T(a), T(b2), T(c2), T(d)); }
        void Turret(Material roof, float u, float v, float s, float y, float hgt, float cap) { Block(stone, u, v, y, s, hgt, s); Block(deep, u, v, y + hgt - 0.5f, s + 0.7f, 0.5f, s + 0.7f); foreach (var (a, e) in new[] { (s / 2 + 0.03f, 0f), (-s / 2 - 0.03f, 0f), (0f, s / 2 + 0.03f), (0f, -s / 2 - 0.03f) }) Block(slate, u + a, v + e, y + hgt * 0.25f, a != 0 ? 0.08f : s * 0.34f, hgt * 0.5f, a != 0 ? s * 0.34f : 0.08f); Dome(roof, u, v, y + hgt, s * 0.44f, s * 0.18f, 1.15f); }
        void Gable(float v, float half, float rise) { Vector3 o = P(F + 0.35f, v, H + 0.6f), a = o - A * half, e = o + A * half, t = o + up * rise, k = -N * 3; props.Poly(stone, a, t, e).Poly(stone, e, t, a).Poly(slate, a, a + k, t + k, t).Poly(slate, t, t + k, a + k, a).Poly(slate, e, t, t + k, e + k).Poly(slate, e + k, t + k, t, e); }
        switch (b.top)
        {
            case "attic": Block(stone, F - 3.2f, 0, H, 5, 3.2f, W * 0.62f); Block(deep, F - 3.2f, 0, H + 3.2f, 5.7f, 0.4f, W * 0.62f + 0.8f); foreach (int k in new[] { -1, 1 }) Block(stone, F - 2.2f, k * (G - 2.4f), H, 3, 2.4f, 3.4f); break;
            case "twin": foreach (int k in new[] { -1, 1 }) Turret(slate, F - 3.4f, k * (G - 3.6f), 5.6f, H, 4.2f, 0); Gable(0, 5, 2.4f); break;
            case "corner": Turret(slate, F - 3.6f, G - 3.6f, 6, H, 5, 0); Block(stone, F - 2.5f, -3, H, 3.6f, 2.4f, W * 0.5f); break;
            case "gables": foreach (float k in new[] { -0.66f, 0, 0.66f }) Gable(k * G, G * 0.27f, G * 0.34f); Pyr(slate, -1, 0, H, D * 0.86f, W * 0.86f, 5, 0.5f); break;
            case "slate": Pyr(slate, 0, 0, H, D * 0.95f, W * 0.95f, 4.5f, 0.72f); foreach (int k in new[] { -1, 1 }) Dome(slate, F - 3.4f, k * (G - 3.8f), H + 0.5f, 3.1f, 1.6f, 1.35f); break;
            case "pediment": Gable(0, Mathf.Min(G * 0.5f, 7), 3); Pyr(slate, -1.5f, 0, H, D * 0.8f, W * 0.8f, 3.2f, 0.6f); break;
            case "hip": Pyr(slate, 0, 0, H, D + 1.4f, W + 1.4f, 5, 0.42f); break;
            case "plain": Block(stone, F - 1.6f, 0, H, 2.4f, 1.8f, W * 0.4f); break;
            case "kiosks": Pyr(brick, -2, 0, H, D * 0.9f, W * 0.84f, 2.6f, 0.86f); foreach (int k in new[] { -1, 1 }) Turret(slate, F - 3.2f, k * (G - 3.4f), 4.8f, H, 3.4f, 0); break;
            case "lantern": Block(stone, F - 6, 0, H, 9, 7, 9); Block(deep, F - 6, 0, H + 7, 9.8f, 0.5f, 9.8f); Pyr(slate, F - 6, 0, H + 7.5f, 8, 8, 5); break;
            // 汇丰银行：正中大圆顶，前面六根通高的柱子
            case "dome": Block(stone, F - 9, 0, H, 16, 6.5f, 27); Block(deep, F - 9, 0, H + 6.5f, 16.8f, 0.6f, 27.8f); Dome(stone, F - 9.5f, 0, H + 7.1f, 7.6f, 5.4f, 1.02f, 1.6f); for (int k = 0; k < 6; k++) { var q = P(F + 0.9f, (k - 2.5f) * 3.7f, 0); props.Rod(stone, q + up * 8.6f, q + up * 23.5f, 0.85f, 0.72f, 14); } Block(stone, F + 0.8f, 0, 7.6f, 2.6f, 1, 22.6f); Block(stone, F + 0.8f, 0, 23.5f, 2.6f, 1.9f, 22.6f); break;
            // 海关大楼：层层收分的钟楼，四面大钟
            case "clock":
            {
                float u = Mathf.Max(0, F - 9); Block(stone, u, 0, H, Mathf.Min(17, D - 0.6f), 6, Mathf.Min(24, W - 0.6f)); Block(stone, u, 0, H + 6, 13.5f, 9, 13.5f); Block(deep, u, 0, H + 15, 14.4f, 0.7f, 14.4f); Block(stone, u, 0, H + 15.7f, 11.6f, 11.5f, 11.6f); Block(deep, u, 0, H + 27.2f, 12.6f, 0.8f, 12.6f); Block(stone, u, 0, H + 28, 8.4f, 5, 8.4f); Block(deep, u, 0, H + 33, 9.2f, 0.6f, 9.2f); Block(stone, u, 0, H + 33.6f, 5.4f, 3.6f, 5.4f); Pyr(stone, u, 0, H + 37.2f, 5, 5, 3.6f); props.Rod(hand, P(u, 0, H + 40), P(u, 0, H + 50), 0.14f, 0.05f, 6);
                foreach (var v in new[] { N, -N, A, -A }) { var o = P(u, 0, H + 21.5f) + v * 5.84f; var side = Vector3.Cross(up, v); props.Rod(gilt, o, o + v * 0.10f, 3.1f, -1, 32).Rod(face, o, o + v * 0.18f, 2.75f, -1, 32); for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6; var q = o + v * 0.22f + (up * Mathf.Cos(a) + side * Mathf.Sin(a)) * 2.3f; props.Rod(hand, q, q + (up * Mathf.Cos(a) + side * Mathf.Sin(a)) * 0.3f, 0.06f, -1, 4); } props.Rod(hand, o + v * 0.26f, o + v * 0.26f + up * 2.1f, 0.09f, -1, 4).Rod(hand, o + v * 0.26f, o + v * 0.26f + side * 1.4f - up * 0.4f, 0.12f, -1, 4); for (int k = -1; k <= 1; k++) props.Rod(slate, P(u, 0, H + 7.2f) + v * 6.78f + side * k * 3.4f, P(u, 0, H + 13.6f) + v * 6.78f + side * k * 3.4f, 0.75f, -1, 4); }
                for (int k = 0; k < 4; k++) { var q = P(F + 0.8f, (k - 1.5f) * 4.2f, 0); props.Rod(stone, q + up * 0.4f, q + up * 8.2f, 0.72f, 0.62f, 14); } Block(stone, F + 0.8f, 0, 8.2f, 2.3f, 1.4f, 17); break;
            }
            case "deco": for (int k = 0; k < 4; k++) Block(k % 2 == 0 ? stone : deep, F - 4 - k * 0.3f, 0, H + k * 2.1f, 8 - k * 1.6f, 2.1f, W * (0.6f - k * 0.13f)); for (int k = -2; k <= 2; k++) Block(deep, F + 0.12f, k * W * 0.09f, 8, 0.5f, H - 6, 0.8f); break;
            case "turrets": foreach (int k in new[] { -1, 1 }) Turret(slate, F - 3, k * (G - 2.8f), 4.8f, H, 5.2f, 0); Block(stone, F - 4, 0, H, 5, 2, W * 0.4f); break;
            // 沙逊大厦：墨绿色铜皮金字塔顶
            case "pyramid": Block(stone, F - 10, 0, H, 19, 4, 19); Block(deep, F - 10, 0, H + 4, 19.6f, 0.6f, 19.6f); Pyr(copper, F - 10, 0, H + 4.6f, 17.6f, 17.6f, 17.5f, 0.05f); foreach (int k in new[] { -1, 1 }) for (float y = 12; y < H; y += 0) { Block(stone, F + 0.16f, k * W * 0.2f, 9, 0.5f, H - 8, 1.1f); break; } foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Pyr(stone, F - 10 + i * 8.6f, k * 8.6f, H + 4.6f, 1.8f, 1.8f, 3.4f); break;
            // 中国银行：平缓的蓝绿琉璃攒尖顶，出檐带斗栱
            case "eaves": Block(stone, 0, 0, H, D * 0.86f, 4.5f, W * 0.8f); Block(deep, 0, 0, H + 4.5f, D * 0.92f, 0.7f, W * 0.86f); for (float v = -W * 0.42f; v <= W * 0.42f; v += 1.6f) Block(deep, D * 0.47f, v, H + 4.6f, 0.8f, 0.8f, 0.5f); Pyr(teal, 0, 0, H + 5.3f, D * 1.12f, W * 1.0f, 1.5f, 0.72f); Pyr(teal, 0, 0, H + 6.8f, D * 0.81f, W * 0.72f, 4.6f, 0.08f); for (int k = -2; k <= 2; k++) Block(deep, F + 0.14f, k * W * 0.17f, 10, 0.4f, H - 10, 0.7f); break;
            // 上海大厦：中间高、两翼一级级往下
            case "broadway": { float[] s = { 1, 0.78f, 0.6f, 0.44f, 0.26f }, t = { 45, 56, 64, 72, 78 }; for (int k = 1; k < 5; k++) { Block(brick, 0, 0, t[k - 1], D * (0.94f - k * 0.05f), t[k] - t[k - 1], W * s[k]); Block(stone, 0, 0, t[k] - 0.7f, D * (0.94f - k * 0.05f) + 0.5f, 0.7f, W * s[k] + 0.5f); for (float y = t[k - 1] + 2; y < t[k] - 1.5f; y += 3.4f) for (float v = -W * s[k] / 2 + 1.6f; v < W * s[k] / 2 - 1; v += 3.1f) foreach (int q in new[] { -1, 1 }) Block((int)(v * 7 + y * 3) % 5 == 0 ? lit : slate, q * (D * (0.94f - k * 0.05f) / 2 + 0.04f), v, y, 0.08f, 1.7f, 1.3f); } break; }
            // 信号台：砖塔身一圈圈色带，顶上小圆室和桅杆
            case "signal": { float v = 4; for (int k = 0; k < 12; k++) props.Rod(k % 3 == 2 ? stone : brick, P(0, v, 8 + k * 2.4f), P(0, v, 10.4f + k * 2.4f), 2.9f - k * 0.045f, 2.86f - k * 0.045f, 20); props.Rod(stone, P(0, v, 36.8f), P(0, v, 37.4f), 3.6f, -1, 20).Rod(slate, P(0, v, 37.4f), P(0, v, 40), 1.7f, -1, 14); Dome(slate, 0, v, 39.6f, 1.9f, 0.6f); props.Rod(hand, P(0, v, 41), P(0, v, 50), 0.10f, 0.04f, 6); break; }
        }
    }

    /// 人民英雄纪念塔、外白渡桥
    void BundExtras(Shape s)
    {
        Material granite = Models.Mat("B9B5AC", 0.3f, 0.35f), deep = Models.Mat("8D897F", 0.2f), steel = Models.Mat("6E7F88", 0.4f, 0.25f, 0.4f), lamp = Models.Mat("FFD9A0", 0.3f, 1.6f); Vector3 O = Abs(360, 918), up = Vector3.up; Vector3[] Ring(float r, float y) { var p = new Vector3[40]; for (int k = 0; k < 40; k++) { float a = -k * Mathf.PI / 20; p[k] = O + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); } return p; }
        // 黄浦公园的岬角：地图的岸线画得粗，这里补上塔脚下的平台
        { var lawn = Models.Mat("4A6B32", 0.05f); Vector3[] Cape(float g, float y) => Cw(new[] { (250f, 872f), (300, 862), (345, 868), (384, 890), (398, 918), (386, 948), (350, 966), (300, 972), (250, 966) }.Select(q => { var v = new Vector2(q.Item1 - 330, q.Item2 - 918); v -= v.normalized * g; return Abs(330 + v.x, 918 + v.y) + up * y; }).ToArray()); s.Loft(deep, Cape(0, -3), Cape(0, 0.9f), Cape(0.5f, 0.9f), Cape(0.5f, 0.12f)); Lid(s, deep, Cape(0.5f, 0.12f)); Lid(s, lawn, Cape(14, 0.16f)); }
        s.Loft(deep, Ring(19, 0), Ring(19, 0.5f), Ring(17.5f, 0.5f), Ring(17.5f, 1), Ring(16, 1), Ring(16, 1.5f), Ring(0.05f, 1.5f)); for (int k = 0; k < 3; k++)
        {
            float a = k * 2.0944f + 0.45f; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = V(-o.z, 0, o.x); Vector3 Q(float along, float side, float y) { float f = y / 60; return O + o * (Mathf.Lerp(6.2f, 1.9f, f) + along * Mathf.Lerp(1, 0.5f, f)) + t * side * Mathf.Lerp(1.35f, 0.6f, f) + up * (y + 1.5f); }
            for (int q = 0; q < 2; q++) { float y0 = q * 30, y1 = y0 + 30; s.Loft(granite, new[] { Q(2.1f, -1, y0), Q(-2.1f, -1, y0), Q(-2.1f, 1, y0), Q(2.1f, 1, y0) }, new[] { Q(2.1f, -1, y1), Q(-2.1f, -1, y1), Q(-2.1f, 1, y1), Q(2.1f, 1, y1) }); s.Loft(granite, new[] { Q(2.1f, 1, y0), Q(-2.1f, 1, y0), Q(-2.1f, -1, y0), Q(2.1f, -1, y0) }, new[] { Q(2.1f, 1, y1), Q(-2.1f, 1, y1), Q(-2.1f, -1, y1), Q(2.1f, -1, y1) }); } s.Poly(granite, Q(2.1f, -1, 60), Q(-2.1f, -1, 60), Q(-2.1f, 1, 60), Q(2.1f, 1, 60)).Poly(granite, Q(2.1f, 1, 60), Q(-2.1f, 1, 60), Q(-2.1f, -1, 60), Q(2.1f, -1, 60));
            var b = O + o * 6.2f; c.Block(new Vector2(b.x, b.z), 2);
        }
        // 外白渡桥：两跨鱼腹形钢桁架，罩在路两边
        Vector3 B = Abs(245, 1033), d = V(0.285f, 0, 0.9585f).normalized, e = V(d.z, 0, -d.x); const float span = 52, half = 9.4f; { var asphalt = Models.Mat("4A4B4D", 0.1f); Vector3 X(float l, float m, float y) => B + d * l + e * m + up * y; Material side = steel; void F(Material m, Vector3 a, Vector3 b, Vector3 c2, Vector3 d2, Vector3 n) => Plate4(s, m, a, b, c2, d2, n); F(asphalt, X(-58, -half, -0.06f), X(-58, half, -0.06f), X(58, half, -0.06f), X(58, -half, -0.06f), up); foreach (int k in new[] { -1, 1 }) F(side, X(-58, half * k, -1.1f), X(58, half * k, -1.1f), X(58, half * k, 0.25f), X(-58, half * k, 0.25f), e * k); foreach (float l in new[] { -52f, 0, 52 }) s.Box(granite, X(l, 0, -2.2f), V(20, 3.6f, 4)); }
        foreach (int sp in new[] { -1, 1 })
        {
            const int n = 10; float Hump(int i) { float t = i / (float)n; return 1.2f + 8.2f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))), 0.62f); } Vector3 Q(int i, int side, float y) => B + d * ((sp < 0 ? -span : 0) + i * span / n) + e * side * half + up * y;
            foreach (int side in new[] { -1, 1 }) for (int i = 0; i <= n; i++) { float w = i == 0 || i == n ? 0.42f : 0.2f; s.Rod(steel, Q(i, side, -0.4f), Q(i, side, Hump(i)), w, -1, 4); if (i == n) continue; s.Rod(steel, Q(i, side, Hump(i)), Q(i + 1, side, Hump(i + 1)), 0.34f, -1, 4).Rod(steel, Q(i, side, 0.3f), Q(i + 1, side, 0.3f), 0.34f, -1, 4).Rod(steel, Q(i, side, 1.25f), Q(i + 1, side, 1.25f), 0.06f, -1, 4); if (i < n / 2) s.Rod(steel, Q(i, side, Hump(i)), Q(i + 1, side, 0.3f), 0.13f, -1, 4); else s.Rod(steel, Q(i, side, 0.3f), Q(i + 1, side, Hump(i + 1)), 0.13f, -1, 4); s.Rod(lamp, Q(i, side, Hump(i) + 0.36f), Q(i + 1, side, Hump(i + 1) + 0.36f), 0.05f, -1, 4); }
            for (int i = 2; i <= n - 2; i++) { s.Rod(steel, Q(i, -1, Hump(i)), Q(i, 1, Hump(i)), 0.2f, -1, 4); if (i < n - 2) s.Rod(steel, Q(i, -1, Hump(i)), Q(i + 1, 1, Hump(i + 1)), 0.09f, -1, 4).Rod(steel, Q(i, 1, Hump(i)), Q(i + 1, -1, Hump(i + 1)), 0.09f, -1, 4); }
        }
    }
}
