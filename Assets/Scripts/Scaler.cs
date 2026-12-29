using UnityEngine;

/// 画面按较低清晰度渲染，再放大到窗口；掉帧就再降一点，稳了再升回来。界面不受影响
public class Scaler : MonoBehaviour
{
    public Camera cam; public static float Scale = 1f; public static bool Auto = true; public static float Fps, Worst; const float Low = 0.75f, High = 1f;
    RenderTexture low; Material up; float ceil = High, calm, t0, worst; public static int Remade; int rest, n, miss, bad, skip = 900;
    /// 所有着色器共用的噪声图
    public static void Noise() { var r = new System.Random(77); var v = new ushort[256 * 256]; for (int i = 0; i < v.Length; i++) v[i] = (ushort)r.Next(65536); var t = new Texture2D(256, 256, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; t.SetPixelData(v, 0); t.Apply(false, true); Shader.SetGlobalTexture("_Noise", t); }
    void Awake() { var c = gameObject.AddComponent<Camera>(); c.depth = 10; c.cullingMask = 0; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.allowMSAA = c.allowHDR = false; up = new Material(Resources.Load<Shader>("Upscale")); Sync(); }
    /// 跟屏幕刷新对齐：60 赫兹每次都画，120 赫兹隔一次
    public static void Sync() { QualitySettings.vSyncCount = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value / 60), 1, 4); Application.targetFrameRate = -1; }
    void LateUpdate()
    {
        float m = Time.unscaledDeltaTime; n++; worst = Mathf.Max(worst, m); if (skip > 0) skip--; else if (m > 0.022f && m < 0.2f) miss++;
        if (Time.unscaledTime - t0 >= 1)
        {
            Fps = n / (Time.unscaledTime - t0); Worst = worst * 1000; bad = miss > 12 ? bad + 1 : 0;
            if (Auto && skip == 0) { if (bad >= 3 && Scale > Low) { ceil = Mathf.Max(Low, Scale - 0.03f); Scale = Mathf.Max(Low, Scale - 0.05f); calm = 0; bad = 0; rest = 0; skip = 20; } else if (bad == 0) { calm++; if (++rest > 60) ceil = High; if (calm > 12 && Scale < ceil - 0.01f) { Scale = Mathf.Min(High, Scale + 0.05f); calm = 0; skip = 20; } } else calm = 0; }
            n = miss = 0; worst = 0; t0 = Time.unscaledTime;
        }
        int w = Mathf.Max(320, Mathf.RoundToInt(Screen.width * Scale / 8) * 8), h = Mathf.Max(200, Mathf.RoundToInt(w * (float)Screen.height / Screen.width)), aa = Mathf.Max(1, QualitySettings.antiAliasing);
        if (!low || low.width != w || low.height != h || low.antiAliasing != aa) { Remade++; var old = low; low = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = aa, filterMode = FilterMode.Bilinear }; cam.targetTexture = low; if (old) { old.Release(); Destroy(old); } }
        if (cam.targetTexture != low) cam.targetTexture = low;
    }
    void OnRenderImage(RenderTexture a, RenderTexture b) { if (low) Graphics.Blit(low, b, up); else Graphics.Blit(a, b); }
}
