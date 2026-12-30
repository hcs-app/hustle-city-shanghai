using System.IO;
using UnityEngine;

/// 不开窗口给每辆真车拍照，锁屏时也能查外形
public static class CarShots
{
    public static void Run()
    {
        string dir = System.Environment.GetEnvironmentVariable("CARSHOTS"); UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); Shader.SetGlobalFloat("_Day", 1); Shader.SetGlobalVector("_CityRect", new Vector4(-500, -500, 1000, 1));
        var sky = new Material(Shader.Find("Skybox/Procedural")); RenderSettings.skybox = sky; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.68f); var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.3f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48, -150, 0); QualitySettings.shadowDistance = 30;
        var gr = GameObject.CreatePrimitive(PrimitiveType.Plane); gr.transform.localScale = Vector3.one * 6; gr.GetComponent<Renderer>().sharedMaterial = new Material(Resources.Load<Shader>("Prop")) { color = new Color(0.35f, 0.36f, 0.38f) };
        var cube = new Cubemap(16, TextureFormat.RGBAHalf, true); for (int f = 0; f < 6; f++) { var px = new Color[256]; for (int k = 0; k < 256; k++) px[k] = f == 2 ? new Color(0.75f, 0.85f, 1f) : f == 3 ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.45f, 0.5f, 0.55f); cube.SetPixels(px, (CubemapFace)f); } cube.Apply(true); RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.allowHDR = true; cam.nearClipPlane = 0.05f; var rt = new RenderTexture(900, 560, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        var only = System.Environment.GetEnvironmentVariable("CARONLY"); foreach (var n in Life.RealFile) if (string.IsNullOrEmpty(only) || only.Contains(n))
        {
            if (!CarKit.HasReal(n)) { Debug.Log("TEST 缺 " + n); continue; }
            void Snap(string id, Vector3 from, Vector3 to, float fov) { cam.transform.position = from; cam.transform.LookAt(to); cam.fieldOfView = fov; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(900, 560, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 560), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/{n}{id}.png", t.EncodeToPNG()); }
            var c = CarKit.Real(n, ""); var w = c.GetComponent<Wheels>(); Snap("1", new Vector3(-3.0f, 1.5f, 4.6f), new Vector3(0, 0.65f, 0.2f), 46); Snap("2", new Vector3(-3.0f, 1.6f, -4.8f), new Vector3(0, 0.7f, -0.2f), 46);
            var a = GameObject.CreatePrimitive(PrimitiveType.Sphere); a.transform.position = w.seat; a.transform.localScale = Vector3.one * 0.12f; var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); b.transform.position = w.wheel; b.transform.localScale = Vector3.one * 0.07f; Snap("3", w.seat + new Vector3(0.62f, 0.62f, -0.30f), w.wheel + new Vector3(0.1f, -0.1f, 0), 75); Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c.gameObject);
            c = CarKit.Real(n, ""); w = c.GetComponent<Wheels>(); var man = Person.Make("Male_Adult_01", c); man.cabin = c; w.Sit(man); var an = man.GetComponent<Animation>(); an["sit_chair_idle_neutral_01"].time = 0; an.Play("sit_chair_idle_neutral_01"); an.Sample(); typeof(Person).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(man, null); float top = 0; foreach (var sk in man.GetComponentsInChildren<SkinnedMeshRenderer>()) { var bk = new Mesh(); sk.BakeMesh(bk, true); foreach (var v in bk.vertices) top = Mathf.Max(top, sk.transform.TransformPoint(v).y); }
            float roof = 0; foreach (var mf in c.GetComponentsInChildren<MeshFilter>()) if (mf.name == "Real") foreach (var v in mf.sharedMesh.vertices) if (Mathf.Abs(v.x + 0.35f) < 0.15f && v.z > w.seat.z - 0.7f && v.z < w.seat.z) roof = Mathf.Max(roof, v.y); Debug.Log($"TEST {n} 头顶 {top:0.00} 车顶 {roof:0.00}"); Snap("6", new Vector3(-3.4f, 1.3f, 0.9f), new Vector3(0, 0.8f, 0), 34); Snap("7", new Vector3(-0.5f, 1.4f, 3.6f), new Vector3(-0.2f, 0.85f, 0), 30); Object.DestroyImmediate(c.gameObject);
            c = CarKit.Real(n, "", true); Snap("4", new Vector3(-6.5f, 1.8f, 8f), new Vector3(0, 0.65f, 0), 30); Object.DestroyImmediate(c.gameObject); c = CarKit.Real(n, "8E2A20"); Snap("5", new Vector3(3.0f, 1.4f, 4.6f), new Vector3(0, 0.65f, 0.2f), 46); Object.DestroyImmediate(c.gameObject); Debug.Log("TEST 拍好 " + n);
        }
        // 轿车和两厢：前轮直着滚、打方向各一张
        foreach (var (n, make) in new (string, System.Func<Transform>)[] { ("sedan", () => CarKit.Sedan("8C9298")), ("hatch", () => CarKit.Near("hatchback", "C9D6DC")) }) foreach (int turn in new[] { 0, 1 })
        {
            var c = make(); var w = c.GetComponent<Wheels>(); for (int k = 0; k < 40; k++) w.Turn(turn == 0 ? 5 : 1, turn, 0.05f); cam.transform.position = new Vector3(-3.6f, 1.0f, 3.6f); cam.transform.LookAt(new Vector3(0, 0.5f, 0.7f)); cam.fieldOfView = 44; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(900, 560, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 560), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/w_{n}{turn}.png", t.EncodeToPNG()); Object.DestroyImmediate(c.gameObject);
        }
        Debug.Log("TEST 轮子拍好");
    }
}
