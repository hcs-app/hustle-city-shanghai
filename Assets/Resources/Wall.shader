Shader "Hupiao/Wall"
{
    // 真墙：砖、灰泥、混凝土，带凹凸、雨水痕和墙脚的脏。uv 是米，顶点色 r = 种子
    Properties { _Brick("", 2D) = "gray" {} _BrickN("", 2D) = "bump" {} _Plaster("", 2D) = "gray" {} _PlasterN("", 2D) = "bump" {} _Concrete("", 2D) = "gray" {} _ConcreteN("", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap addshadow
        #pragma target 3.5
        #include "Common.cginc"
        sampler2D _Brick, _BrickN, _Plaster, _PlasterN, _Concrete, _ConcreteN;
        struct Input { float2 wall; float4 color : COLOR; float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wall = v.texcoord.xy; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float s = IN.color.r, pick = frac(s * 11.9); float2 u = IN.wall; float3 a, n; float g;
            if (pick < 0.45) { a = tex2D(_Brick, u * 0.42).rgb * float3(0.95, 0.80, 0.72); n = UnpackNormal(tex2D(_BrickN, u * 0.42)); g = 0.14; } else if (pick < 0.75) { a = tex2D(_Plaster, u * 0.3).rgb * lerp(float3(1.05, 0.95, 0.78), float3(0.95, 0.97, 0.95), frac(s * 23)) * 1.15; n = UnpackNormal(tex2D(_PlasterN, u * 0.3)); g = 0.12; } else { a = tex2D(_Concrete, u * 0.28).rgb * 0.95; n = UnpackNormal(tex2D(_ConcreteN, u * 0.28)); g = 0.18; }
            float drip = fbm(float2(u.x * 5.5, u.y * 0.35) + s * 70), patch = fbm(u * 0.55 + s * 31); a *= lerp(1, 0.52, smoothstep(0.50, 0.78, drip) * 0.8); a = lerp(a, a * float3(0.72, 0.76, 0.70), smoothstep(0.55, 0.75, patch)); float foot = saturate(1 - u.y / (0.5 + patch * 1.2)); a *= 1 - foot * 0.55; n.xy *= 1.5; n = normalize(n);
            o.Normal = n; float3 wn = WorldNormalVector(IN, n); o.Albedo = a; o.Smoothness = g + foot * 0.25; o.Emission = a * cityLight(IN.worldPos, wn) * (0.80 + 0.20 * dot(n.xy, float2(0.3, 0.9)) * 3);
        }
        ENDCG
    }
}
