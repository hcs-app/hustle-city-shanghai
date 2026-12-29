using UnityEngine;

/// 时间和天气：太阳、天色、雾、雨，写成全局参数给所有材质用
public class Weather : MonoBehaviour
{
    public static float Day, Rain, Wet; public static float? Hour, Pour; // 后两个给拍照用
    public Light sun; public Eye eye; public ReflectionProbe probe; float under, probed = -9; ParticleSystem drops; int known = -1;
    static float Hash(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f) * 43758.55f, 1);
    static float Ramp(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
    /// 大约五天里有两天下雨，头一天不下
    static float RainAt(int day, float h) { if (day < 2 || Hash(day) > 0.4f) return 0; float a = 15 + Hash(day + 50) * 6, len = 2.5f + Hash(day + 90) * 3; return Mathf.Min(Ramp(a, a + 0.4f, h), 1 - Ramp(a + len, a + len + 0.4f, h)) * Mathf.Lerp(0.5f, 1, Hash(day + 7)); }

    void Awake()
    {
        var g = new GameObject("Rain"); g.layer = 4; drops = g.AddComponent<ParticleSystem>(); var m = drops.main; m.startLifetime = 1.1f; m.startSpeed = 0; m.startSize = 0.012f; m.maxParticles = 2600; m.simulationSpace = ParticleSystemSimulationSpace.World;
        var s = drops.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(20, 0.5f, 20); var v = drops.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 0.8f; v.y = -9.5f; v.z = 0.3f;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1; r.sharedMaterial = new Material(Resources.Load<Shader>("TextLit")) { mainTexture = Texture2D.whiteTexture };
    }

    public void Tick(int day, float clock, Transform cam, float dt)
    {
        float h = Hour ?? clock / 60, elev = (18.1f - h) * 14; Rain = Pour ?? RainAt(day, h); Wet = Pour ?? Mathf.Max(Rain, RainAt(day, h - 0.8f));
        under = Mathf.MoveTowards(under, cam.position.y < -1.5f ? 1 : 0, dt * 1.5f); float open = 1 - under; Day = Ramp(-7, 11, elev) * open; float glow = Mathf.Exp(-Mathf.Pow((elev - 1) / 7, 2)) * open * (1 - Rain * 0.85f), grey = Rain * open;
        float e = Mathf.Max(elev, 3) * Mathf.Deg2Rad; var to = new Vector3(-Mathf.Cos(e) * 0.86f, Mathf.Sin(e), -Mathf.Cos(e) * 0.51f).normalized; var warm = Color.Lerp(new Color(1, 0.52f, 0.24f), new Color(1, 0.95f, 0.86f), Ramp(0, 26, elev));
        Shader.SetGlobalFloat("_Day", Day); Shader.SetGlobalFloat("_Dusk", glow); Shader.SetGlobalFloat("_Rain", grey); Shader.SetGlobalFloat("_Wet", Wet * open); Shader.SetGlobalVector("_SunDir", to);
        bool lit = Day > 0.12f; sun.transform.rotation = lit ? Quaternion.LookRotation(-to) : Quaternion.Euler(48, 140, 0); sun.color = lit ? warm : new Color(0.55f, 0.65f, 1); sun.intensity = lit ? 1.35f * Ramp(0.12f, 0.8f, Day) * (1 - 0.88f * Rain) : 0.16f * Mathf.InverseLerp(0.12f, 0, Day);
        bool cast = lit && sun.intensity > 0.12f && !Eye.Eco; sun.shadows = cast ? LightShadows.Soft : LightShadows.None; sun.shadowStrength = 0.9f; sun.shadowBias = 0.06f; sun.shadowNormalBias = 0.5f; QualitySettings.shadowDistance = cast ? 120 : 30; QualitySettings.shadowCascades = cast ? 4 : 1;
        Color Mix(Color night, Color noon, Color dusk) { var c = Color.Lerp(night, Color.Lerp(noon, new Color(0.36f, 0.38f, 0.41f) * noon.grayscale * 2, Rain), Day); return c + dusk * glow; }
        RenderSettings.ambientSkyColor = Mix(new Color(0.15f, 0.16f, 0.24f), new Color(0.70f, 0.78f, 0.90f), new Color(0.05f, 0.03f, 0.07f)); RenderSettings.ambientEquatorColor = Mix(new Color(0.15f, 0.13f, 0.15f), new Color(0.66f, 0.68f, 0.70f), new Color(0.12f, 0.05f, 0.02f)); RenderSettings.ambientGroundColor = Mix(new Color(0.09f, 0.075f, 0.065f), new Color(0.38f, 0.36f, 0.33f), Color.black);
        RenderSettings.fogColor = Mix(new Color(0.075f, 0.058f, 0.078f), new Color(0.60f, 0.68f, 0.76f), new Color(0.26f, 0.11f, 0.03f)); RenderSettings.fogDensity = Mathf.Lerp(Mathf.Lerp(0.00036f, 0.00026f, Day), 0.0011f, grey);
        eye.expo = Mathf.Lerp(1.35f, 0.98f, Day);
        var em = drops.emission; em.rateOverTime = Eye.Eco ? 700 * grey : 2100 * grey; drops.transform.position = cam.position + cam.forward * 5 + Vector3.up * 7; float b = Mathf.Lerp(0.30f, 0.85f, Day); var mm = drops.main; mm.startColor = new Color(b, b, b * 1.05f, 0.20f);
        float key = Day + glow * 0.5f + grey * 0.4f; if (probe && Mathf.Abs(key - probed) > 0.05f) { probed = key; probe.RenderProbe(); }
    }
    /// 雨刚下起来时说一声
    public bool Started() { int now = Rain > 0.1f ? 1 : 0; bool b = known == 0 && now == 1; known = now; return b; }
}
