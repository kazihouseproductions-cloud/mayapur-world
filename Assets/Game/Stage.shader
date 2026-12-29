Shader "Mayapur/Stage"
{
    Properties
    {
        _Tint("Paint", Color) = (1,1,1,1)
        _Kind("0 model, 1 pigment, 2 scenery", Float) = 0
        _Visitor("Cutaway centre",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float4 _Visitor;
            float _Kind;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input {float4 pos:POSITION; half3 normal:NORMAL; half4 col:COLOR;};
            struct Varyings {float4 pos:SV_POSITION; half3 n:TEXCOORD0; half3 col:TEXCOORD1; float3 world:TEXCOORD2;};
            Varyings Vert(Input v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.col = v.col.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.col = SRGBToLinear(o.col);
                #endif
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 ray = -UNITY_MATRIX_V[2].xyz;
                if (_Kind > 1.5 && i.world.y>8)
                {
                    float3 delta = i.world-_Visitor.xyz;
                    float distanceInFront = -dot(delta,ray);
                    if(distanceInFront>23)
                    {
                        // Open the line of sight only where foreground foliage or a roof obscures the player.
                        float radius=length(delta+distanceInFront*ray);
                        float feather=frac(dot(floor(i.pos.xy),float2(.75487766,.56984029)));
                        clip(radius-54-feather*22);
                    }
                }
                half3 n = normalize(i.n);
                half3 base = abs(_Kind-1)<.3 ? _Tint.rgb : i.col;
                half3 v = -ray;
                half3 sun = normalize(half3(-.52,.85,-.39));
                half shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                half diffuse = saturate(.4 + dot(n,sun)*.61);
                half edge = pow(1-saturate(dot(n,v)),3);
                half3 light = lerp(half3(.63,.49,.44),half3(1.22,1.15,1.04),diffuse);
                half glint = pow(saturate(dot(n,normalize(v+sun))),16);
                half3 result = base * light + half3(1,.84,.61)*(.042*glint + edge*max(0,n.y)*.087);
                result *= lerp(half3(.67,.66,.73),half3(1,1,1),shade);
                return half4(result,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment FragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Cast(float4 pos:POSITION,float3 normal:NORMAL):SV_POSITION
            {
                float3 p=TransformObjectToWorld(pos.xyz);
                float3 n=TransformObjectToWorldNormal(normal);
                return TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
            }
            half4 FragShadow():SV_Target {return 0;}
            ENDHLSL
        }
    }
}
