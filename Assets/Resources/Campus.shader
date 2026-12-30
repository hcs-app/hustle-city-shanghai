Shader "Hupiao/Campus"
{
    // 园区的墙面、路面、草地：贴图按世界位置铺，再按种类加缝、水渍、裂纹。
    // _Kind 1 白涂料墙 2 柏油 3 铺地砖 4 草 5 玻璃砖 6 金属波纹板 7 木地板 8 金属板 9 混凝土 10 横百叶
    Properties { _Color("", Color) = (1,1,1,1) _MainTex("", 2D) = "gray" {} _BumpMap("", 2D) = "bump" {} _Kind("", Float) = 1 _Scale("", Float) = 0.4 _Mean("", Float) = 0.3 _Tex("", Float) = 0.6 _Bump("", Float) = 0.6 _Gloss("", Float) = 0.2 _Metal("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap
        #pragma target 3.5
        #include "Common.cginc"
        sampler2D _MainTex, _BumpMap; half4 _Color; float _Kind, _Scale, _Mean, _Tex, _Bump, _Gloss, _Metal;
        struct Input { float3 worldPos; float3 wn; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); float3 n = v.normal; o.wn = UnityObjectToWorldNormal(n); v.tangent = abs(n.y) > 0.6 ? float4(1, 0, 0, -sign(n.y)) : float4(normalize(float3(n.z, 0, -n.x)), 1); }
        // 一条细缝：远了自动变淡，不闪
        float seam(float x, float period, float w) { float f = abs(frac(x / period + 0.5) - 0.5) * period, a = fwidth(x) + 1e-4; return smoothstep(w + a, w, f) * saturate(w * 2.5 / a); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.wn), P = IN.worldPos; bool level = abs(n.y) > 0.6; float2 q = level ? P.xz : float2(dot(P.xz, float2(n.z, -n.x)), P.y); float dist = length(_WorldSpaceCameraPos - P); int k = (int)(_Kind + 0.5);
            float3 t = tex2D(_MainTex, q * _Scale).rgb, t2 = tex2D(_MainTex, q.yx * _Scale * 0.37 + 0.31).rgb; float lum = dot(t, float3(0.3, 0.6, 0.1)) / _Mean, lum2 = dot(t2, float3(0.3, 0.6, 0.1)) / _Mean; float3 c = _Color.rgb * lerp(1, lum * lerp(1, lum2, 0.5), _Tex); float g = _Gloss; float3 nt = UnpackNormal(tex2D(_BumpMap, q * _Scale)); nt.xy *= _Bump * saturate(1.4 - dist / 60);
            float big = fbm(q * 0.13 + 4), mid = fbm(q * 0.9 + 17);
            if (k == 1)
            {
                c *= lerp(0.88, 1.05, big) * lerp(0.93, 1.03, mid); if (!level) { float run = fbm(float2(q.x * 4.5, q.y * 0.22) + 9); c *= lerp(1, float3(0.84, 0.83, 0.79), smoothstep(0.55, 0.85, run) * 0.6); float foot = saturate(1 - (P.y + (mid - 0.5) * 0.7) / 0.8); c *= lerp(1, float3(0.60, 0.57, 0.51), foot * foot * 0.8); c *= 1 - 0.10 * seam(P.y - 0.25, 3.95, 0.010); } else c *= lerp(0.55, 0.75, mid);
            }
            else if (k == 2)
            {
                float2 pc = floor(q / float2(5.5, 3.2)), pf = frac(q / float2(5.5, 3.2)); float patch = step(h21(pc + 4), 0.07) * step(0.12, pf.x) * step(pf.x, 0.9) * step(0.15, pf.y) * step(pf.y, 0.85); float crack = smoothstep(0.014, 0.003, abs(fbm(q * 0.42 + 21) - 0.52)) * smoothstep(0.45, 0.65, fbm(q * 0.09 + 3)) * saturate(1.5 - dist / 40);
                c *= lerp(0.78, 1.12, fbm(q * 0.35)) * lerp(1, 0.68, patch) * (1 - 0.6 * crack) * (1 - 0.3 * smoothstep(0.66, 0.80, fbm(q * 0.8 + 31))); g = lerp(g, 0.62, _Wet);
            }
            else if (k == 3) { c *= lerp(0.80, 1.10, h21(floor(q / float2(0.667, 0.333)))) * lerp(0.75, 1.08, mid) * lerp(0.86, 1.05, big); g = lerp(g, 0.6, _Wet); }
            else if (k == 4)
            {
                float d = saturate(lum * 0.55 + (fbm(q * 13) - 0.5) * 0.5 * saturate(1.6 - dist / 30)); c = lerp(float3(0.026, 0.050, 0.013), float3(0.120, 0.165, 0.045), d) * lerp(0.72, 1.18, fbm(q * 0.55)); c = lerp(c, float3(0.150, 0.130, 0.060) * (0.5 + d), smoothstep(0.60, 0.82, fbm(q * 0.21 + 40)) * 0.55) * _Color.rgb; nt.xy *= 1.5; g = 0.04;
            }
            else if (k == 5)
            {
                float s = level ? 0.3 : 0.2; float2 id = floor(q / s); float r = h21(id), j = max(seam(q.x, s, 0.006), seam(q.y, s, 0.006)); c = _Color.rgb * lerp(0.62, 1.5, r * r) * lerp(float3(1, 1, 1), float3(0.86, 1.05, 1.06), h21(id + 5)); c = lerp(c, 0.10, j); g = lerp(_Gloss, 0.2, j); nt = float3((float2(h21(id + 2), h21(id + 8)) - 0.5) * 0.06 * saturate(1.5 - dist / 30), 1); if (!level) c *= lerp(0.7, 1, saturate(P.y / 0.8));
            }
            else if (k == 6) { float a = fwidth(q.x), w = saturate(0.05 / a); float ph = frac(q.x / 0.16); nt = float3(sin(ph * 6.2832) * 0.65 * w, 0, 1); c *= lerp(1, lerp(0.55, 1.12, smoothstep(0.05, 0.4, ph)), w) * lerp(0.86, 1.06, big) * (1 - 0.3 * seam(q.y, 2.4, 0.006)); }
            else if (k == 10) { float w = saturate(0.09 / fwidth(q.y)), ph = frac(q.y / 0.3); c *= lerp(0.78, lerp(0.22, 1.2, smoothstep(0.36, 0.44, ph)), w) * lerp(0.9, 1.06, big) * (1 - 0.35 * seam(q.x, 2.4, 0.012)); }
            else if (k == 7) { float id = floor(q.y / 0.14); c *= lerp(0.68, 1.18, h21(float2(id, floor(q.x / 2.4 + h21(float2(id, 3)))))) * lerp(0.82, 1.12, fbm(q * float2(1.6, 34))); c *= 1 - 0.75 * seam(q.y, 0.14, 0.005); }
            else if (k == 8) { float2 s = float2(1.2, 1.32), id = floor(q / s); c *= lerp(0.90, 1.07, h21(id + 1)) * lerp(0.90, 1.03, fbm(float2(q.x * 3, q.y * 0.25))); float j = max(seam(q.x, s.x, 0.006), seam(q.y, s.y, 0.006)); c *= 1 - 0.55 * j; nt = float3((float2(h21(id + 2), h21(id + 8)) - 0.5) * 0.025, 1); }
            else { c *= lerp(0.80, 1.08, big) * lerp(0.86, 1.06, mid); if (!level) { c *= lerp(0.72, 1, saturate(P.y / 0.7)); c *= lerp(1, 0.82, smoothstep(0.5, 0.8, fbm(float2(q.x * 4, q.y * 0.3)))); } }
            o.Normal = normalize(float3(nt.xy, max(nt.z, 0.2))); o.Albedo = saturate(c) * (k == 4 || !level ? 1 : lerp(1, 0.62, _Wet)); o.Smoothness = saturate(g); o.Metallic = _Metal; o.Emission = o.Albedo * cityLight(P, n);
        }
        ENDCG
    }
    Fallback "VertexLit"
}
