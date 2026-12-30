using System.Collections.Generic;
using UnityEngine;

/// 高楼的体块：裙楼、收分、切角、竖线条、楼顶。都不超出原来的占地，造型是自己设计的
public partial class World
{
    /// 一段楼身：sx、sz 是长宽，ch 切角，(ox, oz) 相对楼中心的偏移
    void Mass(Walls w, House h, float ox, float oz, float sx, float sz, float y0, float y1, float ch, Color col, Material roof)
    {
        float a = sx / 2, b = sz / 2; ch = Mathf.Min(ch, Mathf.Min(a, b) * 0.8f); var p = ch < 0.1f ? new[] { new Vector2(-a, -b), new Vector2(-a, b), new Vector2(a, b), new Vector2(a, -b) } : new[] { new Vector2(-a + ch, -b), new Vector2(-a, -b + ch), new Vector2(-a, b - ch), new Vector2(-a + ch, b), new Vector2(a - ch, b), new Vector2(a, b - ch), new Vector2(a, -b + ch), new Vector2(a - ch, -b) };
        var c0 = h.World(ox, oz); var q = new Vector2[p.Length]; for (int i = 0; i < p.Length; i++) q[i] = h.World(ox + p[i].x, oz + p[i].y); float u = 0;
        for (int i = 0; i < q.Length; i++) { Vector2 s = q[i], e = q[(i + 1) % q.Length], m = (s + e) / 2, d = e - s; float L = d.magnitude; var n = new Vector2(d.y, -d.x) / L; if (Vector2.Dot(n, m - c0) < 0) n = -n; w.Quad(U(m), U(n), L, y0, y1, col, u); u += Mathf.Ceil(L / 1.5f) * 1.5f; }
        var top = new Vector3[q.Length]; for (int i = 0; i < q.Length; i++) top[i] = U(q[i], y1); props.Poly(roof, top);
    }
    /// 沿楼身一圈的水平线脚
    void Belt(Material m, House h, float ox, float oz, float sx, float sz, float y, float hgt, float deep) { foreach (int k in new[] { -1, 1 }) { Slab(props, m, h.World(ox + k * (sx / 2 + deep / 2), oz), y, h.Dir(k, 0), sz + deep * 2, hgt, deep); Slab(props, m, h.World(ox, oz + k * (sz / 2 + deep / 2)), y, h.Dir(0, k), sx + deep * 2, hgt, deep); } }

    void Tower(House h, Walls w, float H, float seed, bool near, bool shop)
    {
        float W = h.w, D = h.d, k = Fr(seed * 43.7f), slim = Mathf.Min(W, D); bool lu = h.x + c.org.x > 900 && h.x + c.org.x < 2500 && Mathf.Abs(h.z + c.org.y - 200) < 900; bool core = slim > (lu ? 8 : 20) && Core(new Vector2(h.x, h.z) + c.org), office = core || (Plain || h.kind != 1 || H > 150) && Fr(seed * 19.7f) < (H > 110 ? 0.8f : 0.4f); float skin = core ? 0.96f : 1; var col = new Color(seed, H / 600, 0, skin); var colS = new Color(seed, H / 600, shop ? 1 : 0, skin);
        Material flat = Models.Mat("3E4043", 0.1f), rim = Models.Mat("8E8B86", 0.15f), metal = Models.Mat(k < 0.5f ? "9BA3A8" : "5E666C", 0.55f, 0, 0.6f), mech = Models.Mat("6E7274", 0.25f), red = Models.Mat("FF2B1E", 0.3f, 6), crown = Models.Mat(Fr(seed * 7.7f) < 0.5f ? "FFD9A0" : "BFD8FF", 0.3f, 1.8f);
        void Fins(float ox, float oz, float sx, float sz, float y0, float y1, float ch, float step)
        {
            foreach (int q in new[] { -1, 1 }) { for (float x = -sz / 2 + ch + 0.2f; x <= sz / 2 - ch; x += step) Slab(props, metal, h.World(ox + q * (sx / 2 + 0.16f), oz + x), (y0 + y1) / 2, h.Dir(q, 0), 0.16f, y1 - y0, 0.34f); for (float x = -sx / 2 + ch + 0.2f; x <= sx / 2 - ch; x += step) Slab(props, metal, h.World(ox + x, oz + q * (sz / 2 + 0.16f)), (y0 + y1) / 2, h.Dir(0, q), 0.16f, y1 - y0, 0.34f); }
        }
        float ty = H, tx = 0, tz = 0, tw = W, td = D;
        if (office)
        {
            float ph = slim > 18 ? 4.3f + 3.9f * (2 + (int)(k * 2.9f)) : 0, s = ph > 0 ? Mathf.Lerp(0.76f, 0.9f, Fr(seed * 5.9f)) : 1, ch = Fr(seed * 11.1f) < 0.45f ? Mathf.Min(slim * 0.16f, 5) : 0; if (ph > 0) { Mass(w, h, 0, 0, W, D, 0, ph, 0, colS, flat); Belt(rim, h, 0, 0, W, D, ph - 0.2f, 0.9f, 0.3f); } else colS = shop ? colS : col; W *= s; D *= s; float step = near ? 4.5f : 9;
            if (k < 0.34f)
            {
                // 逐级收分
                float a = H * Mathf.Lerp(0.5f, 0.68f, Fr(seed * 3.3f)), b = H * 0.86f; Mass(w, h, 0, 0, W, D, ph, a, ch, ph > 0 ? col : colS, flat); Mass(w, h, 0, 0, W * 0.82f, D * 0.82f, a, b, ch * 0.82f, col, flat); Mass(w, h, 0, 0, W * 0.6f, D * 0.6f, b, H, ch * 0.6f, col, flat); Belt(metal, h, 0, 0, W, D, a, 0.8f, 0.25f); Belt(metal, h, 0, 0, W * 0.82f, D * 0.82f, b, 0.8f, 0.25f); Fins(0, 0, W, D, ph, a, ch, step); Fins(0, 0, W * 0.82f, D * 0.82f, a, b, ch * 0.82f, step); tw = W * 0.6f; td = D * 0.6f;
            }
            else if (k < 0.62f && slim > 20)
            {
                // 两片错开的板
                bool X = W > D; float g = 0.47f, H2 = H * Mathf.Lerp(0.72f, 0.9f, Fr(seed * 3.3f)); if (X) { Mass(w, h, -W * (0.5f - g / 2), 0, W * g, D, ph, H, 0, col, flat); Mass(w, h, W * (0.5f - g / 2), 0, W * g, D * 0.9f, ph, H2, 0, col, flat); Mass(w, h, 0, 0, W * 0.2f, D * 0.72f, ph, H2, 0, col, flat); Fins(-W * (0.5f - g / 2), 0, W * g, D, ph, H, 0, step); tx = -W * (0.5f - g / 2); tw = W * g; td = D; } else { Mass(w, h, 0, -D * (0.5f - g / 2), W, D * g, ph, H, 0, col, flat); Mass(w, h, 0, D * (0.5f - g / 2), W * 0.9f, D * g, ph, H2, 0, col, flat); Mass(w, h, 0, 0, W * 0.72f, D * 0.2f, ph, H2, 0, col, flat); Fins(0, -D * (0.5f - g / 2), W, D * g, ph, H, 0, step); tz = -D * (0.5f - g / 2); tw = W; td = D * g; }
            }
            else
            {
                // 整块塔楼，顶上一圈格栅
                float b = H - Mathf.Min(9, H * 0.07f); ch = Mathf.Max(ch, slim > 16 ? 2.2f : 0); Mass(w, h, 0, 0, W, D, ph, b, ch, ph > 0 ? col : colS, flat); Fins(0, 0, W, D, ph, H, ch, step); foreach (float y in new[] { b + 0.3f, H }) Belt(metal, h, 0, 0, W - ch * 1.2f, D - ch * 1.2f, y, 0.5f, 0.3f); ty = b; tw = W; td = D;
            }
            for (float y = ph + 39; y < H * 0.8f; y += 39) Belt(mech, h, tx, tz, tw, td, y, 1.6f, 0.12f);
            if (H > 70 && Fr(seed * 83.9f) < 0.4f) Belt(crown, h, tx, tz, tw, td, H - 1.2f, 0.35f, 0.4f);
        }
        else
        {
            // 住宅塔楼：主体缩进一点，凸窗和阳台一竖条一竖条伸出来
            bool X = W >= D; float L = X ? W : D, B = X ? D : W, inset = Mathf.Min(1.3f, B * 0.08f); if (X) Mass(w, h, 0, 0, W, D - inset * 2, 0, H, 0, colS, flat); else Mass(w, h, 0, 0, W - inset * 2, D, 0, H, 0, colS, flat);
            int n = Mathf.Max(2, Mathf.RoundToInt(L / 7.5f)); float cell = L / n; Material slab = Models.Mat("A8A49B", 0.15f), rail = Models.Mat("55707A", 0.7f); for (int i = 0; i < n; i++) foreach (int q in new[] { -1, 1 })
            {
                float at = -L / 2 + (i + 0.5f) * cell, off = q * (B / 2 - inset / 2); if (X) Mass(w, h, at - cell * 0.22f, off, cell * 0.36f, inset, 3.1f, H - 3.1f, 0, col, flat); else Mass(w, h, off, at - cell * 0.22f, inset, cell * 0.36f, 3.1f, H - 3.1f, 0, col, flat);
                var bp = X ? h.World(at + cell * 0.24f, off) : h.World(off, at + cell * 0.24f); var bn = X ? h.Dir(0, q) : h.Dir(q, 0); if (near || H < 60) for (float y = 6.2f; y < H - 3; y += 3.1f) { Slab(props, slab, bp, y, bn, cell * 0.42f, 0.16f, inset); Slab(props, rail, bp + bn * (inset / 2 - 0.03f), y + 0.55f, bn, cell * 0.42f, 0.95f, 0.05f); } else { Slab(props, rail, bp + bn * (inset * 0.2f), H / 2, bn, cell * 0.40f, H - 8, 0.1f); for (float y = 9.3f; y < H - 5; y += 9.3f) Slab(props, slab, bp + bn * (inset * 0.25f), y, bn, cell * 0.42f, 0.5f, 0.2f); }
            }
            Belt(rim, h, 0, 0, X ? W : W - inset * 2, X ? D - inset * 2 : D, H, 1.3f, 0.2f); props.Box(rim, U(h.World(0, 0), H + 2.4f), V(5.5f, 4.8f, 5.5f)); foreach (int q in new[] { -1, 1 }) props.Rod(metal, U(h.World(X ? q * L * 0.3f : 0, X ? 0 : q * L * 0.3f), H), U(h.World(X ? q * L * 0.3f : 0, X ? 0 : q * L * 0.3f), H + 2.6f), 1.2f, -1, 10); ty = H;
        }
        if (office) { props.Box(mech, U(h.World(tx, tz), ty + 2), V(Mathf.Min(tw, td) * 0.45f, 4, Mathf.Min(tw, td) * 0.45f)); for (int i = 0; i < 3; i++) props.Rod(rim, U(h.World(tx + (i - 1) * tw * 0.26f, tz + td * 0.3f), ty), U(h.World(tx + (i - 1) * tw * 0.26f, tz + td * 0.3f), ty + 2.2f), 1.1f, -1, 8); }
        if (H > 90) { var a = h.World(tx, tz); props.Rod(metal, U(a, H), U(a, H + 14 + 20 * k), 0.35f, 0.08f, 6).Box(red, U(a, H + 14 + 20 * k), V(0.9f, 0.9f, 0.9f)); }
    }

    /// 曲面幕墙：两圈点之间铺带窗格的玻璃
    static void Skin(Walls w, Vector3[] a, Vector3[] b, Vector3 axis, float seg, Color col)
    {
        for (int i = 0; i < a.Length; i++)
        {
            int j = (i + 1) % a.Length; Vector3 p = a[i], q = a[j], r = b[j], s = b[i], n = Vector3.Cross(s - p, q - p).normalized; var m = (p + q) / 2 - axis; m.y = 0; bool flip = Vector3.Dot(n, m) < 0; if (flip) n = -n; var right = Vector3.Cross(Vector3.up, n); bool rev = Vector3.Dot(right, q - p) < 0; float u0 = (rev ? a.Length - i - 1 : i) * seg; int k = w.v.Count;
            w.v.AddRange(rev ? new[] { q, p, s, r } : new[] { p, q, r, s }); for (int z = 0; z < 4; z++) { w.n.Add(n); w.col.Add(col); } w.uv.AddRange(new[] { new Vector2(u0, p.y), new Vector2(u0 + seg, p.y), new Vector2(u0 + seg, s.y), new Vector2(u0, s.y) }); w.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
    }
    static Vector3[] Quad4(Vector3 o, float x, float z, float y, float ch = 0) { x /= 2; z /= 2; return ch <= 0 ? new[] { o + V(-x, y, -z), o + V(-x, y, z), o + V(x, y, z), o + V(x, y, -z) } : new[] { o + V(-x + ch, y, -z), o + V(-x, y, -z + ch), o + V(-x, y, z - ch), o + V(-x + ch, y, z), o + V(x - ch, y, z), o + V(x, y, z - ch), o + V(x, y, -z + ch), o + V(x - ch, y, -z) }; }
}
