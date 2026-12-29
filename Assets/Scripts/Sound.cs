using UnityEngine;

/// 声音：环境和电机声用代码合成，订单提示是录音
public class Sound : MonoBehaviour
{
    public bool honk; AudioSource hornCar, hornBike; AudioSource rain, city, motor, wind, siren, once; public float alarm; AudioClip step, bump, ding; float walked; const int Rate = 44100;
    AudioSource Loop(AudioClip c) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.Play(); return s; }
    static AudioClip Make(string n, float sec, System.Func<float, float, float> f, bool loop) { int N = (int)(sec * Rate), F = loop ? Rate / 4 : 0; var d = new float[N]; var r = new System.Random(4); float lp = 0, peak = 0.01f; for (int i = 0; i < N; i++) { lp += ((float)r.NextDouble() * 2 - 1 - lp) * 0.06f; d[i] = f(i / (float)Rate, lp); peak = Mathf.Max(peak, Mathf.Abs(d[i])); } for (int i = 0; i < F; i++) { float k = i / (float)F; d[i] = d[i] * k + d[N - F + i] * (1 - k); } for (int i = 0; i < N; i++) d[i] *= 0.8f / peak; System.Array.Resize(ref d, N - F); var c = AudioClip.Create(n, N - F, 1, Rate, false); c.SetData(d, 0); return c; }
    static float S(float t, float hz) => Mathf.Sin(t * hz * 6.28318f);
    void Awake()
    {
        var rr = new System.Random(9); float hp = 0; rain = Loop(Make("rain", 5, (t, n) => { float w = (float)rr.NextDouble() * 2 - 1; hp += (w - hp) * 0.35f; return hp - n * 0.8f; }, true)); city = Loop(Make("city", 9, (t, n) => n * (1 + 0.4f * S(t, 0.21f)) + 0.02f * S(t, 58) + 0.012f * S(t, 87), true)); motor = Loop(Make("motor", 2, (t, n) => 0.4f * S(t, 180) + 0.22f * S(t, 360) + 0.12f * S(t, 900) + n * 0.6f, true)); wind = Loop(Make("wind", 5, (t, n) => n, true)); siren = Loop(Make("siren", 4, (t, n) => { return Mathf.Sin(6.28318f * (620 * t) - 260 * 2 * Mathf.Cos(t * 3.14159f)) * 0.7f; }, true)); once = gameObject.AddComponent<AudioSource>();
        step = Make("step", 0.13f, (t, n) => (n * 2 + 0.2f * S(t, 95)) * Mathf.Exp(-t * 42), false); bump = Make("bump", 0.5f, (t, n) => (n * 3 + S(t, 70) + 0.4f * S(t, 410)) * Mathf.Exp(-t * 13), false); // 汽车喇叭：一高一低两只盆形喇叭同时响，泛音集中在两三千赫；电瓶车是单只小喇叭
        float Disc(float t, float hz) { float v = 0; for (int k = 1; k < 14; k++) { float f = hz * k; v += S(t, f) * (1f / k + 0.55f * Mathf.Exp(-Mathf.Pow((f - 2500) / 800, 2))); } return v; }
        hornCar = Loop(Make("hornCar", 2.25f, (t, n) => Disc(t, 412) + 0.9f * Disc(t, 516), true)); hornBike = Loop(Make("hornBike", 2.25f, (t, n) => { float v = 0; for (int k = 1; k < 8; k++) v += S(t, 640 * k) / k; return v; }, true)); ding = Make("ding", 0.9f, (t, n) => (S(t, 880) + (t > 0.12f ? S(t, 1320) : 0)) * Mathf.Exp(-t * 5), false);
    }
    public void Ding(string voice) { once.PlayOneShot(ding, 0.35f); var v = Resources.Load<AudioClip>("v_" + voice); if (v) { var s = gameObject.AddComponent<AudioSource>(); s.clip = v; s.volume = 0.75f; s.PlayDelayed(0.45f); Destroy(s, v.length + 1); } }
    public void Bump(float hit) => once.PlayOneShot(bump, Mathf.Clamp01(hit / 7));
    public void Tick(Life me, float dt) { float v = Mathf.Abs(me.speed); city.volume = 0.30f; rain.volume = Mathf.Lerp(rain.volume, Weather.Rain * 0.16f, 2 * dt); hornCar.volume = Mathf.MoveTowards(hornCar.volume, honk && me.driving ? 0.34f : 0, 9 * dt); hornBike.volume = Mathf.MoveTowards(hornBike.volume, honk && !me.driving ? 0.16f : 0, 6 * dt); siren.volume = Mathf.Lerp(siren.volume, alarm * alarm * 0.22f, 3 * dt); motor.volume = Mathf.Lerp(motor.volume, me.riding ? 0.03f + v * 0.011f : 0, 6 * dt); motor.pitch = 0.6f + v * 0.09f; wind.volume = Mathf.Lerp(wind.volume, me.riding ? v * v * 0.0024f : 0, 4 * dt); walked += me.walk * dt; if (walked > (me.walk > 2.4f ? 1.25f : 0.72f)) { walked = 0; once.PlayOneShot(step, 0.20f); } }
}
