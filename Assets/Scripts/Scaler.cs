using UnityEngine;

/// 画面按屏幕真实像素渲染，最多约 370 万像素，再放大到窗口；文字和地图始终是原生清晰度；顺便数帧率、跟屏幕刷新对齐
public class Scaler : MonoBehaviour
{
    public Camera cam; public static float Fps, Worst;
    RenderTexture low; Material up, edge; float t0, worst; public static int Remade; int n;
    /// 所有着色器共用的噪声图
    public static void Noise() { var r = new System.Random(77); var v = new ushort[256 * 256]; for (int i = 0; i < v.Length; i++) v[i] = (ushort)r.Next(65536); var t = new Texture2D(256, 256, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; t.SetPixelData(v, 0); t.Apply(false, true); Shader.SetGlobalTexture("_Noise", t); }
    System.Collections.IEnumerator Start() { Prof.Heart(); var e = new WaitForEndOfFrame(); while (true) { yield return e; Prof.Mark("画完"); } }
    void Awake() { var c = gameObject.AddComponent<Camera>(); c.depth = 10; c.cullingMask = 0; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.allowMSAA = c.allowHDR = false; up = new Material(Resources.Load<Shader>("Upscale")); edge = new Material(Resources.Load<Shader>("Edge")); Sync(); }
    /// 跟屏幕刷新对齐：60 赫兹每次都画，120 赫兹隔一次
    public static void Sync() { QualitySettings.vSyncCount = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value / 60), 1, 4); Application.targetFrameRate = -1; }
    void OnApplicationFocus(bool on) { if (on) Sync(); }
    void LateUpdate()
    {
        float m = Time.unscaledDeltaTime; Prof.Mark("收尾"); if (m > 0.1f && Time.frameCount > 200) Debug.Log($"SHOT 长停顿 {m * 1000:0} 毫秒 {(Application.isFocused ? "在前台" : "在后台")} 回收{System.GC.CollectionCount(0)} {Prof.Why(m * 1000)}"); n++; worst = Mathf.Max(worst, m);
        if (Time.unscaledTime - t0 >= 1)
        {
            Fps = n / (Time.unscaledTime - t0); Worst = worst * 1000;
            // 窗口被挡住时屏幕同步会失效，一秒能画两百帧，白白发热：发现就改成自己封顶 60
            if (QualitySettings.vSyncCount > 0 && Fps > 75) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; }
            n = 0; worst = 0; t0 = Time.unscaledTime;
        }
        float cut = Mathf.Min(1, Mathf.Sqrt(3.7e6f / Mathf.Max(1, Screen.width * (float)Screen.height))); int w = Mathf.Max(320, Mathf.RoundToInt(Screen.width * cut)), h = Mathf.Max(200, Mathf.RoundToInt(Screen.height * cut)), aa = Mathf.Max(1, QualitySettings.antiAliasing);
        if (!low || low.width != w || low.height != h || low.antiAliasing != aa) { Remade++; var old = low; low = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = aa, filterMode = FilterMode.Bilinear }; cam.targetTexture = low; if (old) { old.Release(); Destroy(old); } }
        if (cam.targetTexture != low) cam.targetTexture = low;
    }
    void OnRenderImage(RenderTexture a, RenderTexture b) { Prof.Mark("放大"); if (low) { var t = RenderTexture.GetTemporary(low.width, low.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); t.filterMode = FilterMode.Bilinear; Graphics.Blit(low, t, edge); Graphics.Blit(t, b, up); RenderTexture.ReleaseTemporary(t); } else Graphics.Blit(a, b); }
}
