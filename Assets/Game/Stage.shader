Shader "Mayapur/Stage"
{
    Properties
    {
        _MainTex("Plate", 2D) = "white" {}
        _Tint("Paint", Color) = (1,1,1,1)
        _Kind("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Kind;
            CBUFFER_END
            struct Input {float4 pos:POSITION; half3 normal:NORMAL; half4 col:COLOR; float2 uv:TEXCOORD0;};
            struct Varyings {float4 pos:SV_POSITION; half3 n:TEXCOORD0; half3 col:TEXCOORD1; float2 uv:TEXCOORD2;};
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.col = v.col.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.col = SRGBToLinear(o.col);
                #endif
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                if (_Kind > 1.5) return half4(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb,1);
                half3 n = normalize(i.n);
                half3 base = _Kind < 0.5 ? i.col : _Tint.rgb;
                half3 view = half3(0,.454,-.891);
                half3 sun = normalize(half3(-.52,.8,-.31));
                half diffuse = saturate(.4 + dot(n,sun)*.61);
                half edge = pow(1-saturate(dot(n,view)),3);
                half3 light = lerp(half3(.58,.46,.42),half3(1.19,1.12,1.03),diffuse);
                half glint = pow(saturate(dot(n,normalize(view+sun))),16);
                half3 result = base * light + half3(1,.84,.61)*(.045*glint + edge*max(0,n.y)*.087);
                return half4(result,1);
            }
            ENDHLSL
        }
    }
}