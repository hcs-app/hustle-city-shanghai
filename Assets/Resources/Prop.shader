Shader "Hupiao/Prop"
{
    Properties { _Color("", Color) = (1,1,1,1) _MainTex("", 2D) = "white" {} _BumpMap("", 2D) = "bump" {} _Gloss("", Float) = 0.2 _Metal("", Float) = 0 _Glow("", Float) = 0 _Cut("", Float) = -1 _Cull("", Float) = 2 _RoughMap("", 2D) = "white" {} _UseRough("", Float) = 0 _MetalMap("", 2D) = "white" {} _Leaf("", Float) = 0 _Dirt("", Float) = 0 _Lit("", Float) = 0 _Vert("", Float) = 0 _Off("", Float) = 0 _Hue("", Float) = 0 _Tone("", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" } Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap addshadow
        #pragma target 3.5
        #pragma multi_compile_local _ CUTOUT
        #include "Common.cginc"
        sampler2D _DeckLight, _MainTex, _BumpMap, _RoughMap, _MetalMap; half _Hue, _Tone, _UseRough, _Leaf, _Dirt, _Lit, _Vert, _Off; half4 _Color; half _Gloss, _Metal, _Glow, _Cut;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; float4 pal; float4 par; INTERNAL_DATA };
        // 合并过的模型：颜色和光泽在顶点里
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.pal = v.color; o.par = v.texcoord1; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float4 t = tex2D(_MainTex, IN.uv_MainTex) * _Color; half kG = _Gloss, kM = _Metal, kW = _Glow, kD = _Dirt; if (_Vert > 0.5) { t = float4(IN.pal.rgb, 1); kG = IN.par.x; kM = IN.par.y; kW = IN.par.z; kD = IN.par.w; kW *= 1 - _Off * 0.96; } kW *= lerp(1, 0.12, _Day); 
            // 路人衣服换色：绕着灰轴转色相，肤色的地方不动
            if (_Hue > 0) { half3 a = t.rgb; half3 e = sqrt(a); half hi = max(e.r, max(e.g, e.b)), lo = min(e.r, min(e.g, e.b)), sa = (hi - lo) / max(hi, 0.01), hu = (e.g - e.b) / max(hi - lo, 0.01); half skin = step(max(a.g, a.b), a.r) * smoothstep(0.06, 0.11, sa) * (1 - smoothstep(0.66, 0.74, sa)) * smoothstep(0.12, 0.2, hi) * smoothstep(-0.55, -0.4, hu); half cs = cos(_Hue), sn = sin(_Hue); half3 k = 0.57735; half3 b = saturate(a * cs + cross(k, a) * sn + k * dot(k, a) * (1 - cs)) * _Tone; t.rgb = lerp(b, a, skin); }
            #ifdef CUTOUT
            clip(t.a - _Cut);
            #endif
             o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); float3 n = WorldNormalVector(IN, o.Normal);
            // 旧和脏：大块褪色、往下流的水渍、墙脚的灰，都按世界位置算，只给不会动的东西用
            half rg = 0; if (kD > 0) { float2 q = abs(n.y) > 0.6 ? IN.worldPos.xz : float2(dot(IN.worldPos.xz, float2(n.z, -n.x)), IN.worldPos.y); half a = fbm(q * 0.9 + 3), b = fbm(float2(q.x * 7, q.y * 0.6)), d = fbm(q * 9); t.rgb = lerp(t.rgb, dot(t.rgb, half3(0.3, 0.6, 0.1)), 0.18 * kD); t.rgb *= lerp(1, lerp(0.50, 1.10, a) * lerp(0.70, 1.05, b) * lerp(0.85, 1.08, d), kD) * lerp(1, 0.62, kD * saturate(0.5 - IN.worldPos.y)); rg = (d - 0.5) * 0.5 * kD; }
            o.Albedo = t.rgb; half mt = kM * tex2D(_MetalMap, IN.uv_MainTex).r; o.Smoothness = _UseRough > 0.5 ? 1 - tex2D(_RoughMap, IN.uv_MainTex).r : saturate(kG + rg * kG * 1.6); o.Metallic = mt; if (_Leaf > 0) { float lv = fbm(IN.worldPos.xz * 0.6 + IN.worldPos.y); t.rgb *= lerp(half3(0.55, 0.95, 0.30), half3(0.85, 1.25, 0.42), lv); o.Albedo = t.rgb; o.Metallic = lerp(0.65, 0, _Day); o.Smoothness = 0; o.Occlusion = lerp(0.45, 0.9, _Day); } o.Emission = t.rgb * _Leaf * _Day * (0.30 + 1.1 * pow(saturate(dot(normalize(IN.worldPos - _WorldSpaceCameraPos), _SunDir)), 3) * (1 - _Rain)) + t.rgb * kW + t.rgb * _Lit * half3(1, 0.80, 0.58) + t.rgb * (1 - mt * 0.6) * (cityLight(IN.worldPos, n) + _Leaf * 0.5 * lightAt(IN.worldPos.xz) * saturate(1.3 - IN.worldPos.y / 9));
            if (_Lit > 0 && IN.worldPos.y > 1.5) o.Emission += o.Albedo * half3(1, 0.78, 0.53) * tex2D(_DeckLight, (IN.worldPos.xz - _CityRect.xy) / _CityRect.z).r * 2.4 * (1 - _Day);
        }
        ENDCG
    }
}
