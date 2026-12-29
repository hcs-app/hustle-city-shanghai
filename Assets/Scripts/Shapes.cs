using System;
using System.Collections.Generic;
using UnityEngine;

/// 用代码捏模型：车、街上的东西。同一种材质的面合在一个网格里。
public class Shape
{
    readonly Dictionary<Material, (List<Vector3> v, List<int> t)> parts = new Dictionary<Material, (List<Vector3>, List<int>)>();

    void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Poly(m, a, b, c, d);

    public Shape Poly(Material m, params Vector3[] p)
    {
        if (!parts.TryGetValue(m, out var g)) parts[m] = g = (new List<Vector3>(), new List<int>());
        int n = g.v.Count;
        g.v.AddRange(p);
        for (int k = 2; k < p.Length; k++) { g.t.Add(n); g.t.Add(n + k - 1); g.t.Add(n + k); }
        return this;
    }

    public Shape Box(Material m, Vector3 c, Vector3 size) => Prism(m, c, size, 1, 1);

    /// 上面可以收窄的盒子
    public Shape Prism(Material m, Vector3 c, Vector3 size, float topX, float topZ)
    {
        Vector3 h = size / 2;
        Vector3 P(int x, int y, int z) => c + new Vector3(x * h.x * (y > 0 ? topX : 1), y * h.y, z * h.z * (y > 0 ? topZ : 1));
        Quad(m, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
        Quad(m, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
        Quad(m, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
        Quad(m, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
        Quad(m, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
        Quad(m, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
        return this;
    }

    /// 翼面：根部和尖部各一段弦，中间拉直。up 是厚度方向
    public Shape Wing(Material m, Vector3 root, float rootChord, Vector3 tip, float tipChord, float thick, Vector3 up)
    {
        Vector3 f = Vector3.forward;
        Vector3[] R = { root + f * rootChord / 2, root + up * thick / 2 + f * rootChord * 0.12f, root - f * rootChord / 2, root - up * thick / 2 + f * rootChord * 0.12f };
        Vector3[] T = { tip + f * tipChord / 2, tip + up * thick / 5 + f * tipChord * 0.12f, tip - f * tipChord / 2, tip - up * thick / 5 + f * tipChord * 0.12f };
        bool flip = Vector3.Dot(Vector3.Cross(R[1] - R[0], T[0] - R[0]), up) < 0;
        for (int k = 0; k < 4; k++)
        {
            int n = (k + 1) % 4;
            if (flip) Quad(m, R[k], T[k], T[n], R[n]); else Quad(m, R[k], R[n], T[n], T[k]);
        }
        if (flip) Quad(m, T[0], T[3], T[2], T[1]); else Quad(m, T[0], T[1], T[2], T[3]);
        return this;
    }

    /// 沿 z 轴的回转体：每一段给 (z, 半径, 中心高度)
    public Shape Tube(Material m, Vector3 at, Vector3[] rings, int sides = 18)
    {
        if (!parts.TryGetValue(m, out var g)) parts[m] = g = (new List<Vector3>(), new List<int>());
        int n = g.v.Count;
        foreach (var r in rings)
            for (int k = 0; k < sides; k++)
            {
                float a = k * Mathf.PI * 2 / sides;
                g.v.Add(at + new Vector3(Mathf.Cos(a) * r.y, Mathf.Sin(a) * r.y + r.z, r.x));
            }
        for (int j = 0; j + 1 < rings.Length; j++)
            for (int k = 0; k < sides; k++)
            {
                int a = n + j * sides + k, b = n + j * sides + (k + 1) % sides, c = a + sides, d = b + sides;
                g.t.AddRange(new[] { a, b, c, b, d, c });
            }
        return this;
    }

    /// 两点之间的圆杆
    public Shape Rod(Material m, Vector3 a, Vector3 b, float r, float r2 = -1, int n = 8)
    {
        if (r2 < 0) r2 = r; var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x); var A = new Vector3[n]; var B = new Vector3[n];
        for (int k = 0; k < n; k++) { float t = k * Mathf.PI * 2 / n; var o = x * Mathf.Cos(t) + y * Mathf.Sin(t); A[k] = a + o * r; B[k] = b + o * r2; }
        Loft(m, A, B); System.Array.Reverse(A); Poly(m, A); return Poly(m, B);
    }

    /// 把几圈点依次连起来，平滑着色
    public Shape Loft(Material m, params Vector3[][] rings)
    {
        if (!parts.TryGetValue(m, out var g)) parts[m] = g = (new List<Vector3>(), new List<int>()); int n = g.v.Count, s = rings[0].Length; foreach (var r in rings) g.v.AddRange(r);
        for (int j = 0; j + 1 < rings.Length; j++) for (int k = 0; k < s; k++) { int a = n + j * s + k, b = n + j * s + (k + 1) % s; g.t.AddRange(new[] { a, b, a + s, b, b + s, a + s }); } return this;
    }

    /// 轮子：轴沿 x
    public Shape Wheel(Material tyre, Material hub, Vector3 c, float r, float w, int n = 20)
    {
        Vector3[] Ring(float q, float x) { var o = new Vector3[n]; for (int k = 0; k < n; k++) { float t = k * Mathf.PI * 2 / n; o[k] = c + new Vector3(x, Mathf.Cos(t) * q, Mathf.Sin(t) * q); } return o; }
        Loft(tyre, Ring(r * 0.66f, -w / 2), Ring(r * 0.95f, -w / 2), Ring(r, -w * 0.3f), Ring(r, w * 0.3f), Ring(r * 0.95f, w / 2), Ring(r * 0.66f, w / 2)); var A = Ring(r * 0.66f, -w * 0.42f); var B = Ring(r * 0.66f, w * 0.42f); System.Array.Reverse(A); return Poly(hub, A).Poly(hub, B);
    }

    /// 去掉重心符合条件的三角形
    public void Cull(System.Func<Vector3, bool> bad) { foreach (var kv in parts) { var v = kv.Value.v; var t = kv.Value.t; var o = new List<int>(t.Count); for (int i = 0; i < t.Count; i += 3) if (!bad((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3)) { o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); } t.Clear(); t.AddRange(o); } }

    public IEnumerable<(Material m, List<Vector3> v, List<int> t)> Parts { get { foreach (var kv in parts) yield return (kv.Key, kv.Value.v, kv.Value.t); } }
    public GameObject Make(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        foreach (var kv in parts)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(kv.Value.v);
            mesh.SetTriangles(kv.Value.t, 0);
            mesh.RecalculateNormals();
            var g = new GameObject("part");
            g.transform.SetParent(go.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
        }
        return go;
    }
}

public static class Models
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    public static Material Mat(string hex, float gloss = 0.2f, float glow = 0, float metal = 0)
    {
        string key = hex + gloss + glow + metal; if (cache.TryGetValue(key, out var m) && m) return m; ColorUtility.TryParseHtmlString("#" + hex, out var c);
        m = new Material(Resources.Load<Shader>("Prop")) { color = c }; m.SetFloat("_Gloss", gloss); m.SetFloat("_Metal", metal); m.SetFloat("_Glow", glow); return cache[key] = m;
    }
}
