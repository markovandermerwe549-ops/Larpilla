Shader "Larpilla/Particle"
{
    // Snow, leaves, rain, confetti: premultiplied sprites that fade into the haze and never touch your eyes.
    Properties
    {
        [NoScaleOffset] _MainTex ("Sheet (premultiplied)", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _FadeNear ("Fade Near", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off Cull Off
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
                half4 _Color; float _FadeNear;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv;
                half near = saturate((distance(o.positionWS, GetCameraPositionWS()) - _FadeNear) / max(_FadeNear, 0.01)); o.color = half4(v.color.rgb * _Color.rgb, v.color.a * _Color.a * near); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); half a = c.a * i.color.a;
                half3 lit = LarpFilm(LarpHaze(c.rgb / max(c.a, 0.02) * i.color.rgb, i.positionWS));
                return half4(lit * a, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
