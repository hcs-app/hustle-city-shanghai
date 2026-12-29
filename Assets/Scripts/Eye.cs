using UnityEngine;

/// 镜头：地面倒影 + 泛光和调色
public class Eye : MonoBehaviour
{
    Camera cam, mirror; RenderTexture tex; Material post; public float expo = 1.35f;
    void Awake()
    {
        cam = GetComponent<Camera>(); cam.depthTextureMode = DepthTextureMode.Depth; var far = new float[32]; far[8] = 75; far[9] = 170; far[10] = 190; far[11] = 95; far[12] = 130; cam.layerCullDistances = far; cam.layerCullSpherical = true; post = new Material(Resources.Load<Shader>("Post")); mirror = new GameObject("Mirror").AddComponent<Camera>(); mirror.enabled = false; mirror.cullingMask = ~(1 << 4) & ~(1 << 5);
    }
    float[] near; static float[] Near() { var f = new float[32]; f[0] = 420; f[8] = 26; f[9] = 60; f[10] = 70; f[11] = 30; f[12] = 45; return f; }
    /// 省电：不算倒影、遮蔽和影子
    public static bool Eco; static Texture2D none;
    public bool still; void OnPreCull()
    {
        if (Eco) { if (tex) { tex.Release(); Destroy(tex); tex = null; } if (!none) { none = new Texture2D(1, 1, TextureFormat.RGBA32, false, true); none.SetPixel(0, 0, new Color(0.02f, 0.018f, 0.026f)); none.Apply(); } { float d = Weather.Day; none.SetPixel(0, 0, Color.Lerp(new Color(0.02f, 0.018f, 0.026f), new Color(0.42f, 0.48f, 0.54f), d)); none.Apply(); } Shader.SetGlobalTexture("_Refl", none); return; }
        if (still || tex && transform.position.y < -1.5f) return;         int cut = cam.pixelWidth > 1600 ? 3 : 2, w = cam.pixelWidth / cut, h = cam.pixelHeight / cut; if (!tex || tex.width != w || tex.height != h) { if (tex) tex.Release(); tex = new RenderTexture(w, h, 24, RenderTextureFormat.RGB111110Float); Shader.SetGlobalTexture("_Refl", tex); }
        mirror.CopyFrom(cam); mirror.depthTextureMode = DepthTextureMode.None; near ??= Near(); mirror.layerCullDistances = near; mirror.enabled = false; mirror.targetTexture = tex; mirror.allowMSAA = false; mirror.cullingMask = ~(1 << 4) & ~(1 << 5); var m = Matrix4x4.identity; m.m11 = -1; mirror.worldToCameraMatrix = cam.worldToCameraMatrix * m;
        var v = mirror.worldToCameraMatrix; Vector3 p = v.MultiplyPoint(new Vector3(0, 0.02f, 0)), n = v.MultiplyVector(Vector3.up).normalized; mirror.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
        var sh = QualitySettings.shadows; int pl = QualitySettings.pixelLightCount; QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.pixelLightCount = 0; double pt = Prof.Now; GL.invertCulling = true; mirror.Render(); Prof.End("倒影", pt); GL.invertCulling = false; QualitySettings.shadows = sh; QualitySettings.pixelLightCount = pl;
    }
    void OnRenderImage(RenderTexture a, RenderTexture b)
    {
        const int L = 6; var t = new RenderTexture[L]; int w = a.width / 2, h = a.height / 2; var from = a; for (int k = 0; k < L; k++) { t[k] = RenderTexture.GetTemporary(Mathf.Max(4, w >> k), Mathf.Max(4, h >> k), 0, RenderTextureFormat.RGB111110Float); t[k].filterMode = FilterMode.Bilinear; Graphics.Blit(from, t[k], post, k == 0 ? 0 : 1); from = t[k]; } for (int k = L - 1; k > 0; k--) Graphics.Blit(t[k], t[k - 1], post, 2);
        float tan = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2); post.SetVector("_Tan", new Vector2(tan * cam.aspect, tan)); if (a.width > 1600) { w = a.width / 3; h = a.height / 3; } var ao = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.R8); var ao2 = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.R8); if (World.Real && !Eco) { Graphics.Blit(a, ao, post, 4); Graphics.Blit(ao, ao2, post, 5); } else Graphics.Blit(Texture2D.whiteTexture, ao2); post.SetTexture("_AO", ao2); RenderTexture.ReleaseTemporary(ao); RenderTexture.ReleaseTemporary(ao2);
        post.SetTexture("_Bloom", t[0]); post.SetFloat("_Expo", expo); Graphics.Blit(a, b, post, 3); foreach (var q in t) RenderTexture.ReleaseTemporary(q);
    }
}
