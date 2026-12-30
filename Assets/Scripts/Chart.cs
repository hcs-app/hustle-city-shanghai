using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// 整个上海的地图：水面、公园、楼和路，放大缩小都现画
public class Chart
{
    class Buf { public readonly List<Vector3> v = new List<Vector3>(), d = new List<Vector3>(); public readonly List<int> t = new List<int>(); Mesh m; public Mesh Get() { if (m) return m; m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, d); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f); return m; } }
    readonly Buf water = new Buf(), park = new Buf(), house = new Buf(), sheet = new Buf(), under = new Buf(); readonly Buf[] road = new Buf[8]; readonly Task job; Material mat; readonly RenderTexture[] rts = new RenderTexture[2]; readonly Vector4[] lasts = new Vector4[2]; public bool Ready => job.IsCompleted;
    public Chart(Atlas a)
    {
        for (int k = 0; k < 8; k++) road[k] = new Buf(); job = Task.Run(() =>
        {
            void Fan(Buf b, List<Vector2[]> set) { foreach (var p in set) { int o = b.v.Count; foreach (var q in p) { b.v.Add(q); b.d.Add(Vector3.zero); } for (int i = 1; i < p.Length - 1; i++) { b.t.Add(o); b.t.Add(o + i); b.t.Add(o + i + 1); } } } Fan(water, a.Water); Fan(park, a.parks);
            a.EachHouse((c, w, d, r) => { int o = house.v.Count; float cs = Mathf.Cos(r), sn = Mathf.Sin(r); for (int i = 0; i < 4; i++) { float x = (i == 1 || i == 2 ? 1 : -1) * w / 2, y = (i > 1 ? 1 : -1) * d / 2; house.v.Add(new Vector3(c.x + x * cs - y * sn, c.y + x * sn + y * cs)); house.d.Add(Vector3.zero); } Quad(house, o); });
            a.EachRoad((p, cls, lanes, one, level) => { var b = level == 2 ? under : road[Mathf.Min(cls, 7)]; float half = Mathf.Max(3, lanes * (one ? 1.7f : 3.4f)); for (int i = 1; i < p.Length; i++) { var e = p[i] - p[i - 1]; if (e.sqrMagnitude < 0.01f) continue; e.Normalize(); var n = new Vector2(e.y, -e.x); int o = b.v.Count; foreach (var q in new[] { (p[i - 1], -1f), (p[i], -1f), (p[i], 1f), (p[i - 1], 1f) }) { b.v.Add(q.Item1); b.d.Add(new Vector3(n.x * q.Item2, n.y * q.Item2, half)); } Quad(b, o); } });
            foreach (var q in new[] { new Vector3(-1e5f, -1e5f), new Vector3(1e5f, -1e5f), new Vector3(1e5f, 1e5f), new Vector3(-1e5f, 1e5f) }) { sheet.v.Add(q); sheet.d.Add(Vector3.zero); } Quad(sheet, 0);
        });
    }
    static void Quad(Buf b, int o) { b.t.Add(o); b.t.Add(o + 1); b.t.Add(o + 2); b.t.Add(o); b.t.Add(o + 2); b.t.Add(o + 3); }
    /// at 是绝对坐标的中心，span 是横向看到多少米
    public RenderTexture Draw(Vector2 at, float span, int w, int h, int slot = 0)
    {
        var rt = rts[slot]; if (!job.IsCompleted) return null; if (job.IsFaulted) { Debug.LogException(job.Exception); return null; } if (!mat) mat = new Material(Resources.Load<Shader>("Chart")); if (!rt || rt.width != w || rt.height != h) { if (rt) rt.Release(); rts[slot] = rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; lasts[slot] = Vector4.zero; }
        var view = new Vector4(at.x, at.y, span / 2, span / 2 * h / w); if (view == lasts[slot] && rt.IsCreated()) return rt; lasts[slot] = view; var keep = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, C("15171C").linear); float px = span / w; mat.SetVector("_View", view); mat.SetFloat("_Flip", SystemInfo.graphicsUVStartsAtTop ? -1 : 1);
        void One(Buf b, int pass, string c, float min) { if (b.t.Count == 0) return; mat.SetColor("_Tone", C(c).linear); mat.SetFloat("_Min", min * px); mat.SetPass(pass); Graphics.DrawMeshNow(b.Get(), Matrix4x4.identity); } void Fill(Buf b, string c) { One(b, 0, c, 0); One(sheet, 1, c, 0); }
        Fill(park, "1C3324"); Fill(water, "173A5C"); if (span < 9000) One(house, 2, "2B2E36", 0); string[] tone = { "D9A441", "C9A86A", "8D8F96", "74777F", "5B5E66", "4A4D55", "42454C", "3C3F46" }; float[] show = { 1e9f, 1e9f, 60000, 26000, 9000, 5000, 3500, 3500 }, min2 = { 1.1f, 0.9f, 0.6f, 0.5f, 0.5f, 0.4f, 0.4f, 0.4f };
        if (span < 40000) One(under, 2, "4F86B8", 0.7f); for (int k = 7; k >= 0; k--) if (span < show[k]) One(road[k], 2, tone[k], min2[k]); RenderTexture.active = keep; return rt;
    }
    static Color C(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
