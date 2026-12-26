Shader "Larpilla/Screen"
{
    // Terminal glass and mirrors. A mirror takes one image per eye, so depth looks right in the headset.
    Properties
    {
        _MainTex ("Image", 2D) = "black" {}
        [NoScaleOffset] _RightTex ("Right Eye Image", 2D) = "black" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Scan ("Scanlines", Range(0, 1)) = 0
        _Curve ("Vignette", Range(0, 1)) = 0
        [Toggle(LARP_MIRROR)] _Mirror ("Mirror", Float) = 0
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
            #pragma shader_feature_local LARP_MIRROR
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_RightTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _Color; float _Scan, _Curve, _Mirror;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.screen = ComputeScreenPos(o.positionCS); return o; }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(LARP_MIRROR)
                float2 uv = i.uv; // the picture was taken through exactly this pane, see Mirror.cs
                half3 c;
                #if defined(USING_STEREO_MATRICES)
                    c = unity_StereoEyeIndex == 0 ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb : SAMPLE_TEXTURE2D(_RightTex, sampler_MainTex, uv).rgb;
                #else
                    c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                #endif
                return half4(c * _Color.rgb, 1);
            #else
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Color.rgb;
                float2 q = i.uv * 2 - 1;
                c *= 1 - _Scan * (0.5 + 0.5 * sin(i.uv.y * 700)) * 0.35;
                c = c * (1 - _Curve * dot(q * q, q * q) * 0.45) + half3(0.004, 0.014, 0.012) * _Scan * (1 + 0.4 * sin(i.uv.y * 6 - _Time.y * 2));
                return half4(c, 1);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
