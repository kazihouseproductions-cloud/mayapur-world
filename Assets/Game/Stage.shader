Shader "Mayapur/Stage"
{
    Properties
    {
        _Tint("Paint", Color) = (1,1,1,1)
        _Kind("0 model, 1 pigment, 2 scenery", Float) = 0
        _GroundLight("Late afternoon",2D)="black" {}
        _Woodland("Mayabon surface reference",2D)="white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_GroundLight);
        SAMPLER(sampler_GroundLight);
        TEXTURE2D(_Woodland);
        SAMPLER(sampler_Woodland);
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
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
            struct Varyings {float4 pos:SV_POSITION; half3 n:TEXCOORD0; half3 col:TEXCOORD1; float3 world:TEXCOORD2; float tag:TEXCOORD3;};
            Varyings Vert(Input v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.tag = round(v.col.a*255.0);
                o.col = v.col.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.col = SRGBToLinear(o.col);
                #endif
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 ray = -UNITY_MATRIX_V[2].xyz;
                half3 n = normalize(i.n);
                half3 base = abs(_Kind-1)<.3 ? _Tint.rgb : i.col;
                // Vertex alpha is a surface ID, never a visibility mask.
                // The same fixed UVs stay attached to the mesh as the player turns.
                float2 ground = float2(i.world.x+1470,-i.world.z+1580);
                if (_Kind > 1.5 && i.tag<5.5)
                {
                    float2 source;
                    if(i.tag<1.5)
                    {
                        source=float2(836,470.5)+float2(ground.x+801,
                            (ground.y-824)*.45399-i.world.y*.89101)*1.33974;
                        source.y=abs(source.y);
                        source.y=min(source.y,148*saturate((source.x-594)/90)*saturate((1535-source.x)/114)+8);
                    }
                    else if(i.tag<2.5)
                    {
                        float vein=ground.x*.013+ground.y*.009+.14*sin(i.world.y*.036+ground.x*.006);
                        source=float2(1058+25*sin(vein*3.5),276+30*sin(i.world.y*.045));
                    }
                    else
                    {
                        source=float2(748+62*sin(ground.x*.014),898+32*sin(ground.y*.017));
                    }
                    half3 paint=SAMPLE_TEXTURE2D_LOD(_Woodland,sampler_Woodland,
                        float2(source.x/1672,1-source.y/941),0).rgb;
                    if(i.tag<1.5) base=lerp(base,paint,.94);
                    else if(i.tag<2.5) base=lerp(base,paint,.66);
                    else base=base*(.66+paint*half3(.8,.62,.95));
                }
                // Large soft pools of shadow, broken by little sunlit gaps below the canopy.
                if (_Kind>1.5 && i.world.y<6 && i.tag!=1)
                {
                    float2 a=(ground-float2(-765,661))/float2(846,510);
                    float forest=1-smoothstep(.77,1.27,dot(a,a));
                    float2 q=ground*.023;
                    float patches=sin(q.x+sin(q.y*1.7))+sin(q.y*1.27+sin(q.x*1.8))+.45*sin(q.x*3+q.y*2);
                    half3 dapple=lerp(half3(.6,.67,.76),half3(1.22,1.09,.92),smoothstep(-.12,.83,patches));
                    base*=lerp(half3(1,1,1),dapple,forest*.7);
                }
                half3 v = -ray;
                half3 sun = normalize(half3(-.52,.85,-.39));
                half shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                half diffuse = smoothstep(-.72,1.06,dot(n,sun));
                half edge = pow(1-saturate(dot(n,v)),3);
                half sky=saturate(.48+.52*n.y);
                half3 bounce=lerp(half3(.49,.33,.29),half3(.65,.68,.82),sky);
                half3 light = lerp(bounce,half3(1.23,1.14,.99),diffuse);
                half glint = pow(saturate(dot(n,normalize(v+sun))),21);
                half3 result = base * light + half3(1,.87,.63)*(.055*glint + edge*max(0,n.y)*.12);
                if(_Kind>1.5 && i.world.y<=5.25 && n.y>.6)
                {
                    float2 uv=float2(i.world.x+5000,1800-i.world.z)*.0001;
                    half shadePool=SAMPLE_TEXTURE2D(_GroundLight,sampler_GroundLight,uv).r;
                    result*=1-shadePool*half3(.47,.46,.40);
                    shade=lerp(shade,1,.69);
                }
                result *= lerp(half3(.69,.66,.72),half3(1,1,1),shade);
                if(i.tag<1.5 && _Kind>1.5) result=lerp(base,result,.55);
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
