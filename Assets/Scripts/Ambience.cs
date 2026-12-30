using UnityEngine;

/// 城市的声音：只有一声一声的鸟叫和急刹的轮胎声。不放任何一直响的背景声，也没有音乐
public class Ambience : MonoBehaviour
{
    const int Rate = 22050; AudioSource birds, screech;
    static float S(float t, float hz) => Mathf.Sin(t * hz * 6.2831853f);
    AudioSource Src(string n, AudioClip c) { var o = new GameObject(n); o.transform.SetParent(transform, false); var s = o.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.dopplerLevel = 0; s.Play(); s.time = c.length * 0.37f; s.Pause(); return s; }
    static AudioClip Clip(string n, float[] d) { float p = 0.01f; foreach (var v in d) p = Mathf.Max(p, Mathf.Abs(v)); for (int i = 0; i < d.Length; i++) d[i] *= 0.8f / p; var c = AudioClip.Create(n, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
    /// 首尾相接：把多出来的尾巴叠回开头
    static float[] Wrap(float[] d, int n) { var o = new float[n]; for (int i = 0; i < d.Length; i++) o[i % n] += d[i]; return o; }
    static AudioClip Birds()
    {
        int n = Rate * 13; var d = new float[n + Rate]; var r = new System.Random(5); for (int k = 0; k < 34; k++) { float t = (float)r.NextDouble() * 12.6f, g = 0.2f + (float)r.NextDouble() * 0.8f, f = 3100 + (float)r.NextDouble() * 1500; int m = 1 + r.Next(4); for (int j = 0; j < m; j++) { int a = (int)((t + j * 0.13f) * Rate), L = (int)(0.07f * Rate); double ph = 0; for (int i = 0; i < L && a + i < d.Length; i++) { float u = i / (float)L; ph += (f + 900 * Mathf.Sin(u * 5)) / Rate; d[a + i] += Mathf.Sin((float)(ph % 1) * 6.2831853f) * Mathf.Sin(u * Mathf.PI) * g; } } }
        return Clip("birds", Wrap(d, n));
    }
    /// 轮胎打滑：几股音高乱飘的摩擦声加沙沙声，不是一个纯音
    static AudioClip Screech() { int n = Rate * 3; var d = new float[n]; var r = new System.Random(8); var ph = new double[4]; float w = 0, lp = 0; for (int i = 0; i < n; i++) { float t = i / (float)Rate, x = (float)r.NextDouble() * 2 - 1; w += (x - w) * 0.004f; lp += (x - lp) * 0.35f; float v = 0; for (int k = 0; k < 4; k++) { ph[k] += (780 + k * 173 + 40 * S(t, 3 + k) + w * 2600) / Rate; v += Mathf.Sin((float)(ph[k] % 1) * 6.2831853f) / (k + 1); } d[i] = v * (0.7f + w * 5) + lp * 0.8f; } int F = Rate / 4; for (int i = 0; i < F; i++) { float k = i / (float)F; d[i] = d[i] * k + d[n - F + i] * (1 - k); } System.Array.Resize(ref d, n - F); return Clip("screech", d); }
    void Awake() { birds = Src("Birds", Birds()); screech = Src("Screech", Screech()); }
    public void Tick(Life me, City c, Street st, float dt)
    {
        float h = me.clock / 60 % 24; bool under = me.alt < -2; To(birds, under || me.driving ? 0 : Weather.Day * (1 - Weather.Rain) * (h < 10 ? 0.07f : 0.03f), 0.05f * dt); To(screech, me.driving ? Mathf.Clamp01(me.squeal) * 0.16f : 0, 1.6f * dt);
    }
    /// 音量到零就暂停：不出声，也不占处理器
    public static void To(AudioSource s, float v, float step) { s.volume = Mathf.MoveTowards(s.volume, v, step); if (s.volume <= 0.0005f) { if (s.isPlaying) s.Pause(); } else if (!s.isPlaying) s.UnPause(); }
}
