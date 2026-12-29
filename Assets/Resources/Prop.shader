Shader "Hupiao/Prop"
{
    Properties { _Color("", Color) = (1,1,1,1) _MainTex("", 2D) = "white" {} _BumpMap("", 2D) = "bump" {} _Gloss("", Float) = 0.2 _Metal("", Float) = 0 _Glow("", Float) = 0 _Cut("", Float) = -1 _Cull("", Float) = 2 _RoughMap("", 2D) = "white" {} _UseRough("", Float) = 0 _MetalMap("", 2D) = "white" {} _Leaf("", Float) = 0 _Dirt("", Float) = 0 _Lit("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" } Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard nolightmap addshadow
        #pragma target 3.5
        #include "Common.cginc"
        sampler2D _MainTex, _BumpMap, _RoughMap, _MetalMap; half _UseRough, _Leaf, _Dirt, _Lit; half4 _Color; half _Gloss, _Metal, _Glow, _Cut;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float4 t = tex2D(_MainTex, IN.uv_MainTex) * _Color; clip(t.a - _Cut); o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); float3 n = WorldNormalVector(IN, o.Normal);
            // 旧和脏：大块褪色、往下流的水渍、墙脚的灰，都按世界位置算，只给不会动的东西用
            half rg = 0; if (_Dirt > 0) { float2 q = abs(n.y) > 0.6 ? IN.worldPos.xz : float2(dot(IN.worldPos.xz, float2(n.z, -n.x)), IN.worldPos.y); half a = fbm(q * 0.9 + 3), b = fbm(float2(q.x * 7, q.y * 0.6)), d = fbm(q * 9); t.rgb = lerp(t.rgb, dot(t.rgb, half3(0.3, 0.6, 0.1)), 0.18 * _Dirt); t.rgb *= lerp(1, lerp(0.50, 1.10, a) * lerp(0.70, 1.05, b) * lerp(0.85, 1.08, d), _Dirt) * lerp(1, 0.62, _Dirt * saturate(0.5 - IN.worldPos.y)); rg = (d - 0.5) * 0.5 * _Dirt; }
            o.Albedo = t.rgb; half mt = _Metal * tex2D(_MetalMap, IN.uv_MainTex).r; o.Smoothness = _UseRough > 0.5 ? 1 - tex2D(_RoughMap, IN.uv_MainTex).r : saturate(_Gloss + rg * _Gloss * 1.6); o.Metallic = mt; o.Emission = t.rgb * _Glow + t.rgb * _Lit * half3(1, 0.80, 0.58) + t.rgb * (1 - mt * 0.6) * (cityLight(IN.worldPos, n) + _Leaf * 0.5 * lightAt(IN.worldPos.xz) * saturate(1.3 - IN.worldPos.y / 9));
        }
        ENDCG
    }
}
