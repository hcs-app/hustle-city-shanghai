using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 高架的梁、墩、护栏、声屏障、指示牌，和各种路灯
public partial class World
{
    /// 路灯：大路是双挑臂（高的照车道，矮的照人行道），小路是单臂。to 朝马路
    Vector3 LampPost(Vector2 o, Vector2 to, float y0, bool big, bool walk)
    {
        Material pole = Models.Mat("4A5258", 0.5f, 0, 0.35f), dark = Models.Mat("2A2E32", 0.4f), led = Models.Mat("FFE2B0", 0.2f, 6), head = Models.Mat("5A6268", 0.5f, 0, 0.35f); float H = big ? 9.2f : 6.8f, reach = big ? 2.6f : 1.8f; Vector3 T = U(to), Side = Vector3.Cross(Vector3.up, T);
        props.Rod(dark, U(o, y0), U(o, y0 + 0.10f), 0.24f, -1, 8).Rod(pole, U(o, y0 + 0.1f), U(o, y0 + 1.1f), 0.14f, 0.12f, 8).Rod(pole, U(o, y0 + 1.1f), U(o, y0 + H - 1.2f), 0.095f, 0.065f, 8); Slab(props, dark, o + to * 0.135f, y0 + 0.65f, to, 0.13f, 0.42f, 0.02f);
        Vector3 Head(Vector3 dir, float hy, float len, float size)
        {
            Vector3 last = U(o, y0 + hy - 1.2f); for (int k = 1; k <= 5; k++) { float a = k / 5f * 1.45f; var q = U(o, y0 + hy - 1.2f) + dir * (len * (1 - Mathf.Cos(a)) / (1 - Mathf.Cos(1.45f))) + Vector3.up * (1.2f * Mathf.Sin(a)); props.Rod(pole, last, q, 0.05f, 0.042f, 6); last = q; }
            // 扁平的灯头，下面一条发光面
            Vector3 L = dir * size, W = Vector3.Cross(Vector3.up, dir) * size * 0.42f, c0 = last + dir * size * 0.4f; Vector3 P(float a, float b, float h) => c0 + L * a + W * b + Vector3.up * h; props.Poly(head, P(-0.5f, -0.5f, 0.09f), P(-0.5f, 0.5f, 0.09f), P(0.5f, 0.35f, 0.05f), P(0.5f, -0.35f, 0.05f)); foreach (var (m, h, s) in new[] { (head, -0.02f, 1f), (led, -0.03f, 0.8f) }) props.Poly(m, P(0.5f * s, -0.35f * s, h), P(0.5f * s, 0.35f * s, h), P(-0.5f * s, 0.5f * s, h), P(-0.5f * s, -0.5f * s, h)).Poly(m, P(-0.5f * s, -0.5f * s, h), P(-0.5f * s, 0.5f * s, h), P(0.5f * s, 0.35f * s, h), P(0.5f * s, -0.35f * s, h));
            foreach (int z in new[] { -1, 1 }) { Vector3 a = P(-0.5f, 0.5f * z, -0.02f), b = P(0.5f, 0.35f * z, -0.02f), e = P(0.5f, 0.35f * z, 0.05f), f = P(-0.5f, 0.5f * z, 0.09f); props.Poly(head, a, b, e, f).Poly(head, f, e, b, a); } { Vector3 a = P(0.5f, -0.35f, -0.02f), b = P(0.5f, 0.35f, -0.02f), e = P(0.5f, 0.35f, 0.05f), f = P(0.5f, -0.35f, 0.05f); props.Poly(head, a, b, e, f).Poly(head, f, e, b, a); }
            return c0 + Vector3.down * 0.1f;
        }
        var at = Head(T, H, reach, big ? 0.85f : 0.65f); if (walk) Head(-T, H * 0.55f, 1.0f, 0.5f); return at;
    }

    /// 桥墩：圆柱加盖梁；宽桥两根柱
    void Pier(Vector2 m, Vector2 s, float under, float w)
    {
        Material con = Models.Mat("7C7E7F", 0.12f), pipe = Models.Mat("A3A5A2", 0.3f), stripe = Models.Mat("C99A2A", 0.3f), black = Models.Mat("1C1E20", 0.3f), pad = Models.Mat("35383A", 0.2f); bool two = w > 7.5f; float cap = Mathf.Min(1.5f, under * 0.3f), reach = w * 0.62f, y = under - 0.18f; var d = new Vector2(-s.y, s.x);
        foreach (int k in two ? new[] { -1, 1 } : new[] { 0 })
        {
            var p = m + s * k * w * 0.36f; float R = two ? 0.72f : 0.95f; props.Rod(con, U(p), U(p, y - cap), R, -1, 14); for (int j = 0; j < 4; j++) props.Rod(j % 2 == 0 ? stripe : black, U(p, 0.25f + j * 0.28f), U(p, 0.53f + j * 0.28f), R + 0.015f, -1, 14); props.Rod(pipe, U(p + d * (R + 0.07f), 0.1f), U(p + d * (R + 0.07f), y), 0.07f, -1, 6);
        }
        Vector3 P(float a, float b, float h) => U(m + s * a + d * b, h); float lo = two ? w * 0.36f + 0.8f : 1.1f, t = 0.85f; foreach (int q in new[] { -1, 1 }) { Vector3 a = P(-reach, t * q, y), b = P(reach, t * q, y), e = P(reach, t * q, y - 0.6f), f = P(lo, t * q, y - cap), g = P(-lo, t * q, y - cap), h = P(-reach, t * q, y - 0.6f); props.Poly(con, a, b, e, f, g, h).Poly(con, h, g, f, e, b, a); Vector3 u0 = P(reach * q, -t, y), u1 = P(reach * q, t, y), u2 = P(reach * q, t, y - 0.6f), u3 = P(reach * q, -t, y - 0.6f), l2 = P(lo * q, t, y - cap), l3 = P(lo * q, -t, y - cap); props.Poly(con, u0, u1, u2, u3).Poly(con, u3, u2, u1, u0).Poly(con, u3, u2, l2, l3).Poly(con, l3, l2, u2, u3); }
        foreach (float a in new[] { -0.4f, 0.4f }) props.Box(pad, P(a * w, 0, under - 0.09f), V(0.7f, 0.18f, 0.7f));
    }

    /// 跨在路上的指示牌
    void Gantry(Vector2 m, Vector2 d, float y, float w, int kind)
    {
        Material steel = Models.Mat("8D9498", 0.5f, 0, 0.5f), green = Models.Mat("0F6B45", 0.35f, 0.35f), blue = Models.Mat("1B4F93", 0.35f, 0.35f), rim = Models.Mat("E6E8E6", 0.3f, 0.4f); var s = new Vector2(d.y, -d.x); foreach (int q in new[] { -1, 1 }) props.Rod(steel, U(m + s * q * (w + 0.15f), y), U(m + s * q * (w + 0.15f), y + 7.3f), 0.15f, 0.13f, 8);
        foreach (float h in new[] { 5.9f, 7.2f }) props.Rod(steel, U(m - s * (w + 0.15f), y + h), U(m + s * (w + 0.15f), y + h), 0.07f, -1, 6); for (float x = -w; x < w; x += 1.3f) props.Rod(steel, U(m + s * x, y + 5.9f), U(m + s * (x + 0.65f), y + 7.2f), 0.035f, -1, 4).Rod(steel, U(m + s * (x + 0.65f), y + 7.2f), U(m + s * (x + 1.3f), y + 5.9f), 0.035f, -1, 4);
        string[] txt = kind % 3 == 0 ? new[] { "出口 300米", "直行" } : kind % 3 == 1 ? new[] { "保持车距", "减速慢行" } : new[] { "靠右行驶", "前方汇入" }; for (int k = 0; k < 2; k++) { var o = m + s * (k == 0 ? 0.45f : -0.45f) * w - d * 0.16f; float W = Mathf.Min(3.8f, w * 0.8f); Slab(props, rim, o, y + 6.5f, -d, W + 0.12f, 1.62f, 0.05f); Slab(props, k == 0 ? green : blue, o - d * 0.03f, y + 6.5f, -d, W, 1.5f, 0.05f); Sign(txt[k], Mathf.Min(0.62f, (W - 0.4f) / txt[k].Length), Color.white, 1.1f, U(o - d * 0.075f, y + 6.5f), Quaternion.LookRotation(U(d))); }
    }

    /// 刷在路面上的字，沿行车方向拉长，开车时看着才正常
    void Paint(string v, Vector3 at, Vector2 d, float size, Color col, Quaternion turn) => Yard.Do(() => { var t = Signs.Text(v, size, col, 0.35f, root); t.position = at; t.rotation = turn; var k = t.localScale; k.y *= 2.1f; t.localScale = k; t.gameObject.layer = 4; });
    void RoadText(Road r, Vector2 p, Vector2 d, Vector2 s, float t, float t0, float t1, Material yellow)
    {
        if (r.cls > 3 || r.lanes < 2 || t1 - t0 < 60) return; bool bus = BusLane(r, t0, t1);
        foreach (int fw in r.one ? new[] { 1 } : new[] { 1, -1 })
        {
            var e = d * fw; var u = s * fw; float Lane(int k) => r.one ? (k + 0.5f) * 3.4f - r.lanes * 1.7f : (k + 0.5f) * 3.35f; float run = fw > 0 ? t - t0 : t1 - t, rest = fw > 0 ? t1 - t : t - t0;
            // 公交专用道：最右一条，黄色虚线隔开
            if (bus && run > 14 && rest > 40 && Mathf.Repeat(t, 6) < 3.5f) { var q = p + u * (Lane(r.lanes - 1) - 1.62f); var w = new Vector2(d.y, -d.x) * 0.1f; var h = d * 0.26f; marks.Poly(yellow, U(q - w - h, 0.014f), U(q - w + h, 0.014f), U(q + w + h, 0.014f), U(q + w - h, 0.014f)); }
            if (run < 22 || rest < 34 || Mathf.Floor(run / 0.5f) != Mathf.Floor(22 / 0.5f) && Mathf.Repeat(run - 22, 110) >= 0.5f) continue; var turn = Quaternion.LookRotation(Vector3.down, U(e));
            for (int k = 0; k < r.lanes; k++) { if (bus && k == r.lanes - 1) { string v = "公交专用"; for (int j = 0; j < 4; j++) Paint(v[j].ToString(), U(p + u * Lane(k) + e * j * 3.6f, 0.02f), e, 1.45f, new Color(0.80f, 0.60f, 0.16f), turn); } else if (k == 0) Paint(r.cls < 2 ? "60" : r.cls == 2 ? "50" : "40", U(p + u * Lane(k), 0.02f), e, 1.5f, new Color(0.75f, 0.75f, 0.72f), turn); }
        }
    }

    static bool BusLane(Road r, float t0, float t1) => r.lanes >= 3 && (r.cls == 1 || r.cls == 2) && t1 - t0 >= 60;
    /// 和这条路挨着或重叠的地面路；rank 小的优先画标线
    readonly Dictionary<Road, int> rank = new Dictionary<Road, int>();
    List<Road> Rivals(Road r) { if (rank.Count == 0) { int k = 0; foreach (var q in c.roads.OrderBy(q => q.cls).ThenByDescending(q => q.lanes).ThenByDescending(q => q.len)) rank[q] = k++; } return c.roads.Where(q => q != r && !q.over && q.x0 - q.half < r.x1 + r.half && q.x1 + q.half > r.x0 - r.half && q.z0 - q.half < r.z1 + r.half && q.z1 + q.half > r.z0 - r.half).ToList(); }
    /// 边线落进别的路面就不画；车道线只在别的路更优先时让开
    bool Under(List<Road> l, Road r, Vector2 p, bool edge)
    {
        foreach (var q in l) { if (!edge && rank[q] > rank[r]) continue; float R = q.half + (rank[q] < rank[r] ? 0.5f : edge ? -0.6f : -0.1f); if (p.x < q.x0 - R || p.x > q.x1 + R || p.y < q.z0 - R || p.y > q.z1 + R) continue; for (int i = 1; i < q.p.Count; i++) { var d = q.p[i] - q.p[i - 1]; float t = Vector2.Dot(p - q.p[i - 1], d) / Mathf.Max(0.01f, d.sqrMagnitude); if (t >= 0 && t <= 1 && (p - q.p[i - 1] - d * t).sqrMagnitude < R * R) return true; } }
        return false;
    }
    const int HN = 512; readonly float[] hi = new float[HN * HN]; Texture2D high;
    void High(Vector2 p, float radius) { float k = HN / Size, px = (p.x - RX) * k, pz = (p.y - RZ) * k, R = radius * k; for (int j = Mathf.Max(0, (int)(pz - R)); j <= Mathf.Min(HN - 1, (int)(pz + R)); j++) for (int i = Mathf.Max(0, (int)(px - R)); i <= Mathf.Min(HN - 1, (int)(px + R)); i++) { float q = ((i + 0.5f - px) * (i + 0.5f - px) + (j + 0.5f - pz) * (j + 0.5f - pz)) / (R * R); if (q < 1) hi[i + j * HN] += 0.8f * (1 - q) * (1 - q); } }
}
