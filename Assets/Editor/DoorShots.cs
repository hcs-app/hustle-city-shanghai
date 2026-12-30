using System.IO;
using UnityEngine;

/// 每款车的驾驶座门：关着和打开各拍一张正侧面，检查切缝对不对
public static class DoorShots
{
    public static void Run()
    {
        string dir = System.Environment.GetEnvironmentVariable("CARSHOTS"); UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); Shader.SetGlobalFloat("_Day", 0.4f); Shader.SetGlobalVector("_CityRect", new Vector4(-500, -500, 1000, 1)); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.22f, 0.24f, 0.26f); var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 0.45f; sun.transform.rotation = Quaternion.Euler(40, 70, 0);
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f); var rt = new RenderTexture(800, 340, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        var all = new System.Collections.Generic.List<(string n, System.Func<Transform> make)>(); foreach (var r in Life.RealFile) { var n = r; if (CarKit.HasReal(n)) all.Add((n, () => CarKit.Real(n, "7A1F1C"))); } all.Add(("sedan", () => CarKit.Sedan("7A1F1C"))); all.Add(("suv", () => CarKit.Suv("7A1F1C"))); all.Add(("gullr", () => Vehicles.MakeGull(3, "7A1F1C"))); foreach (var kd in new[] { "hatchback", "wagon", "compact", "minivan" }) { var q = kd; all.Add((q, () => CarKit.Near(q, "7A1F1C"))); }
        foreach (var (n, make) in all)
        {
            var c = make(); void Snap(string id) { cam.Render(); RenderTexture.active = rt; var t = new Texture2D(800, 340, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 800, 340), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/door_{n}_{id}.png", t.EncodeToPNG()); }
            cam.orthographic = true; cam.orthographicSize = 1.0f; cam.transform.position = new Vector3(-6, 0.9f, 0.2f); cam.transform.rotation = Quaternion.LookRotation(Vector3.right); var w = System.Diagnostics.Stopwatch.StartNew(); var d = CarDoor.Of(c, c.name == "Real" ? n : c.name); d.Begin(); long ms = w.ElapsedMilliseconds; d.Open(0.06f); Snap("a"); d.Open(1); cam.orthographic = false; cam.fieldOfView = 20; cam.transform.position = new Vector3(-6.2f, 1.9f, -3.2f); cam.transform.LookAt(new Vector3(-0.6f, 0.75f, 0.3f)); Snap("b"); var ws = c.GetComponent<Wheels>();
            Debug.Log($"TEST 门 {n} [{c.name}] 切门{ms}毫秒 前{d.front:0.00} 后{d.back:0.00} 顶{d.roof:0.00}({d.by}) 腰{d.belt:0.00} 座{ws.seat} 盘{ws.wheel}"); Object.DestroyImmediate(c.gameObject);
        }
    }
}
