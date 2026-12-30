using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 陆家嘴的地标：位置、朝向、占地取自地图数据，造型按真实建筑的几何来做
public partial class World
{
    /// 曲面幕墙，窗格按实际米数铺，斜边上也不拉伸
    static void Clad(Walls w, Vector3[] a, Vector3[] b, Vector3 axis, Color col)
    {
        for (int i = 0; i < a.Length; i++)
        {
            int j = (i + 1) % a.Length; Vector3 p = a[i], q = a[j], r = b[j], s = b[i], n = Vector3.Cross(s - p, q - p); if (n.sqrMagnitude < 1e-3f) n = Vector3.Cross(s - q, r - q); if (n.sqrMagnitude < 1e-5f) continue; n.Normalize(); var m = (p + q + r + s) / 4 - axis; m.y = 0; if (Vector3.Dot(n, m) < 0) n = -n; var right = Vector3.Cross(Vector3.up, n); if (right.sqrMagnitude < 1e-4f) continue; right.Normalize(); bool rev = Vector3.Dot(right, q - p + r - s) < 0; int k = w.v.Count;
            w.v.AddRange(rev ? new[] { q, p, s, r } : new[] { p, q, r, s }); for (int z = 0; z < 4; z++) { w.n.Add(n); w.col.Add(col); var v = w.v[k + z]; w.uv.Add(new Vector2(Vector3.Dot(v - axis, right) + 60, v.y)); } w.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
    }
    /// 统一成从上往下看顺时针，封顶和收边才朝外
    static Vector3[] Cw(Vector3[] p) { float a = 0; for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; a += p[i].x * q.z - q.x * p[i].z; } if (a > 0) System.Array.Reverse(p); return p; }
    static void Lid(Shape s, Material m, Vector3[] ring, bool down = false) { var p = Cw((Vector3[])ring.Clone()); var o = Vector3.zero; foreach (var v in p) o += v / p.Length; for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; if (down) s.Poly(m, o, q, p[i]); else s.Poly(m, o, p[i], q); } }
    static House Spot(float x, float z, float r) => new House { x = x, z = z, r = r, c = Mathf.Cos(r), s = Mathf.Sin(r) };

    void Skyline()
    {
        var s = new Shape(); var gw = new Walls(); Material silver = Models.Mat("A9B4BC", 0.6f, 0, 0.6f), steel = Models.Mat("7E878E", 0.55f, 0, 0.7f), white = Models.Mat("DDEBFF", 0.3f, 1.6f), gold = Models.Mat("FFC46B", 0.3f, 1.6f), cyan = Models.Mat("67C8FF", 0.3f, 1.7f), red = Models.Mat("FF2B1E", 0.3f, 6), dark = Models.Mat("20262C", 0.8f, 0, 0.3f);
        Vector3[] Ring(Vector3 o, float r, float y, int n = 24) { var p = new Vector3[n]; for (int k = 0; k < n; k++) { float a = -k * Mathf.PI * 2 / n; p[k] = o + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); } return p; }
        House At(float x, float z, float r) { var o = Abs(x, z); return Spot(o.x, o.z, r); }
        Pearl(s, silver, white, red, Ring); Center(s, gw, silver, steel, cyan, white, red, At(1690, -50, -1.07f)); Opener(s, gw, silver, white, red, At(1862, 66, 0.09f)); Jinmao(s, gw, silver, steel, gold, red, At(1706, 140, -2.34f));
        Ifc(s, gw, steel, white, red, At(1364, 344, 2.68f), 24, 260); Ifc(s, gw, steel, white, red, At(1272, 288, -1.54f), 22.5f, 250); Loop(s, silver, dark, white); BundExtras(s);
        Yard.Do(() => Own(s.Make("Skyline", root))); gw.Tiles("Glass", Yard.Get(() => facadeM), root, Own);
    }

    // 东方明珠：三根大立柱、三根斜撑，下球直径 50 米、上球 45 米，中间五个小球，太空舱，天线到 468 米
    void Pearl(Shape s, Material silver, Material white, Material red, System.Func<Vector3, float, float, int, Vector3[]> Ring)
    {
        var P = Abs(1126, 633); Material stone = Models.Mat("B4B0AA", 0.25f, 0.10f), rose = Models.Mat("9E2F52", 0.8f, 0.9f, 0.35f), pink = Models.Mat("B0476A", 0.8f, 0.9f, 0.35f), pale = Models.Mat("8A2847", 0.8f, 0.9f, 0.35f), lamp = Models.Mat("FF6FB0", 0.3f, 1.8f); var skin = new[] { rose, pink, rose, pale, pink, rose, rose };
        void Ball(Vector3 o, float r, int n, int m)
        {
            Vector3 B(int i, int j) { float b = -Mathf.PI / 2 + Mathf.PI * j / m, a = -(i + (j & 1) * 0.5f) * Mathf.PI * 2 / n; return o + V(Mathf.Cos(b) * Mathf.Cos(a) * r, Mathf.Sin(b) * r, Mathf.Cos(b) * Mathf.Sin(a) * r); }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int e = (j & 1), h = (i * 7 + j * 13 + i * j * 3) % 7; Vector3 a = B(i, j), b = B(i + 1, j), c = B(i + e, j + 1), d = B(i + e + 1, j + 1); if (e == 0) { s.Poly(skin[h], a, b, c); s.Poly(skin[(h + 3) % 7], b, B(i + 1, j + 1), c); } else { s.Poly(skin[h], a, b, c); s.Poly(skin[(h + 3) % 7], b, d, c); } }
        }
        s.Loft(stone, Ring(P, 30, 0, 32), Ring(P, 30, 7, 32), Ring(P, 28, 8, 32), Ring(P, 14, 15, 32)).Loft(lamp, Ring(P, 30.2f, 6.2f, 32), Ring(P, 30.2f, 6.8f, 32));
        for (int k = 0; k < 3; k++)
        {
            float a = k * 2.0944f + 0.5f; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); s.Rod(stone, P + o * 9, P + o * 9 + Vector3.up * 286, 4.5f, -1, 16).Rod(stone, P + o * 46, P + o * 11 + Vector3.up * 84, 3.5f, -1, 12); Ball(P + o * 46 + Vector3.up * 3, 5.5f, 14, 7);
            for (float y = 126; y < 244; y += 14.5f) s.Loft(silver, Ring(P + o * 9, 4.75f, y, 16), Ring(P + o * 9, 4.75f, y + 1.2f, 16));
        }
        Ball(P + Vector3.up * 93, 25, 32, 16); Ball(P + Vector3.up * 272.5f, 22.5f, 30, 15); for (int k = 0; k < 5; k++) Ball(P + Vector3.up * (136 + k * 24), 6, 14, 7); Ball(P + Vector3.up * 342, 8, 18, 9);
        foreach (var (y, r) in new[] { (88f, 25.3f), (98f, 25.3f), (263f, 21.2f), (272.5f, 23.2f) }) s.Loft(silver, Ring(P, r, y, 40), Ring(P, r + 0.5f, y + 0.6f, 40), Ring(P, r, y + 1.6f, 40)); s.Loft(lamp, Ring(P, 23.4f, 273.4f, 40), Ring(P, 23.4f, 273.8f, 40));
        s.Rod(stone, P + Vector3.up * 292, P + Vector3.up * 336, 4.5f, -1, 16).Loft(silver, Ring(P, 5.4f, 318, 24), Ring(P, 6.4f, 320, 24), Ring(P, 5.4f, 322, 24)).Rod(silver, P + Vector3.up * 348, P + Vector3.up * 380, 3.0f, 2.4f, 12).Rod(silver, P + Vector3.up * 380, P + Vector3.up * 415, 1.9f, 1.6f, 10).Rod(silver, P + Vector3.up * 415, P + Vector3.up * 445, 1.1f, 0.9f, 8).Rod(white, P + Vector3.up * 445, P + Vector3.up * 468, 0.5f, 0.2f, 6).Box(red, P + Vector3.up * 380.5f, V(5.2f, 0.7f, 5.2f)).Box(red, P + Vector3.up * 468, Vector3.one * 1.6f);
    }

    // 上海中心：圆角三角形，从底到顶扭 120 度、逐渐收小，一条竖槽盘旋而上，顶口沿着槽螺旋升高
    void Center(Shape s, Walls gw, Material silver, Material steel, Material cyan, Material white, Material red, House h)
    {
        var P = V(h.x, 0, h.z); const int N = 60; const float roof = 578; float R0(float y) => Mathf.Lerp(43, 24, Mathf.Pow(y / 632, 0.92f)); float Tw(float y) => h.r + y / 632 * 2.094f;
        float Rad(float a) { float q = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0)); return (0.90f + 0.10f * Mathf.Cos(3 * a)) * (1 - 0.13f * Mathf.Clamp01(1 - q / 7)); }
        Vector3 E(int k, float y, float g = 1) { float a = -k * Mathf.PI * 2 / N, r = R0(y) * Rad(a) * g, t = a + Tw(y); return P + V(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); } Vector3[] R(float y, float g = 1) => Enumerable.Range(0, N).Select(k => E(k, y, g)).ToArray(); var col = new Color(0.31f, 1.056f, 0, 1);
        for (int k = 0; k < 64; k++) Clad(gw, R(k * roof / 64), R((k + 1) * roof / 64), P, col);
        float Lip(int k) => 632 - 34 * ((k + N - 1) % N / (float)(N - 1)); for (int k = 0; k < N; k++) { int j = (k + 1) % N; if (k == 0) continue; var a = new[] { E(k, roof), E(j, roof) }; Vector3 t0 = E(k, Lip(k)), t1 = E(j, Lip(j)); Vector3 m = (a[0] + a[1] + t0 + t1) / 4 - P; m.y = 0; int b = gw.v.Count; var n = Vector3.Cross(t0 - a[0], a[1] - a[0]).normalized; if (Vector3.Dot(n, m) < 0) n = -n; var right = Vector3.Cross(Vector3.up, n).normalized; bool rev = Vector3.Dot(right, a[1] - a[0]) < 0; gw.v.AddRange(rev ? new[] { a[1], a[0], t0, t1 } : new[] { a[0], a[1], t1, t0 }); for (int z = 0; z < 4; z++) { var v = gw.v[b + z]; gw.n.Add(n); gw.col.Add(col); gw.uv.Add(new Vector2(Vector3.Dot(v - P, right) + 60, v.y)); } gw.t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); Vector3 In(Vector3 q) { var c = P + Vector3.up * q.y; return c + (q - c) * 0.985f; } s.Poly(steel, In(a[1]), In(a[0]), In(t0), In(t1)); s.Rod(white, t0, t1, 0.28f, -1, 5); }
        Lid(s, steel, R(roof)); for (int k = 0; k < 6; k++) { float a = k * 1.047f; s.Box(steel, P + V(Mathf.Cos(a) * 11, roof + 8, Mathf.Sin(a) * 11), V(5, 16, 5)); }
        for (int k = 1; k < 9; k++) { float y = k * 66; s.Loft(silver, R(y, 1.004f), R(y + 0.5f, 1.022f), R(y + 2.6f, 1.022f), R(y + 3.1f, 1.004f)); }
        for (int k = 0; k < 46; k++) { float y0 = k * roof / 46, y1 = (k + 1) * roof / 46; foreach (int e in new[] { 1, N - 1 }) s.Rod(e == 1 ? cyan : silver, E(e, y0, 1.004f), E(e, y1, 1.004f), 0.35f, -1, 5); } s.Loft(silver, R(6.5f, 1.12f), R(7.6f, 1.12f), R(8, 1.0f)); s.Box(red, E(1, 633), Vector3.one * 2);
    }

    // 环球金融中心：底下是正方形，两个对角被弧面一路削掉，到顶只剩一条对角线那么宽的薄片；顶上开一个上宽下窄的口
    void Opener(Shape s, Walls gw, Material silver, Material white, Material red, House h)
    {
        var P = V(h.x, 0, h.z); const float half = 29, D = half * 1.41421f; float ang = h.r + Mathf.PI / 4; Vector3 e1 = V(Mathf.Cos(ang), 0, Mathf.Sin(ang)), e2 = V(-Mathf.Sin(ang), 0, Mathf.Cos(ang)); var col = new Color(0.46f, 0.82f, 0, 1);
        float W(float y) => Mathf.Lerp(D - 0.2f, 6.5f, Mathf.Pow(Mathf.Clamp01((y - 12) / 480), 1.25f)); Vector3 Q(float u, float v, float y) => P + e1 * u + e2 * v + Vector3.up * y;
        Vector3[] Hex(float y) { float w = W(y), k = D - w; return new[] { Q(D, 0, y), Q(k, w, y), Q(-k, w, y), Q(-D, 0, y), Q(-k, -w, y), Q(k, -w, y) }; } float Gap(float y) => Mathf.Lerp(17, 25.5f, (y - 428) / 46); Vector3[] Leg(float y, int q) { float w = W(y), k = D - w, g = Gap(y); return new[] { Q(q * D, 0, y), Q(q * k, w, y), Q(q * g, w, y), Q(q * g, -w, y), Q(q * k, -w, y) }; }
        for (int k = 0; k < 30; k++) Clad(gw, Hex(k * 428 / 30f), Hex((k + 1) * 428 / 30f), P, col); foreach (int q in new[] { -1, 1 }) for (int k = 0; k < 4; k++) { float a = 428 + k * 11.5f; Clad(gw, Leg(a, q), Leg(a + 11.5f, q), P + e1 * q * (Gap(a) + 7), col); foreach (int e in new[] { -1, 1 }) s.Rod(white, Q(q * Gap(a), e * (W(a) + 0.1f), a), Q(q * Gap(a + 11.5f), e * (W(a + 11.5f) + 0.1f), a + 11.5f), 0.35f, -1, 5); }
        Clad(gw, Hex(474), Hex(492), P, col); Lid(s, silver, Hex(428)); Lid(s, silver, Hex(492)); Lid(s, silver, Hex(474), true); foreach (int e in new[] { -1, 1 }) s.Rod(white, Q(-25.5f, e * (W(474) + 0.1f), 474), Q(25.5f, e * (W(474) + 0.1f), 474), 0.4f, -1, 5).Rod(white, Q(-17, e * (W(428) + 0.1f), 428.3f), Q(17, e * (W(428) + 0.1f), 428.3f), 0.3f, -1, 5);
        foreach (float y in new[] { 100f, 200f, 300f, 400f }) s.Loft(silver, Cw(Hex(y).Select(v => P + (v - P) * 1.003f + Vector3.up * -0.003f * y).ToArray()), Cw(Hex(y + 1.4f).Select(v => P + (v - P) * 1.003f - Vector3.up * 0.003f * y).ToArray())); foreach (int q in new[] { -1, 1 }) s.Box(red, Q(q * (D - 2), 0, 493), Vector3.one * 1.6f);
    }

    // 金茂：八十八层，十三段往上收，每段顶上微微外挑，四角内凹，密排竖棂，塔尖到 420 米
    void Jinmao(Shape s, Walls gw, Material silver, Material steel, Material gold, Material red, House h)
    {
        var P = V(h.x, 0, h.z); var col = new Color(0.62f, 0.62f, 0, 1); int[] fl = { 16, 14, 12, 10, 8, 7, 6, 5, 4, 3, 2, 1 }; float y = 0;
        Vector3[] Plan(float w, float y1) { float a = w / 2, c = w * 0.13f, b = a - c; var p = new[] { (-b, -a), (-b, -a + c * 0.5f), (-a + c * 0.5f, -a + c * 0.5f), (-a + c * 0.5f, -b), (-a, -b), (-a, b), (-a + c * 0.5f, b), (-a + c * 0.5f, a - c * 0.5f), (-b, a - c * 0.5f), (-b, a), (b, a), (b, a - c * 0.5f), (a - c * 0.5f, a - c * 0.5f), (a - c * 0.5f, b), (a, b), (a, -b), (a - c * 0.5f, -b), (a - c * 0.5f, -a + c * 0.5f), (b, -a + c * 0.5f), (b, -a) }; return Cw(p.Select(q => U(h.World(q.Item1, q.Item2), y1)).ToArray()); }
        for (int k = 0; k < fl.Length; k++)
        {
            float w = 53.4f * (1 - 0.022f * k - 0.0036f * k * k), t = w + 0.9f, hh = fl[k] * 4.15f, y1 = y + hh; Clad(gw, Plan(w, y), Plan(t, y1), P, col);
            s.Loft(silver, Plan(t + 0.2f, y1 - 1.9f), Plan(t + 1.6f, y1 - 1.3f), Plan(t + 1.6f, y1), Plan(t - 0.4f, y1 + 0.3f)); Lid(s, steel, Plan(t, y1 + 0.2f)); s.Loft(gold, Plan(t + 0.5f, y1 - 2.3f), Plan(t + 0.7f, y1 - 2.0f));
            int n = Mathf.Max(3, Mathf.RoundToInt(w * 0.74f / 2.6f)); for (int i = 0; i <= n; i++) { float f = i / (float)n - 0.5f; foreach (int q in new[] { -1, 1 }) { s.Rod(silver, U(h.World(f * w * 0.74f, q * (w / 2 + 0.15f)), y), U(h.World(f * t * 0.74f, q * (t / 2 + 0.15f)), y1), 0.2f, -1, 3); s.Rod(silver, U(h.World(q * (w / 2 + 0.15f), f * w * 0.74f), y), U(h.World(q * (t / 2 + 0.15f), f * t * 0.74f), y1), 0.2f, -1, 3); } } y = y1;
        }
        for (int k = 0; k < 4; k++) { float w = 13 - k * 3.1f; s.Loft(k % 2 == 0 ? silver : steel, Plan(w, y), Plan(w + 1.0f, y + 6.5f), Plan(w - 2.4f, y + 7)); s.Loft(gold, Plan(w + 1.1f, y + 5.9f), Plan(w + 1.1f, y + 6.3f)); y += 7; } s.Rod(silver, P + Vector3.up * (y - 1), P + Vector3.up * 420.5f, 1.3f, 0.15f, 8).Box(red, P + Vector3.up * 420.5f, Vector3.one * 1.2f);
    }

    // 国金中心两座：切角方塔，越往上切得越深，顶上收成晶体状
    void Ifc(Shape s, Walls gw, Material steel, Material white, Material red, House h, float half, float H)
    {
        var P = V(h.x, 0, h.z); var col = new Color(0.7407f, H / 600, 0, 0.96f); Vector3[] Oct(float a, float c, float y) => Cw(new[] { (-a + c, -a), (-a, -a + c), (-a, a - c), (-a + c, a), (a - c, a), (a, a - c), (a, -a + c), (a - c, -a) }.Select(q => U(h.World(q.Item1, q.Item2), y)).ToArray());
        var l = new[] { (0f, 1f, 0.16f), (0.30f, 1f, 0.22f), (0.62f, 0.97f, 0.36f), (0.86f, 0.90f, 0.52f), (1f, 0.74f, 0.60f) }; for (int i = 0; i + 1 < l.Length; i++) for (int k = 0; k < 6; k++) { float a = k / 6f, b = (k + 1) / 6f; Vector3[] O(float t) => Oct(half * Mathf.Lerp(l[i].Item2, l[i + 1].Item2, t), half * Mathf.Lerp(l[i].Item3, l[i + 1].Item3, t), H * Mathf.Lerp(l[i].Item1, l[i + 1].Item1, t)); Clad(gw, O(a), O(b), P, col); }
        var top = Oct(half * 0.74f, half * 0.444f, H); Lid(s, steel, Oct(half * 0.74f, half * 0.444f, H - 0.3f)); for (int i = 0; i < 8; i++) s.Rod(white, top[i], top[(i + 1) % 8], 0.35f, -1, 5); foreach (float y in new[] { 0.3f, 0.62f }) { float a = half * (y < 0.5f ? 1 : 0.97f) + 0.15f, c = half * (y < 0.5f ? 0.22f : 0.36f); s.Loft(steel, Oct(a, c, H * y), Oct(a, c, H * y + 1.6f)); } s.Box(red, P + Vector3.up * (H + 1), Vector3.one * 1.4f);
    }

    // 世纪天桥：明珠转盘上空那圈步行桥。只做样子，还不能走上去
    void Loop(Shape s, Material silver, Material dark, Material white)
    {
        var O = Abs(1205, 474); if (O.x < -600 || O.x > 630 || O.z < -430 || O.z > 540) return; const float R = 46, w = 2.9f, y = 6.1f; const int N = 72; Material deck = Models.Mat("A7A39B", 0.2f), glass = Models.Mat("7FA0A8", 0.8f); Vector3[] C(float r, float yy) => Enumerable.Range(0, N).Select(k => { float a = -k * Mathf.PI * 2 / N; return O + V(Mathf.Cos(a) * r, yy, Mathf.Sin(a) * r); }).ToArray();
        s.Loft(silver, C(R - w * 0.55f, y - 1.3f), C(R + w * 0.55f, y - 1.3f), C(R + w, y - 0.5f), C(R + w, y)).Loft(deck, C(R + w, y), C(R - w, y)).Loft(silver, C(R - w, y), C(R - w, y - 0.5f), C(R - w * 0.55f, y - 1.3f));
        foreach (float r in new[] { R - w + 0.1f, R + w - 0.1f }) { s.Loft(glass, C(r, y), C(r, y + 1.05f)).Loft(glass, C(r, y + 1.05f), C(r, y)).Loft(silver, C(r + 0.05f, y + 1.05f), C(r + 0.05f, y + 1.13f), C(r - 0.05f, y + 1.13f), C(r - 0.05f, y + 1.05f)); } s.Loft(white, C(R + w + 0.02f, y - 0.35f), C(R + w + 0.02f, y - 0.22f));
        for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12; var p = O + V(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R); var q = new Vector2(p.x, p.z); if (!c.Free(q) || c.cell[City.Index(q)] == 3) continue; s.Rod(silver, p, p + Vector3.up * (y - 2.2f), 0.45f, 0.45f, 12).Rod(silver, p + Vector3.up * (y - 2.2f), p + Vector3.up * (y - 1.2f), 0.45f, 1.5f, 12); c.Block(q, 0.55f); }
    }
}
