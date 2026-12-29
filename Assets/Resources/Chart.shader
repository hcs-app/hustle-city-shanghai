Shader "Hupiao/Chart"
{
    // 全市地图：0 数奇偶，1 按奇偶填色，2 直接画（路太细时保底几个像素宽）
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _View; float _Min, _Flip; fixed4 _Tone; struct a { float4 v : POSITION; float3 d : TEXCOORD0; }; float4 P(a i) { float2 p = i.v.xy + i.d.xy * max(i.d.z, _Min); p = (p - _View.xy) / _View.zw; return float4(p.x, p.y * _Flip, 0.5, 1); }
        float4 vert(a i) : SV_POSITION { return P(i); } fixed4 frag() : SV_Target { return _Tone; }
        ENDCG
        Pass { ColorMask 0 Stencil { Comp Always Pass Invert }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG }
        Pass { Stencil { Ref 0 Comp NotEqual Pass Zero }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG }
    }
}
