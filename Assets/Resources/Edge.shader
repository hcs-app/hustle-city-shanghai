Shader "Hupiao/Edge"
{
    // 抹掉残留的锯齿：找到明暗突变的边，顺着边的方向混一点
    Properties { _MainTex("", 2D) = "black" {} }
    SubShader { Cull Off ZWrite Off ZTest Always Pass { CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _MainTex_TexelSize;
        float3 T(float2 u) { return tex2Dlod(_MainTex, float4(u, 0, 0)).rgb; } float L(float3 c) { return sqrt(dot(c, float3(0.299, 0.587, 0.114))); }
        float4 frag(v2f_img i) : SV_Target
        {
            float2 e = _MainTex_TexelSize.xy; float3 m = T(i.uv); float a = L(T(i.uv + e * float2(-0.5, -0.5))), b = L(T(i.uv + e * float2(0.5, -0.5))), c = L(T(i.uv + e * float2(-0.5, 0.5))), d = L(T(i.uv + e * float2(0.5, 0.5))), k = L(m);
            float lo = min(k, min(min(a, b), min(c, d))), hi = max(k, max(max(a, b), max(c, d))); if (hi - lo < max(0.03, hi * 0.10)) return float4(m, 1);
            float2 g = float2(-((a + b) - (c + d)), (a + c) - (b + d)); float r = max((a + b + c + d) * 0.03, 0.008); g = clamp(g / (min(abs(g.x), abs(g.y)) + r), -8, 8) * e;
            float3 p = 0.5 * (T(i.uv + g * (1.0 / 3 - 0.5)) + T(i.uv + g * (2.0 / 3 - 0.5))), q = p * 0.5 + 0.25 * (T(i.uv - g * 0.5) + T(i.uv + g * 0.5)); float s = L(q); return float4(s < lo || s > hi ? p : q, 1);
        }
    ENDCG } }
}
