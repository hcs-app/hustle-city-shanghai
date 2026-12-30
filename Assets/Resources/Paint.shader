Shader "Hupiao/Paint"
{
    // 车漆：底漆里有金属颗粒，外面一层清漆反光
    Properties { _Color("", Color) = (1,0,0,1) _Flake("", Float) = 1 _Gloss("", Float) = 0.7 _MainTex("", 2D) = "white" {} _From("", Color) = (1,1,1,1) _Swap("", Float) = 0 _Own("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap addshadow
        #pragma target 3.5
        #include "Common.cginc"
        half4 _Color; half _Flake, _Gloss, _Own; sampler2D _MainTex; float4 _From; float _Swap; struct Input { float2 uv_MainTex; float3 obj; float3 worldPos; float3 worldNormal; float3 viewDir; float3 col; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.obj = v.vertex.xyz; o.col = v.color.rgb; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.worldNormal), V = normalize(IN.viewDir); float nv = saturate(dot(n, V)); float dist = length(IN.worldPos - _WorldSpaceCameraPos); float2 g = floor((IN.obj.xz + IN.obj.yx * 0.73) * 420); float f = pow(h21(g), 14) * saturate(1.3 - dist / 3) * _Flake * 0.35;
            // 有贴图时，只把原来的漆色换成新颜色，黑色饰条、格栅保持原样
            float3 t = tex2D(_MainTex, IN.uv_MainTex).rgb; float k = dot(t, _From.rgb) / dot(_From.rgb, _From.rgb), w = _Swap * smoothstep(0.45, 0.2, length(t - k * _From.rgb) / (length(t) + 0.01)); float body = _Swap > 0.5 ? w : 1; f *= body;
            float3 c = lerp(_Swap > 0.5 ? t : t * (_Own > 0.5 ? IN.col : _Color.rgb), _Color.rgb * min(lerp(k, 1, 0.35), 1.2) * saturate(k * 8), w) * lerp(0.45, 1.15, nv); o.Albedo = c; o.Metallic = 0.45 * body; o.Smoothness = lerp(0.4, _Gloss, body); float3 L = cityLight(IN.worldPos, n); float fr = 0.04 + 0.9 * pow(1 - nv, 5); float3 R = reflect(-V, n); float3 sky = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, R, 0).rgb * unity_SpecCube0_HDR.x;
            o.Emission = c * L * (0.75 + f * 5) + sky * fr * lerp(0.35, 1, body);
        }
        ENDCG
    }
}
