using System.Linq;
using UnityEngine;

/// 开场时把几个人坐着的侧面拍成一张图，给普通饭店橱窗里的客人用，不用真的摆几百个人
public static class Diners
{
    public const int N = 5; static RenderTexture strip;
    public static void Shoot()
    {
        if (strip) return; strip = new RenderTexture(N * 192, 208, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, useMipMap = true, autoGenerateMips = false, name = "Diners" };
        var root = new GameObject("Diners").transform; root.position = new Vector3(0, -900, 0); string[] who = { "Male_Adult_01", "Female_Adult_03", "Male_Adult_02", "Female_Adult_12", "Female_Adult_05" }; var amb = RenderSettings.ambientLight; var mode = RenderSettings.ambientMode; float day = Shader.GetGlobalFloat("_Day"); bool fog = RenderSettings.fog; RenderSettings.fog = false; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.47f); Shader.SetGlobalFloat("_Day", 1);
        for (int k = 0; k < N; k++) { var p = Person.Make(who[k], root); p.transform.localPosition = new Vector3((k + 0.5f) * 1.3f, 0, 0); p.transform.localRotation = Quaternion.Euler(0, 90, 0); p.Sit(0.13f * k); World.Layer(p.transform, 31); }
        var lg = new GameObject("L").AddComponent<Light>(); lg.transform.SetParent(root); lg.type = LightType.Directional; lg.intensity = 0.8f; lg.color = new Color(1, 0.93f, 0.82f); lg.cullingMask = 1 << 31; lg.transform.rotation = Quaternion.Euler(50, 20, 0);
        var cam = new GameObject("C").AddComponent<Camera>(); cam.transform.SetParent(root); cam.transform.localPosition = new Vector3(N * 0.65f, 0.7f, -4); cam.orthographic = true; cam.orthographicSize = 0.7f; cam.aspect = N * 1.3f / 1.4f; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 9; cam.targetTexture = strip; cam.Render(); strip.GenerateMips(); cam.targetTexture = null;
        Shader.SetGlobalTexture("_Diners", strip); RenderSettings.fog = fog; RenderSettings.ambientMode = mode; RenderSettings.ambientLight = amb; Shader.SetGlobalFloat("_Day", day); root.gameObject.SetActive(false); Object.Destroy(root.gameObject);
    }
}
