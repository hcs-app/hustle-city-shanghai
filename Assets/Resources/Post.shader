Shader "Hupiao/Post"
{
    Properties { _MainTex("", 2D) = "black" {} _Bloom("", 2D) = "black" {} _AO("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom, _AO, _CameraDepthTexture; float4 _CameraDepthTexture_TexelSize; float2 _Tan; float4 _MainTex_TexelSize; float _Expo, _Day;
    float3 box(float2 uv, float r) { float2 e = _MainTex_TexelSize.xy * r; return (tex2D(_MainTex, uv + e).rgb + tex2D(_MainTex, uv - e).rgb + tex2D(_MainTex, uv + float2(e.x, -e.y)).rgb + tex2D(_MainTex, uv + float2(-e.x, e.y)).rgb) / 4; }
    float4 cut(v2f_img i) : SV_Target { float3 c = min(box(i.uv, 1), 12); float b = max(c.r, max(c.g, c.b)); return float4(c * saturate((b - 0.55) / max(b, 0.001)), 1); }
    float4 down(v2f_img i) : SV_Target { return float4(box(i.uv, 1), 1); }
    float4 up(v2f_img i) : SV_Target { return float4(box(i.uv, 0.7), 1); }
    float3 vpos(float2 uv) { float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); return float3((uv * 2 - 1) * _Tan * z, z); }
    float h(float2 p);
    /// 墙角、车底、货架缝隙里自然变暗
    float4 ao(v2f_img i) : SV_Target
    {
        float3 p = vpos(i.uv); if (p.z > 90) return 1; float2 e = _CameraDepthTexture_TexelSize.xy * 1.5; float3 a = vpos(i.uv + float2(e.x, 0)) - p, a2 = p - vpos(i.uv - float2(e.x, 0)), b = vpos(i.uv + float2(0, e.y)) - p, b2 = p - vpos(i.uv - float2(0, e.y)); if (abs(a2.z) < abs(a.z)) a = a2; if (abs(b2.z) < abs(b.z)) b = b2; float3 n = normalize(cross(b, a)); if (n.z > 0) n = -n;
        float sum = 0, ang = h(i.uv * 913) * 6.283; for (int k = 0; k < 9; k++) { float r = (k + 0.5) / 9, t = ang + k * 2.4; float rad = lerp(0.05, 0.85, r * r); float2 q = i.uv + float2(cos(t), sin(t)) * rad / (p.z * _Tan) * 0.5; float3 d = vpos(q) - p; float l = length(d); sum += saturate(dot(d / max(l, 1e-4), n) - 0.08) * saturate(1.15 - l / 1.0); }
        float o = saturate(1 - sum / 9 * 2.3); return lerp(o, 1, saturate(p.z / 90));
    }
    float4 soft(v2f_img i) : SV_Target { float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv)), s = 0, w = 0; for (int y = -2; y <= 1; y++) for (int x = -2; x <= 1; x++) { float2 q = i.uv + (float2(x, y) + 0.5) * _MainTex_TexelSize.xy; float k = 1 / (0.02 + abs(LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, q)) - z) / z * 12); s += tex2D(_MainTex, q).r * k; w += k; } return s / w; }
    float h(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
    float4 final(v2f_img i) : SV_Target
    {
        float3 c0 = tex2D(_MainTex, i.uv).rgb; float3 c = c0 * lerp(tex2D(_AO, i.uv).r, 1, saturate(dot(c0, 0.33) * 0.7 - 0.3)) + tex2D(_Bloom, i.uv).rgb * lerp(0.17, 0.05, _Day); c *= _Expo; float2 q = i.uv - 0.5; c *= 1 - dot(q, q) * lerp(0.75, 0.35, _Day);
        c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14); c = saturate(c); float g = dot(c, float3(0.3, 0.6, 0.1)); c = lerp(g, c, 0.94); c = lerp(c, c * float3(0.92, 0.98, 1.12), (1 - g) * (1 - 0.8 * _Day)); c += (h(i.uv * 700 + _Time.y) - 0.5) * 0.004; return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment cut
        ENDCG }
        Pass { CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment down
        ENDCG }
        Pass { Blend One One CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment up
        ENDCG }
        Pass { CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment final
        ENDCG }
        Pass { CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert_img
        #pragma fragment ao
        ENDCG }
        Pass { CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert_img
        #pragma fragment soft
        ENDCG }
    }
}
