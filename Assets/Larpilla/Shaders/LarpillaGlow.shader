Shader "Larpilla/Glow"
{
    // Additive cards: sun shafts, lantern halos, fireflies, sparkles, cosmetic trails. Fades near the camera to limit overdraw.
    Properties
    {
        [NoScaleOffset] _MainTex ("Mask", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (1, 0.7, 0.4, 1)
        _FadeNear ("Fade Near", Float) = 0.6
        _FadeFar ("Fade Far", Float) = 60
        _Flicker ("Flicker", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One One
        ZWrite Off
        Cull Off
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
                half4 _Color; float _FadeNear, _FadeFar, _Flicker;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(p); o.uv = v.uv;
                float d = distance(p, GetCameraPositionWS()); half fade = saturate((d - _FadeNear) / max(_FadeNear * 2, 0.01)) * saturate(2 - d / _FadeFar * 2);
                half f = 1 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 9 + p.x * 7) * sin(_Time.y * 23 + p.z * 5));
                o.color = half4(v.color.rgb * v.color.a * _Color.rgb * (fade * f), 1); return o;
            }
            half4 frag(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * i.color.rgb, 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
