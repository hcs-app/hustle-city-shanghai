using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// 导入人物和动作：全部用旧版 Animation（骨架相同，动作可以直接套），贴图压到合适大小。
public class Import : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Models/")) return;
        var m = (ModelImporter)assetImporter; m.animationType = ModelImporterAnimationType.Legacy; m.materialImportMode = ModelImporterMaterialImportMode.None; m.isReadable = true;
        bool anim = assetPath.Contains("/Anim/"); m.importAnimation = anim; m.generateAnimations = anim ? ModelImporterGenerateAnimations.GenerateAnimations : ModelImporterGenerateAnimations.GenerateAnimations; if (anim) m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        if (!anim) m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
    }
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter;
        if (assetPath.Contains("/Models/")) { t.maxTextureSize = assetPath.Contains("Male_Adult_10") ? 2048 : 1024; if (assetPath.Contains("normal") || assetPath.Contains("_nor_")) t.textureType = TextureImporterType.NormalMap; if (assetPath.Contains("_rough") || assetPath.Contains("_metal") || assetPath.Contains("_ao")) t.sRGBTexture = false; if (assetPath.Contains("opacity")) t.alphaIsTransparency = true; }
        if (assetPath.Contains("/Car/") && assetPath.EndsWith("_N.png")) t.textureType = TextureImporterType.NormalMap;
        if (assetPath.Contains("/Tex/")) { t.anisoLevel = 9; if (assetPath.Contains("nor_gl")) t.textureType = TextureImporterType.NormalMap; if (assetPath.Contains("rough")) t.sRGBTexture = false; }
    }

    /// 人物做成预制体放进 Resources/People，动作放进 Resources/Clips
    public static void People()
    {
        Directory.CreateDirectory("Assets/Resources/People"); Directory.CreateDirectory("Assets/Resources/Clips"); AssetDatabase.Refresh();
        foreach (var f in Directory.GetFiles("Assets/Models/Anim", "*.fbx"))
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).OrderByDescending(c => c.length).First();
            var copy = Object.Instantiate(clip); copy.legacy = true; copy.wrapMode = WrapMode.Loop; string to = "Assets/Resources/Clips/" + Path.GetFileNameWithoutExtension(f) + ".anim"; AssetDatabase.DeleteAsset(to); AssetDatabase.CreateAsset(copy, to);
            Debug.Log($"TEST 动作 {Path.GetFileName(f)} {clip.length:0.00}s 曲线 {AnimationUtility.GetCurveBindings(clip).Length} 根 {AnimationUtility.GetCurveBindings(clip)[0].path}");
        }
        foreach (var d in Directory.GetDirectories("Assets/Models").Where(x => x.Contains("Adult")))
        {
            string n = Path.GetFileName(d); AssetDatabase.ImportAsset($"{d}/{n}.fbx", ImportAssetOptions.ForceUpdate); var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{d}/{n}.fbx")); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Texture2D Tex(string k) { var p = Directory.GetFiles(d).Where(x => !x.EndsWith(".meta") && x.Contains(k)).OrderBy(x => x.Contains("rider") ? 0 : 1).FirstOrDefault(); return p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                Debug.Log($"TEST {n} 网格 {r.GetType().Name} {r.name} 材质 {string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "无"))} 高 {r.bounds.size.y:0.00}");
                r.sharedMaterials = r.sharedMaterials.Select(old =>
                {
                    string k = old && old.name.Contains("head") ? "head" : old && old.name.Contains("opacity") ? "opacity" : "body"; string path = $"Assets/Resources/People/{n}_{k}.mat"; AssetDatabase.DeleteAsset(path);
                    var m = new Material(Shader.Find("Hupiao/Prop")) { mainTexture = Tex(k + "_color") }; m.SetFloat("_Gloss", k == "head" ? 0.32f : 0.18f); var nm = Tex(k + "_normal"); if (nm) { m.SetTexture("_BumpMap", nm); }
                    if (k == "opacity") { m.SetFloat("_Cut", 0.4f); m.SetFloat("_Cull", 0); m.renderQueue = 2450; }
                    AssetDatabase.CreateAsset(m, path); return m;
                }).ToArray();
            }
            foreach (var a in go.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a); if (!go.GetComponent<Animation>()) go.AddComponent<Animation>();
            if (n == "Male_Adult_10") Debug.Log("TEST 骨头 " + string.Join(" | ", go.GetComponentsInChildren<Transform>().Select(t => t.name)));
            PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Resources/People/{n}.prefab"); Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
    }

    /// 街边小物（Poly Haven）做成预制体，放进 Resources/Street
    public static void Street()
    {
        Directory.CreateDirectory("Assets/Resources/Street"); AssetDatabase.Refresh(); var sh = Shader.Find("Hupiao/Prop");
        foreach (var d in Directory.GetDirectories("Assets/Models/Street"))
        {
            string n = Path.GetFileName(d); var files = Directory.GetFiles(d + "/textures").Where(x => !x.EndsWith(".meta")).Select(x => x.Replace('\\', '/')).ToArray(); var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{d}/{n}.fbx")); go.name = n;
            foreach (var a in go.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a); foreach (var a in go.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(a);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(old =>
            {
                string key = old ? old.name.Split('.')[0] : n; string path = $"Assets/Resources/Street/{n}_{key}.mat"; var ready = AssetDatabase.LoadAssetAtPath<Material>(path); if (ready) return ready;
                Texture2D T(string k) { var p = files.Where(x => x.Contains(k)).OrderByDescending(x => Path.GetFileName(x).StartsWith(key + "_") ? 1 : 0).FirstOrDefault(); return p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
                var m = new Material(sh) { mainTexture = T("_diff_") }; var q = T("_nor_"); if (q) m.SetTexture("_BumpMap", q); q = T("_rough_"); if (q) { m.SetTexture("_RoughMap", q); m.SetFloat("_UseRough", 1); } q = T("_metal_"); if (q) { m.SetTexture("_MetalMap", q); m.SetFloat("_Metal", 0.8f); } AssetDatabase.CreateAsset(m, path); return m;
            }).ToArray();
            var b = new Bounds(); bool f = true; foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; } Debug.Log($"TEST 小物 {n} 件 {go.GetComponentsInChildren<Renderer>().Length} 尺寸 {b.size} 中心 {b.center} 材质 {string.Join(",", go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Select(m => m.name).Distinct())}");
            PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Resources/Street/{n}.prefab"); Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
    }

    /// 摆成一排拍照，检查动作
    public static void Check()
    {
        try
        {
            People(); var cam = new GameObject("c").AddComponent<Camera>(); cam.transform.position = new Vector3(0, 1.3f, 6.2f); cam.transform.LookAt(new Vector3(0, 0.95f, 0)); cam.fieldOfView = 34; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            var l = new GameObject("l").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(40, 160, 0); l.intensity = 1.2f; RenderSettings.ambientLight = Color.gray;
            string[] who = { "Male_Adult_10", "Male_Adult_10", "Male_Adult_10", "Male_Adult_10", "Female_Adult_03", "Female_Adult_12", "Male_Adult_01" }, what = { "m_idle_neutral_01", "m_walk_neutral_01", "m_run_neutral_01", "m_sit_chair_idle_neutral_01", "f_walk_neutral_01", "f_cell_phone_textmessage", "m_cell_phone_textmessage" };
            for (int i = 0; i < who.Length; i++)
            {
                var g = Object.Instantiate(Resources.Load<GameObject>("People/" + who[i])); g.transform.position = Vector3.right * (3 - i) * 1.15f; g.transform.rotation = Quaternion.Euler(0, i == 0 ? 0 : 35, 0); var c = Resources.Load<AnimationClip>("Clips/" + what[i]);
                c.SampleAnimation(g, 0.4f); var b = g.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01"); var p = g.transform.InverseTransformPoint(b.position); Debug.Log($"TEST 根位置 {what[i]} {p}"); b.position = g.transform.TransformPoint(new Vector3(0, p.y, 0));
            }
            var rt = new RenderTexture(1800, 800, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t2 = new Texture2D(1800, 800); t2.ReadPixels(new Rect(0, 0, 1800, 800), 0, 0); File.WriteAllBytes("/private/tmp/claude-503/s/869320011630/scratchpad/people.png", t2.EncodeToPNG());
        }
        catch (System.Exception x) { Debug.Log("TEST 异常 " + x); }
        EditorApplication.Exit(0);
    }
}
