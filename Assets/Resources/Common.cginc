// 全城灯光烤在一张俯视图里：路灯、店铺、招牌的光都从这里取，所有材质共用
sampler2D _CityLight; float4 _CityRect; // 左下角 xz，边长
// 时间和天气，由 Weather.cs 写入；没写时都是 0，也就是夜里
float _Day, _Dusk, _Rain, _Wet; float3 _SunDir;
float3 lightAt(float2 p) { float3 l = tex2Dlod(_CityLight, float4((p - _CityRect.xy) / _CityRect.z, 0, 0)).rgb; return (l / (1 + 0.28 * max(l.r, max(l.g, l.b)))) * (1 - 0.94 * _Day) + float3(0.030, 0.034, 0.050) * (1 - _Day); }
float3 cityLight(float3 p, float3 n) { float3 a = lightAt(p.xz + n.xz * 0.6), b = lightAt(p.xz + n.xz * 3.2); float up = 0.62 + 0.38 * n.y; return lerp(a, b, 0.6 * length(n.xz)) * up * saturate(1.12 - p.y / 11) * saturate(1.12 - p.y / 11); }
float h21(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
// 噪声预先存在一张 256 格的图里，查一次图代替四次现算
sampler2D _Noise;
float vnoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return tex2Dlod(_Noise, float4((i + f + 0.5) / 256, 0, 0)).r; }
float fbm(float2 p) { return vnoise(p) * 0.5 + vnoise(p * 2.03 + 7) * 0.27 + vnoise(p * 4.1 + 3) * 0.15 + vnoise(p * 8.3) * 0.08; }
// 假室内：从窗口往里看到的后墙、侧墙、天花板。q 窗内位置(米)，s 房间尺寸，d 视线方向(墙面坐标)
float3 room(float2 q, float3 s, float3 d, out float3 hit) { float3 inv = 1 / (abs(d) + 1e-4); float tx = (d.x > 0 ? s.x - q.x : q.x) * inv.x, ty = (d.y > 0 ? s.y - q.y : q.y) * inv.y, tz = s.z * inv.z, t = min(tx, min(ty, tz)); hit = float3(q, 0) + d * t; return t == tz ? float3(1, 0, 0) : t == tx ? float3(0, 1, 0) : float3(0, 0, 1); }

/// 没有云的天色，天空、玻璃和远处的水面共用
float3 skyBase(float3 d)
{
    float h = saturate(d.y); float3 n = lerp(float3(0.115, 0.080, 0.098), float3(0.020, 0.024, 0.052), smoothstep(0, 0.42, h)); n = lerp(n, float3(0.008, 0.010, 0.026), smoothstep(0.3, 1, h)); n += float3(0.10, 0.045, 0.06) * pow(saturate(d.x), 3) * (1 - smoothstep(0, 0.35, h));
    float s = saturate(dot(d, _SunDir)); float3 a = lerp(float3(0.66, 0.75, 0.84), float3(0.17, 0.33, 0.62), pow(h, 0.55)); a += float3(1, 0.85, 0.62) * (0.22 * pow(s, 6) + 0.5 * pow(s, 60)); a = lerp(a, lerp(float3(0.50, 0.53, 0.56), float3(0.36, 0.39, 0.43), h), _Rain);
    float3 c = lerp(n, a, _Day); float low = 1 - smoothstep(0, 0.45, h); return c + _Dusk * (float3(0.95, 0.36, 0.10) * low * (0.25 + 0.75 * pow(s, 3)) + float3(0.20, 0.07, 0.16) * smoothstep(0.7, 0.1, h));
}
