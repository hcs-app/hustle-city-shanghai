using UnityEngine;

/// 声音：没有一直响的底噪；电机声用代码合成，订单提示是录音
public class Sound : MonoBehaviour
{
    public bool honk; AudioSource hornCar, hornBike; AudioSource motor, whine, siren, once; public float alarm; AudioClip bump, ding; AudioClip[] steps = new AudioClip[1], runs; int lastStep; float was, load; const int Rate = 44100;
    AudioSource Loop(AudioClip c) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.Play(); return s; }
    static AudioClip Make(string n, float sec, System.Func<float, float, float> f, bool loop) { int N = (int)(sec * Rate), F = loop ? Rate / 4 : 0; var d = new float[N]; var r = new System.Random(4); float lp = 0, peak = 0.01f; for (int i = 0; i < N; i++) { lp += ((float)r.NextDouble() * 2 - 1 - lp) * 0.06f; d[i] = f(i / (float)Rate, lp); peak = Mathf.Max(peak, Mathf.Abs(d[i])); } for (int i = 0; i < F; i++) { float k = i / (float)F; d[i] = d[i] * k + d[N - F + i] * (1 - k); } for (int i = 0; i < N; i++) d[i] *= 0.8f / peak; System.Array.Resize(ref d, N - F); var c = AudioClip.Create(n, N - F, 1, Rate, false); c.SetData(d, 0); return c; }
    AudioSource Horn(AudioClip c) { var o = new GameObject(c.name); o.transform.SetParent(transform, false); var s = o.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.Play(); var f = o.AddComponent<AudioLowPassFilter>(); f.cutoffFrequency = 3000; f.lowpassResonanceQ = 1; var e = o.AddComponent<AudioReverbFilter>(); e.reverbPreset = AudioReverbPreset.City; return s; }
    /// 脚步只用真实录音（Resources/step_0…）；没有录音就不出声，不再合成
    AudioSource shoe; public int walkedSteps; public void Step(float speed) { walkedSteps++; if (steps[0] == null) return; if (!shoe) shoe = gameObject.AddComponent<AudioSource>(); bool fast = speed > 2.4f; var from = fast ? runs : steps; int k = Random.Range(0, from.Length - 1); if (k >= lastStep) k++; k %= from.Length; lastStep = k; shoe.pitch = Random.Range(0.96f, 1.04f); shoe.PlayOneShot(from[k], (fast ? 0.42f : 0.26f) * Random.Range(0.85f, 1)); }
    static float S(float t, float hz) => Mathf.Sin(t * hz * 6.28318f);
    void Awake()
    {
        motor = Loop(Make("motor", 2, (t, n) => 0.4f * S(t, 180) + 0.22f * S(t, 360) + 0.12f * S(t, 900) , true)); // 电车没有发动机声，只有很轻的电机高音；胎噪、风噪、雨声这些沙沙的循环声都不放
        whine = Loop(Make("whine", 2, (t, n) => 0.5f * S(t, 520) + 0.22f * S(t, 1040) + 0.10f * S(t, 1564) + 0.05f * S(t, 2600), true)); siren = Loop(Make("siren", 4, (t, n) => { return Mathf.Sin(6.28318f * (620 * t) - 260 * 2 * Mathf.Cos(t * 3.14159f)) * 0.7f; }, true)); once = gameObject.AddComponent<AudioSource>();
        { var l = new System.Collections.Generic.List<AudioClip>(); for (int k = 0; k < 12; k++) { var c = Resources.Load<AudioClip>("step_" + k); if (c) l.Add(c); } steps = l.Count > 1 ? l.ToArray() : new AudioClip[1]; l.Clear(); for (int k = 0; k < 12; k++) { var c = Resources.Load<AudioClip>("run_" + k); if (c) l.Add(c); } runs = l.Count > 1 ? l.ToArray() : steps; } bump = Make("bump", 0.5f, (t, n) => (n * 3 + S(t, 70) + 0.4f * S(t, 410)) * Mathf.Exp(-t * 13), false); // 汽车喇叭：一高一低两只盆形喇叭同时响，泛音集中在两三千赫；电瓶车是单只小喇叭
        // 每个泛音错开相位、带一点点抖动，再过一层低通和街道回声，才像隔着车头听到的
        float Disc(float t, float hz, int q) { float v = 0, w = 0.0035f * S(t, 5.3f + q) ; for (int k = 1; k < 9; k++) { float f = hz * k; v += Mathf.Sin(6.2831853f * f * t + k * k * 1.7f + q * 2.1f + k * w) * (1f / Mathf.Pow(k, 1.15f) + 0.20f * Mathf.Exp(-Mathf.Pow((f - 1900) / 650, 2))); } return v; }
        hornCar = Horn(Make("hornCar", 2.25f, (t, n) => { float v = Disc(t, 420, 0) + 0.85f * Disc(t, 500, 1) + n * 0.25f; return v / (1 + 0.25f * Mathf.Abs(v)); }, true)); hornBike = Horn(Make("hornBike", 2.25f, (t, n) => { float v = 0; for (int k = 1; k < 8; k++) v += Mathf.Sin(6.2831853f * 640 * k * t + k * k * 1.3f) / (k * Mathf.Sqrt(k)); return v; }, true)); ding = Make("ding", 0.9f, (t, n) => (S(t, 880) + (t > 0.12f ? S(t, 1320) : 0)) * Mathf.Exp(-t * 5), false);
    }
    public void Ding(string voice) { once.PlayOneShot(ding, 0.35f); var v = Resources.Load<AudioClip>("v_" + voice); if (v) { var s = gameObject.AddComponent<AudioSource>(); s.clip = v; s.volume = 0.75f; s.PlayDelayed(0.45f); Destroy(s, v.length + 1); } }
    AudioClip door; /// 关车门：闷闷的一声，带一点锁扣响
    public void Door() { if (!door) { const int R = 44100, N = R / 3; var d = new float[N]; var r = new System.Random(5); float lp = 0; for (int i = 0; i < N; i++) { float t = i / (float)R, w = (float)r.NextDouble() * 2 - 1; lp += (w - lp) * 0.06f; d[i] = Mathf.Sin(2 * Mathf.PI * 74 * t) * Mathf.Exp(-t * 24) * 0.7f + lp * Mathf.Exp(-t * 30) * 1.6f + w * 0.12f * Mathf.Exp(-Mathf.Abs(t - 0.018f) * 420); } door = AudioClip.Create("Door", N, 1, R, false); door.SetData(d, 0); } once.PlayOneShot(door, 0.5f); }
    /// 听不见的就暂停，不让它在后台空转
    static void Rest(AudioSource s) { if (s.volume < 0.0008f) { if (s.isPlaying) s.Pause(); } else if (!s.isPlaying) s.UnPause(); }
    public void Bump(float hit) => once.PlayOneShot(bump, Mathf.Clamp01(hit / 7));
    /// 油车：六个挡，转速升到头就换挡掉下来；收油声音变小，停着是怠速。有录音用录音（eng_car 普通车、eng_sport 跑车），没有才用合成的
    static readonly float[] Gear = { 0.15f, 0.27f, 0.41f, 0.58f, 0.78f, 1.02f }; int gear; float rpm = 0.14f, shift; AudioClip hum, car, sport; bool looked;
    void Engine(Life me, float v, bool fuel, float dt)
    {
        if (!looked) { looked = true; hum = motor.clip; car = Resources.Load<AudioClip>("eng_car"); sport = Resources.Load<AudioClip>("eng_sport"); }
        if (!fuel) { motor.volume = Mathf.MoveTowards(motor.volume, 0, 0.6f * dt); gear = 0; rpm = 0.14f; return; }
        int kind = me.kindNow; bool fast = kind > 0; var clip = (fast ? sport : car) ?? car ?? hum; if (motor.clip != clip) { motor.clip = clip; motor.Play(); }
        float top = Life.Cars[Mathf.Clamp(kind, 0, Life.Cars.Length - 1)].top, gas = Mathf.Clamp01(load), high = Mathf.Lerp(0.52f, 0.92f, gas); float At(int g) => v / (top * Gear[g]); shift -= dt;
        if (shift <= 0) { if (gear < 5 && At(gear) > high) { gear++; shift = 0.35f; } else if (gear > 0 && At(gear) < 0.30f && At(gear - 1) < high - 0.08f) { gear--; shift = 0.3f; } }
        rpm = Mathf.Lerp(rpm, Mathf.Max(0.14f, Mathf.Min(1, At(gear))), 9 * dt); bool real = clip != hum; motor.pitch = real ? Mathf.Lerp(0.92f, 2.7f, Mathf.InverseLerp(0.14f, 1, rpm)) : 0.35f + rpm * 1.5f;
        motor.volume = Mathf.Lerp(motor.volume, (real ? 0.10f : 0.035f) * (0.55f + 0.7f * rpm + 0.9f * gas) * (shift > 0.2f ? 0.6f : 1), 8 * dt);
    }
    public void Tick(Life me, float dt) { float v = Mathf.Abs(me.speed); hornCar.pitch = Mathf.Lerp(0.94f, 1, hornCar.volume / 0.26f); hornCar.volume = Mathf.MoveTowards(hornCar.volume, honk && me.driving ? 0.26f : 0, 6 * dt); hornBike.volume = Mathf.MoveTowards(hornBike.volume, honk && !me.driving ? 0.13f : 0, 6 * dt); siren.volume = Mathf.Lerp(siren.volume, alarm * alarm * 0.22f, 3 * dt); bool fuel = me.driving && me.Fuel, ev = me.riding && !fuel; load = Mathf.Lerp(load, dt > 0 ? Mathf.Clamp01(Mathf.Abs(v - was) / dt / 6) : 0, 5 * dt); was = v;
        Engine(me, v, fuel, dt);
        whine.volume = Mathf.Lerp(whine.volume, ev ? Mathf.Clamp01(v / 3) * (0.006f + 0.030f * load) : 0, 7 * dt); whine.pitch = 0.45f + v * 0.055f; Rest(motor); Rest(whine); Rest(siren); Rest(hornCar); Rest(hornBike); }
}
