Shader "Mayapur/Footprint"
{
    Properties { _Tint("Shadow tint",Color) = (0.36,0.18,0.10,0.55) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out Vert(float4 p:POSITION, float2 uv:TEXCOORD0)
            {
                Out o; o.pos=TransformObjectToHClip(p.xyz); o.uv=2*uv-1; return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float d=dot(i.uv,i.uv);
                return half4(_Tint.rgb, _Tint.a * pow(saturate(1-d),2));
            }
            ENDHLSL
        }
    }
}