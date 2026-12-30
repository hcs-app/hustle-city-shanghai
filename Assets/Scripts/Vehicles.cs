using System.Collections.Generic;
using UnityEngine;

/// 用代码做的电瓶车和小汽车。车头朝 +z，地面 y=0
public static class Vehicles
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public class Ebike { public Transform root, front, wheelF, wheelB, hold; public GameObject box; public float rad = 0.23f; public Vector3 grip = V(0.29f, 0.62f, -0.13f), sit = V(0, 0.86f, -0.26f), foot = V(0.105f, 0.43f, 0.16f); Transform Hold => hold ? hold : front; public Vector3 GripL => Hold.TransformPoint(V(-grip.x, grip.y, grip.z)); public Vector3 GripR => Hold.TransformPoint(grip); public bool Real => hold; }

    /// 路边成排停着的用粗一点的，省性能
    public static bool Rough;
    /// 送货箱
    static void Crate(Ebike e, Vector3 at)
    {
            Material yellow = Models.Mat("F2B90F", 0.35f), dark = Models.Mat("2A2B2E", 0.3f);
            var s = new Shape(); s.Prism(yellow, V(0, 0.235f, 0), V(0.46f, 0.43f, 0.44f), 0.98f, 0.98f).Box(dark, V(0, 0.46f, 0), V(0.475f, 0.035f, 0.455f)).Box(dark, V(0, 0.02f, 0), V(0.47f, 0.03f, 0.45f)); foreach (int k in new[] { -1, 1 }) s.Box(Models.Mat("F4F4F0", 0.6f, 0.5f), V(k * 0.231f, 0.13f, 0), V(0.004f, 0.03f, 0.42f)); s.Box(Models.Mat("F4F4F0", 0.6f, 0.5f), V(0, 0.13f, -0.222f), V(0.44f, 0.03f, 0.004f));
            e.box = s.Make("Box", e.root); e.box.transform.localPosition = at; foreach (int k in new[] { 0, 1, -1 }) { var t = Signs.Text("快达", 0.19f, new Color(0.01f, 0.01f, 0.01f), 1, e.box.transform); t.localPosition = k == 0 ? V(0, 0.28f, -0.226f) : V(k * 0.236f, 0.28f, 0); t.localRotation = Quaternion.Euler(0, k == 0 ? 0 : -90 * k, 0); }
    }
    public static Ebike MakeEbike(string paint, bool courier)
    {
        if (CarKit.HasReal("bike"))   // 有模型文件就用模型，没有才自己画
        {
            Ebike r; if (Rough) { r = new Ebike { root = CarKit.BikeRough(paint), front = new GameObject("Front").transform }; r.front.SetParent(r.root, false); } else { r = CarKit.Bike(paint); r.sit = V(0, 0.93f, -0.24f); r.foot = V(0.11f, 0.41f, 0.20f); }
            if (courier) Crate(r, V(0, 0.87f, -0.62f)); return r;
        }
        Material body = Models.Mat(paint, 0.86f), black = Models.Mat("17181A", 0.35f), rubber = Models.Mat("0E0E0F", 0.15f), steel = Models.Mat("A9AEB2", 0.75f, 0, 0.8f), seat = Models.Mat("201D1C", 0.45f), white = Models.Mat("FFF6E0", 0.3f, 5), red = Models.Mat("FF2A1C", 0.3f, 2.4f), yellow = Models.Mat("F2B90F", 0.35f), dark = Models.Mat("2A2B2E", 0.3f);
        var e = new Ebike { root = new GameObject("Ebike").transform }; var s = new Shape();
        // 踏板、座桶、后尾
        Vector3[] Ring(float z, float w, float y0, float y1, float r = 0.75f) { int n = Rough ? 8 : 18; var q = new Vector3[n]; for (int k = 0; k < n; k++) { float a = (k + 0.5f) / n * Mathf.PI * 2, cs = Mathf.Cos(a), sn = Mathf.Sin(a); float x = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.55f), y = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.55f); q[k] = V(x * w * 1.05f * Mathf.Lerp(1, y > 0 ? r : 0.95f, Mathf.Abs(y)), (y0 + y1) / 2 + y * (y1 - y0) / 2, z); } return q; }
        void Hull(Material m, params Vector3[][] r)
        {
            if (!Rough) { int c = r.Length; var f = new List<Vector3[]>(); for (int i = 0; i + 1 < c; i++) for (int u = 0; u < 5; u++) { float t = u / 5f; var q = new Vector3[r[0].Length]; for (int k = 0; k < q.Length; k++) { Vector3 a0 = r[Mathf.Max(0, i - 1)][k], b0 = r[i][k], c0 = r[i + 1][k], d0 = r[Mathf.Min(c - 1, i + 2)][k]; q[k] = b0 + 0.5f * t * (c0 - a0 + t * (2 * a0 - 5 * b0 + 4 * c0 - d0 + t * (3 * (b0 - c0) + d0 - a0))); } f.Add(q); } f.Add(r[c - 1]); r = f.ToArray(); }
            s.Loft(m, r); var a = (Vector3[])r[0].Clone(); System.Array.Reverse(a); s.Poly(m, a).Poly(m, r[r.Length - 1]); }
        Hull(body, Ring(-0.14f, 0.13f, 0.24f, 0.36f, 0.95f), Ring(0.30f, 0.15f, 0.22f, 0.33f, 0.95f), Ring(0.44f, 0.12f, 0.24f, 0.42f, 0.9f)); s.Box(black, V(0, 0.338f, 0.12f), V(0.25f, 0.012f, 0.36f));
        Hull(body, Ring(-0.74f, 0.05f, 0.60f, 0.70f), Ring(-0.55f, 0.12f, 0.46f, 0.70f), Ring(-0.28f, 0.14f, 0.28f, 0.70f), Ring(-0.10f, 0.12f, 0.27f, 0.68f));
        Hull(seat, Ring(-0.62f, 0.10f, 0.70f, 0.77f), Ring(-0.40f, 0.14f, 0.69f, 0.80f, 0.85f), Ring(-0.15f, 0.12f, 0.68f, 0.78f, 0.85f), Ring(-0.02f, 0.07f, 0.68f, 0.74f));
        s.Rod(steel, V(-0.09f, 0.27f, -0.62f), V(-0.10f, 0.40f, -0.25f), 0.022f).Rod(steel, V(0.09f, 0.27f, -0.62f), V(0.10f, 0.40f, -0.25f), 0.022f).Rod(steel, V(-0.10f, 0.30f, -0.60f), V(-0.11f, 0.62f, -0.50f), 0.026f).Rod(steel, V(0.10f, 0.30f, -0.60f), V(0.11f, 0.62f, -0.50f), 0.026f);
        s.Box(red, V(0, 0.63f, -0.755f), V(0.13f, 0.05f, 0.02f)).Box(Models.Mat("E8E8E4", 0.3f, 0.25f), V(0, 0.50f, -0.72f), V(0.20f, 0.13f, 0.01f)).Rod(steel, V(-0.12f, 0.22f, 0.02f), V(-0.24f, 0.03f, -0.05f), 0.012f);
        s.Rod(black, V(-0.12f, 0.72f, -0.58f), V(-0.12f, 0.76f, -0.86f), 0.012f).Rod(black, V(0.12f, 0.72f, -0.58f), V(0.12f, 0.76f, -0.86f), 0.012f).Rod(black, V(-0.12f, 0.76f, -0.86f), V(0.12f, 0.76f, -0.86f), 0.012f); foreach (int k in new[] { -1, 1 }) s.Rod(Models.Mat("FF9A1E", 0.5f, 0.6f), V(k * 0.10f, 0.60f, -0.735f), V(k * 0.17f, 0.60f, -0.745f), 0.018f, -1, 6).Rod(rubber, V(k * 0.13f, 0.30f, 0.02f), V(k * 0.20f, 0.30f, 0.02f), 0.018f, -1, 6); s.Make("Body", e.root);
        if (courier)
        {
            Crate(e, V(0, 0.775f, -0.70f));
        }
        e.front = new GameObject("Front").transform; e.front.SetParent(e.root, false); e.front.localPosition = V(0, 0.36f, 0.50f); s = new Shape();
        // 前围板、车把、大灯、后视镜；坐标相对转向轴
        Hull(body, Ring(0.055f, 0.15f, -0.08f, 0.36f, 0.72f), Ring(0.10f, 0.13f, -0.10f, 0.38f, 0.65f)); Hull(body, Ring(-0.075f, 0.10f, 0.37f, 0.54f, 0.8f), Ring(0, 0.135f, 0.345f, 0.56f, 0.8f), Ring(0.07f, 0.12f, 0.355f, 0.55f, 0.8f), Ring(0.105f, 0.085f, 0.385f, 0.52f, 0.85f)); s.Rod(black, V(0, 0.455f, 0.085f), V(0, 0.455f, 0.116f), 0.068f, 0.064f, Rough ? 8 : 24).Rod(white, V(0, 0.455f, 0.10f), V(0, 0.455f, 0.120f), 0.052f, 0.046f, Rough ? 8 : 24).Box(Models.Mat("4FE0C8", 0.4f, 1.3f), V(0, 0.565f, -0.02f), V(0.12f, 0.008f, 0.06f));
        s.Rod(steel, V(0, -0.02f, 0.05f), V(0, 0.52f, -0.03f), 0.02f).Rod(black, V(-0.13f, 0.57f, -0.03f), V(-0.33f, 0.62f, -0.13f), 0.017f).Rod(black, V(0.13f, 0.57f, -0.03f), V(0.33f, 0.62f, -0.13f), 0.017f).Rod(black, V(-0.13f, 0.57f, -0.03f), V(0.13f, 0.57f, -0.03f), 0.018f);
        foreach (int k in new[] { -1, 1 }) { s.Rod(black, V(k * 0.19f, 0.59f, -0.06f), V(k * 0.27f, 0.78f, -0.05f), 0.007f).Rod(black, V(k * 0.285f, 0.815f, -0.030f), V(k * 0.285f, 0.815f, -0.055f), 0.036f, 0.055f, Rough ? 8 : 20).Rod(steel, V(k * 0.285f, 0.815f, -0.054f), V(k * 0.285f, 0.815f, -0.057f), 0.049f, -1, Rough ? 8 : 20).Rod(steel, V(k * 0.065f, -0.05f, 0.09f), V(k * 0.065f, -0.12f, 0.16f), 0.018f).Rod(steel, V(k * 0.065f, -0.12f, 0.16f), V(k * 0.065f, -0.13f, 0.17f), 0.02f); }
        Hull(body, Ring(0.02f, 0.05f, 0.04f, 0.09f), Ring(0.17f, 0.065f, 0.08f, 0.13f), Ring(0.34f, 0.05f, 0.02f, 0.07f)); s.Box(black, V(0, 0.62f, 0.0f), V(0.075f, 0.15f, 0.012f)).Box(Models.Mat("7FB6FF", 0.5f, 1.1f), V(0, 0.62f, -0.008f), V(0.066f, 0.135f, 0.004f)); s.Make("Bar", e.front);
        Transform W(Transform p, Vector3 at) { var q = new Shape(); q.Wheel(rubber, black, Vector3.zero, 0.23f, 0.085f); for (int k = 0; k < 5; k++) { float a = k * Mathf.PI * 0.4f; foreach (int i in new[] { -1, 1 }) q.Rod(steel, V(i * 0.040f, 0, 0), V(i * 0.037f, Mathf.Cos(a) * 0.145f, Mathf.Sin(a) * 0.145f), 0.012f, -1, 5); } var g = q.Make("Wheel", p).transform; g.localPosition = at; return g; }
        e.wheelF = W(e.front, V(0, -0.13f, 0.17f)); e.wheelB = W(e.root, V(0, 0.23f, -0.62f)); return e;
    }

    /// 巡逻车：白车蓝条，车顶红蓝灯轮流闪
    /// 公交车：自己设计的造型，米白车身、青绿裙边、车头电子路牌
    public const float BusL = 9.6f;
    /// 路上实际的车长：模型是 12 米的城市公交，自己画的是 9.6 米
    public static float BusLen => CarKit.HasReal("bus") ? 12.1f : BusL;
    static int busNo; static readonly string[] BusHue = { "2E8C86", "DCDFDC", "2C62A8", "B3262B" };
    public static Transform MakeBus(string line)
    {
        if (!CarKit.HasReal("bus")) return BusKit.Make(line);
        var t = CarKit.Bus(BusHue[busNo++ % BusHue.Length]); Signs.Face.RequestCharactersInTexture(line, 64, FontStyle.Bold); var led = new Color(1, 0.55f, 0.12f);
        void L(float h, Vector3 at, float yaw) { var q = Signs.Text(line, h, led, 2.4f, t); q.localPosition = at; q.localRotation = Quaternion.Euler(0, yaw, 0); }
        L(0.26f, V(0, 2.72f, 6.0f), 180); L(0.24f, V(0, 2.72f, -6.06f), 0); L(0.18f, V(1.30f, 2.55f, 3.9f), -90); return t;
    }

    public static Transform MakePatrol(out GameObject red, out GameObject blue)
    {
        if (World.Real)
        {
            var c = CarKit.Pack("sedan", "E9EAEC", true, false); var b = new Shape(); b.Box(Models.Mat("17181A", 0.4f), V(0, 1.42f, -0.15f), V(1.05f, 0.04f, 0.24f)); b.Make("Bar", c); GameObject A(string h, float x) { var q = new Shape(); q.Prism(Models.Mat(h, 0.3f, 9), V(x, 1.49f, -0.15f), V(0.42f, 0.11f, 0.20f), 0.9f, 0.8f); return q.Make("Lamp", c); } red = A("FF1A10", -0.27f); blue = A("1E5BFF", 0.27f);
            foreach (int k in new[] { 1, -1 }) { var q = Signs.Text("巡逻", 0.24f, new Color(0.02f, 0.06f, 0.35f), 1, c); q.localPosition = V(k * 1.0f, 0.70f, -0.1f); q.localRotation = Quaternion.Euler(0, -90 * k, 0); } return c;
        }
        var t = MakeCar("E9EAEC", false, true); var s = new Shape(); s.Box(Models.Mat("1D4FA8", 0.6f), V(0, 0.62f, 0), V(1.85f, 0.14f, 2.9f)).Box(Models.Mat("17181A", 0.4f), V(0, 1.50f, -0.1f), V(1.05f, 0.04f, 0.24f)); s.Make("Stripe", t); GameObject L(string c, float x) { var q = new Shape(); q.Prism(Models.Mat(c, 0.3f, 9), V(x, 1.57f, -0.1f), V(0.42f, 0.11f, 0.20f), 0.9f, 0.8f); return q.Make("Lamp", t); } red = L("FF1A10", -0.27f); blue = L("1E5BFF", 0.27f);
        foreach (int k in new[] { 1, -1 }) { var q = Signs.Text("巡逻", 0.2f, new Color(0.02f, 0.05f, 0.2f), 1, t); q.localPosition = V(k * 0.95f, 0.80f, 0.1f); q.localRotation = Quaternion.Euler(0, -90 * k, 0); } return t;
    }

    /// 江鸥（虚构品牌）：1 轿车，2 SUV，3 跑车。前后都是一条贯穿的灯带
    public static Transform MakeGull(int kind, string hue = "")
    {
        if (kind >= Life.Base) return CarKit.Real(Life.RealFile[kind - Life.Base], hue); if (World.Real) return kind == 3 ? GullR.Make(hue == "" ? "B8330F" : hue) : kind == 1 ? CarKit.Sedan(hue == "" ? "4F7486" : hue) : CarKit.Suv(hue);
        Material body = Models.Mat(hue != "" ? hue : new[] { "", "C9D6DC", "1F4A45", "D8481E" }[kind], 0.9f, 0, 0.3f), glass = Models.Mat("06080A", 0.97f), black = Models.Mat("101113", 0.4f), rubber = Models.Mat("0D0D0E", 0.1f), rim = Models.Mat(kind == 3 ? "3A3C40" : "AEB4B8", 0.8f, 0, 0.8f), head = Models.Mat("F2F7FF", 0.4f, 7), tail = Models.Mat("FF1A12", 0.4f, 3.5f), plate = Models.Mat("8FD0A0", 0.4f, 0.25f); var s = new Shape();
        // 每圈：z、半宽、底、腰线、顶、顶半宽
        float[][] B = kind == 1 ? new[] { new[] { -2.44f, .70f, .40f, .84f, .94f, .56f }, new[] { -2.30f, .86f, .27f, .92f, 1.03f, .70f }, new[] { -1.6f, .94f, .20f, .93f, 1.03f, .78f }, new[] { 0, .95f, .18f, .90f, .98f, .80f }, new[] { 1.2f, .94f, .19f, .84f, .92f, .76f }, new[] { 2.0f, .88f, .22f, .72f, .79f, .66f }, new[] { 2.42f, .70f, .32f, .58f, .63f, .50f } }
            : kind == 2 ? new[] { new[] { -2.38f, .76f, .46f, 1.00f, 1.10f, .62f }, new[] { -2.24f, .92f, .34f, 1.06f, 1.17f, .76f }, new[] { -1.5f, .97f, .27f, 1.06f, 1.15f, .82f }, new[] { 0, .98f, .25f, 1.04f, 1.12f, .84f }, new[] { 1.2f, .97f, .26f, 1.02f, 1.11f, .82f }, new[] { 2.1f, .91f, .30f, .93f, 1.02f, .74f }, new[] { 2.40f, .76f, .40f, .78f, .84f, .60f } }
            : new[] { new[] { -2.26f, .78f, .34f, .80f, .90f, .64f }, new[] { -2.10f, .94f, .22f, .86f, .96f, .74f }, new[] { -1.4f, 1.0f, .15f, .84f, .93f, .78f }, new[] { -.1f, .94f, .13f, .74f, .82f, .76f }, new[] { 1.1f, .97f, .14f, .72f, .82f, .72f }, new[] { 1.9f, .92f, .16f, .58f, .66f, .62f }, new[] { 2.32f, .72f, .24f, .42f, .47f, .50f } };
        float[][] G = kind == 1 ? new[] { new[] { -2.0f, 1.00f, .68f, 1.04f, .60f }, new[] { -1.15f, .98f, .80f, 1.36f, .56f }, new[] { -.2f, .95f, .82f, 1.46f, .60f }, new[] { .35f, .94f, .81f, 1.42f, .58f }, new[] { 1.45f, .88f, .72f, .91f, .66f } }
            : kind == 2 ? new[] { new[] { -2.12f, 1.12f, .74f, 1.18f, .70f }, new[] { -1.80f, 1.12f, .80f, 1.62f, .62f }, new[] { -.4f, 1.10f, .84f, 1.72f, .66f }, new[] { .30f, 1.09f, .84f, 1.68f, .64f }, new[] { 1.25f, 1.07f, .76f, 1.11f, .70f } }
            : new[] { new[] { -1.75f, .92f, .66f, .95f, .58f }, new[] { -.85f, .86f, .74f, 1.15f, .50f }, new[] { -.25f, .80f, .76f, 1.21f, .54f }, new[] { .15f, .79f, .76f, 1.18f, .52f }, new[] { 1.25f, .77f, .68f, .80f, .62f } };
        Vector3[] Ring(float[] q) => new[] { V(q[1] * .93f, q[2], q[0]), V(q[1], q[2] + (q[3] - q[2]) * .35f, q[0]), V(q[1] * .985f, q[3], q[0]), V(q[5], q[4], q[0]), V(-q[5], q[4], q[0]), V(-q[1] * .985f, q[3], q[0]), V(-q[1], q[2] + (q[3] - q[2]) * .35f, q[0]), V(-q[1] * .93f, q[2], q[0]) };
        var rs = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(B, Ring)); s.Loft(body, rs); var e = (Vector3[])rs[0].Clone(); System.Array.Reverse(e); s.Poly(body, e).Poly(body, rs[6]); s.Loft(glass, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(G, q => new[] { V(q[2], q[1], q[0]), V(q[4], q[3], q[0]), V(-q[4], q[3], q[0]), V(-q[2], q[1], q[0]) })));
        Vector3[] Top(float[] q, float dz) => new[] { V(q[4] + .02f, q[3] - .02f, q[0] + dz), V(q[4] * .85f, q[3] + .018f, q[0] + dz), V(-q[4] * .85f, q[3] + .018f, q[0] + dz), V(-q[4] - .02f, q[3] - .02f, q[0] + dz) }; s.Loft(kind == 2 ? black : body, Top(G[1], -.03f), Top(G[2], 0), Top(G[3], .04f));
        float wr = kind == 2 ? .37f : .345f, zf = kind == 3 ? 1.40f : 1.48f, zb = kind == 3 ? -1.32f : -1.46f, fy = B[6][4] - .02f, by = B[0][3] + .01f;
        foreach (int k in new[] { -1, 1 })
        {
            s.Rod(body, V(k * G[3][4], G[3][3], G[3][0]), V(k * G[4][2], G[4][1], G[4][0]), .032f).Rod(body, V(k * G[1][4], G[1][3], G[1][0]), V(k * G[0][2], G[0][1], G[0][0]), kind == 2 ? .07f : .045f); if (kind != 3) s.Rod(black, V(k * (G[2][4] + .02f), G[2][3] - .02f, -.4f), V(k * (G[2][2] + .01f), G[2][1], -.4f), .03f); s.Prism(black, V(k * 1.02f, G[4][1] + .06f, .95f), V(.2f, .11f, .10f), .85f, .7f);
            foreach (float z in new[] { zf, zb }) { s.Wheel(black, black, V(k * .855f, wr + .03f, z), wr + .06f, .17f, 24).Wheel(rubber, rim, V(k * .86f, wr, z), wr, .19f, 24); for (int q = 0; q < 10; q++) { float a = q * Mathf.PI * .2f; s.Rod(q % 2 == 0 ? rim : black, V(k * .957f, wr, z), V(k * .952f, wr + Mathf.Cos(a) * wr * .66f, z + Mathf.Sin(a) * wr * .66f), .016f, -1, 5); } }
            s.Rod(head, V(0, fy, B[6][0] + .015f), V(k * B[6][5], fy, B[6][0] + .01f), .016f, -1, 5).Rod(head, V(k * B[6][5], fy, B[6][0] + .01f), V(k * B[5][1] * .97f, fy + .05f, B[5][0] + .12f), .020f, -1, 5).Rod(tail, V(0, by, B[0][0] - .015f), V(k * B[0][5] * 1.15f, by, B[0][0] - .01f), .018f, -1, 5).Rod(tail, V(k * B[0][5] * 1.15f, by, B[0][0] - .01f), V(k * B[1][1] * .99f, by + .03f, B[1][0] + .05f), .022f, -1, 5);
        }
        s.Box(plate, V(0, B[0][2] + .16f, B[0][0] - .012f), V(.46f, .13f, .012f)).Box(plate, V(0, B[6][2] + .04f, B[6][0] + .012f), V(.46f, .12f, .012f)); if (kind == 3) s.Box(black, V(0, 1.06f, -2.12f), V(1.5f, .025f, .26f)).Box(black, V(.55f, .99f, -2.1f), V(.03f, .14f, .14f)).Box(black, V(-.55f, .99f, -2.1f), V(.03f, .14f, .14f)); return s.Make("Gull").transform;
    }

    public static readonly string[] Paints = { "E9EAEC", "1B1C1F", "8C9298", "2D4A73", "7E1F22", "C9CCD0" };
    static int next, turnReal; static readonly string[] OnRoad = { "my", "su7", "et7", "m3", "yu7", "es7", "my", "m9", "mx", "ms", "m3", "ct", "g63", "su7", "tur", "my", "bent", "et7", "ghost", "m3", "f8", "yu7", "rev" }; static readonly string[] Kinds = { "sedan", "hatchback", "wagon", "sedan", "compact", "suv", "minivan", "sedan" };
    /// 出租车顶灯
    public static void TaxiTop(Transform c) { var k = new Shape(); k.Prism(Models.Mat("FFF0C8", 0.3f, 2.2f), V(0, 1.49f, -0.15f), V(0.52f, 0.15f, 0.17f), 0.85f, 0.6f); k.Make("Sign", c); foreach (int d in new[] { 0, 1 }) { var q = Signs.Text("出租", 0.12f, new Color(0.6f, 0.05f, 0.03f), 1, c); q.localPosition = V(0, 1.49f, d == 0 ? -0.24f : -0.06f); q.localRotation = Quaternion.Euler(0, d * 180, 0); } }
    public static Transform MakeCar(string paint, bool taxi, bool lights, bool own = false)
    {
        if (World.Real)
        {
            string kind = own || taxi ? "sedan" : Kinds[next++ % Kinds.Length], hue = taxi ? "12A5A0" : paint; if (!own && !taxi && next % 3 == 0) { string rk = OnRoad[turnReal++ % OnRoad.Length]; if (CarKit.HasReal(rk)) { kind = "real:" + rk; hue = turnReal % 2 == 0 ? "" : paint; } } else { string rk = kind switch { "hatchback" => "dolphin", "wagon" => "rs6", "compact" => "mini", "minivan" => "z009", _ => null }; if (rk != null && CarKit.HasReal(rk)) { kind = "real:" + rk; hue = next % 2 == 0 ? "" : paint; } } var c = kind.StartsWith("real:") ? CarKit.Real(kind.Substring(5), hue, true, lights) : kind == "suv" ? CarKit.Suv(hue, true, lights) : CarKit.Pack(kind, hue, lights, own); if (!own) { var f = c.gameObject.AddComponent<Fine>(); f.paint = hue; f.kind = kind; f.taxi = taxi; f.far = c.GetComponentsInChildren<Renderer>(); } if (taxi) { TaxiTop(c); c.GetComponent<Fine>().far = c.GetComponentsInChildren<Renderer>(); } return c;
        }
        Material body = Models.Mat(taxi ? "12A5A0" : paint, 0.85f, 0, 0.25f), glass = Models.Mat("07090B", 0.96f), black = Models.Mat("121315", 0.3f), hub = Models.Mat("9BA0A4", 0.7f, 0, 0.8f), rubber = Models.Mat("0D0D0E", 0.1f), chrome = Models.Mat("C8CCD0", 0.9f, 0, 0.9f);
        Material head = Models.Mat("FFF3D8", 0.4f, lights ? 7 : 0.05f), tail = Models.Mat("FF1E14", 0.4f, lights ? 3 : 0.12f); var s = new Shape();
        Vector3[] B(float z, float w, float y0, float yb, float yt, float wt) => new[] { V(w * 0.93f, y0, z), V(w, y0 + (yb - y0) * 0.35f, z), V(w * 0.985f, yb, z), V(wt, yt, z), V(-wt, yt, z), V(-w * 0.985f, yb, z), V(-w, y0 + (yb - y0) * 0.35f, z), V(-w * 0.93f, y0, z) };
        var r = new[] { B(-2.32f, 0.72f, 0.36f, 0.78f, 0.88f, 0.55f), B(-2.22f, 0.84f, 0.27f, 0.86f, 0.98f, 0.66f), B(-1.75f, 0.91f, 0.22f, 0.92f, 1.03f, 0.74f), B(-0.6f, 0.92f, 0.20f, 0.93f, 1.00f, 0.80f), B(0.75f, 0.92f, 0.20f, 0.90f, 0.98f, 0.79f), B(1.55f, 0.90f, 0.22f, 0.80f, 0.89f, 0.70f), B(2.12f, 0.83f, 0.24f, 0.68f, 0.76f, 0.58f), B(2.30f, 0.68f, 0.32f, 0.60f, 0.66f, 0.46f) }; s.Loft(body, r); var c0 = (Vector3[])r[0].Clone(); System.Array.Reverse(c0); s.Poly(body, c0).Poly(body, r[7]);
        Vector3[] C(float z, float y, float w, float yt, float wt) => new[] { V(w, y, z), V(wt, yt, z), V(-wt, yt, z), V(-w, y, z) }; s.Loft(glass, C(-1.72f, 0.96f, 0.72f, 1.02f, 0.60f), C(-0.98f, 0.96f, 0.80f, 1.40f, 0.56f), C(-0.35f, 0.96f, 0.82f, 1.47f, 0.60f), C(0.25f, 0.96f, 0.81f, 1.44f, 0.58f), C(1.10f, 0.94f, 0.74f, 0.97f, 0.66f));
        Vector3[] T(float z, float y, float w) => new[] { V(w, y - 0.035f, z), V(w * 0.86f, y, z), V(-w * 0.86f, y, z), V(-w, y - 0.035f, z) }; s.Loft(body, T(-1.05f, 1.385f, 0.55f), T(-0.35f, 1.485f, 0.62f), T(0.28f, 1.455f, 0.60f), T(0.36f, 1.425f, 0.56f));
        foreach (int k in new[] { -1, 1 })
        {
            s.Rod(body, V(k * 0.58f, 1.42f, 0.30f), V(k * 0.76f, 0.96f, 1.00f), 0.028f).Rod(body, V(k * 0.57f, 1.38f, -1.00f), V(k * 0.72f, 0.99f, -1.62f), 0.045f).Rod(black, V(k * 0.615f, 1.45f, -0.38f), V(k * 0.825f, 0.95f, -0.38f), 0.032f).Rod(chrome, V(k * 0.90f, 0.935f, 0.85f), V(k * 0.89f, 0.955f, -1.4f), 0.010f);
            s.Prism(body, V(k * 0.98f, 1.0f, 0.78f), V(0.20f, 0.13f, 0.10f), 0.85f, 0.7f).Box(black, V(k * 0.925f, 0.80f, 0.20f), V(0.012f, 0.02f, 0.16f)).Box(black, V(k * 0.93f, 0.80f, -0.80f), V(0.012f, 0.02f, 0.16f)).Box(black, V(k * 0.918f, 0.27f, -0.05f), V(0.02f, 0.08f, 2.2f));
            foreach (float z in new[] { 1.42f, -1.36f }) { s.Wheel(black, black, V(k * 0.835f, 0.36f, z), 0.40f, 0.20f, 22).Wheel(rubber, hub, V(k * 0.86f, 0.325f, z), 0.325f, 0.20f, 22); for (int q = 0; q < 5; q++) { float a = q * Mathf.PI * 0.4f; s.Rod(chrome, V(k * 0.955f, 0.325f, z), V(k * 0.952f, 0.325f + Mathf.Cos(a) * 0.20f, z + Mathf.Sin(a) * 0.20f), 0.022f); } }
            s.Prism(head, V(k * 0.60f, 0.63f, 2.215f), V(0.30f, 0.10f, 0.12f), 0.9f, 0.6f).Prism(tail, V(k * 0.62f, 0.80f, -2.265f), V(0.34f, 0.12f, 0.10f), 0.9f, 0.8f);
        }
        s.Box(black, V(0, 0.45f, 2.28f), V(0.9f, 0.15f, 0.06f)).Box(Models.Mat("1D52A8", 0.4f, 0.3f), V(0, 0.52f, -2.335f), V(0.44f, 0.14f, 0.012f)).Box(Models.Mat("1D52A8", 0.4f, 0.3f), V(0, 0.36f, 2.315f), V(0.44f, 0.13f, 0.012f)).Box(black, V(0, 0.24f, 0), V(1.5f, 0.1f, 4.0f));
        if (taxi) s.Prism(Models.Mat("FFF0C8", 0.3f, 2.2f), V(0, 1.55f, -0.1f), V(0.52f, 0.15f, 0.17f), 0.85f, 0.6f).Box(Models.Mat("F4D23A", 0.7f), V(0, 0.60f, 0), V(1.846f, 0.10f, 2.5f)); var t = s.Make("Car").transform;
        if (taxi) { var q = Signs.Text("出租", 0.12f, new Color(0.6f, 0.05f, 0.03f), 1, t); q.localPosition = V(0, 1.55f, -0.185f); q = Signs.Text("出租", 0.12f, new Color(0.6f, 0.05f, 0.03f), 1, t); q.localPosition = V(0, 1.55f, -0.015f); q.localRotation = Quaternion.Euler(0, 180, 0); }
        return t;
    }
}

/// 招牌文字
public static class Signs
{
    static Font font; static readonly System.Collections.Generic.Dictionary<float, Material> mats = new System.Collections.Generic.Dictionary<float, Material>();
    public static Font Face { get { if (!font) { font = Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Hiragino Sans GB", "STHeiti" }, 64); Font.textureRebuilt += f => { if (f == font) foreach (var m in mats.Values) m.mainTexture = f.material.mainTexture; }; } return font; } }
    public static Transform Text(string s, float height, Color c, float boost, Transform parent)
    {
        if (!mats.TryGetValue(boost, out var m)) { mats[boost] = m = new Material(Resources.Load<Shader>("TextLit")) { mainTexture = Face.material.mainTexture }; m.SetFloat("_Boost", boost); }
        var g = new GameObject("Text"); g.transform.SetParent(parent, false); var t = g.AddComponent<TextMesh>(); t.font = Face; t.fontSize = 64; t.fontStyle = FontStyle.Bold; t.text = s; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.characterSize = height * 10 / 64f; t.lineSpacing = 0.82f; t.color = c; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g.transform;
    }
}
