Shader "Hupiao/Upscale"
{
    // 低清画面放大到窗口大小，再按局部明暗锐化，不会出白边
    Properties { _MainTex("", 2D) = "black" {} _Sharp("", Float) = 0.5 }
    SubShader { Cull Off ZWrite Off ZTest Always Pass { CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _MainTex_TexelSize; float _Sharp;
        float4 frag(v2f_img i) : SV_Target
        {
            // 五点双三次采样，边缘比普通拉伸清楚；再锐化，但不超出周围的亮度范围，免得出白边
            float2 T = _MainTex_TexelSize.xy, px = i.uv / T - 0.5, b = floor(px) + 0.5, f = px + 0.5 - b, f2 = f * f, f3 = f2 * f;
            float2 w0 = -0.5 * f3 + f2 - 0.5 * f, w1 = 1.5 * f3 - 2.5 * f2 + 1, w3 = 0.5 * f3 - 0.5 * f2, w2 = 1 - w0 - w1 - w3, w12 = w1 + w2, p0 = (b - 1) * T, p12 = (b + w2 / w12) * T, p3 = (b + 2) * T;
            float3 c = tex2D(_MainTex, p12).rgb, n = tex2D(_MainTex, float2(p12.x, p0.y)).rgb, s = tex2D(_MainTex, float2(p12.x, p3.y)).rgb, l = tex2D(_MainTex, float2(p0.x, p12.y)).rgb, r = tex2D(_MainTex, float2(p3.x, p12.y)).rgb;
            float k0 = w12.x * w0.y, k1 = w0.x * w12.y, k2 = w12.x * w12.y, k3 = w3.x * w12.y, k4 = w12.x * w3.y; float3 v = (n * k0 + l * k1 + c * k2 + r * k3 + s * k4) / (k0 + k1 + k2 + k3 + k4);
            float3 lo = min(c, min(min(n, s), min(r, l))), hi = max(c, max(max(n, s), max(r, l))); return float4(clamp(v + (v * 4 - n - s - r - l) * _Sharp * 0.6, lo, hi), 1);
        }
    ENDCG } }
}
