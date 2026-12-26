Shader "Larpilla/Eye"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Eye (A = iris)", 2D) = "white" {}
        _IrisColor ("Iris Tint", Color) = (1, 1, 1, 1)
        _Shine ("Reflection", Range(0, 2)) = 1
        _HideHead ("Hide From Own Camera", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _IrisColor; float _Shine, _HideHead;
                half4 _Ambient[6];
            CBUFFER_END
            float _LarpFirstPerson;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                if (_HideHead * _LarpFirstPerson > 0.5) o.positionCS = float4(0, 0, -2, 1);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half3 n = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS), r = reflect(-view, n);
                half3 colour = a.rgb * lerp(half3(1, 1, 1), _IrisColor.rgb, a.a) * (LarpAmbientCube(_Ambient, n) * 1.15 + 0.02);
                // Big wet eyes carry the character: a horizon line, a window highlight and a small kicker.
                half f = 0.05 + 0.6 * pow(1 - saturate(dot(n, view)), 4);
                half3 room = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, r, 1), unity_SpecCube0_HDR);
                half3 sky = LarpAmbientCube(_Ambient, r);
                half window = smoothstep(0.955, 0.972, dot(r, normalize(half3(0.35, 0.85, 0.30)))) + 0.45 * smoothstep(0.985, 0.992, dot(r, normalize(half3(-0.45, 0.35, 0.55))));
                colour += (room + sky * 0.6) * f * _Shine + LarpAmbientCube(_Ambient, half3(0, 1, 0)) * window * 1.6 * _Shine;
                return LarpFinish(colour, i.positionWS);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
