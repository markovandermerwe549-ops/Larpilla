Shader "Larpilla/Lava"
{
    // Crusted lava in world space: dark plates drift over a bright seam pattern. One texture, no lights.
    Properties
    {
        [NoScaleOffset] _Noise ("Noise (RG normal, B cells)", 2D) = "gray" {}
        [HDR] _Hot ("Seam", Color) = (5, 1.5, 0.15, 1)
        _Crust ("Crust", Color) = (0.055, 0.018, 0.012, 1)
        _Scale ("Tiles per metre", Float) = 0.16
        _Speed ("Drift", Float) = 0.02
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot, _Crust; float _Scale, _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.positionWS.xz * _Scale; float t = _Time.y * _Speed;
                half3 a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv * 0.45 + float2(t, -t * 0.6)).rgb;
                half3 b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv + (a.rg - 0.5) * 0.35 - t).rgb;
                half seam = smoothstep(0.42, 0.62, b.b * 0.65 + a.b * 0.35);           // plates open where both agree
                half breathe = 0.75 + 0.25 * sin(_Time.y * 1.3 + a.r * 9);
                half3 colour = lerp(_Crust.rgb * (0.6 + b.r * 0.8), _Hot.rgb * breathe, seam * seam);
                return LarpFinish(colour, i.positionWS);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
