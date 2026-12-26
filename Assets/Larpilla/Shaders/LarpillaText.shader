Shader "Larpilla/Text"
{
    // World-space signed-distance text for the terminal, name tags and every panel.
    Properties
    {
        [NoScaleOffset] _MainTex ("Distance Atlas", 2D) = "black" {}
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Softness ("Softness", Range(0, 0.2)) = 0.02
        _Outline ("Outline", Range(0, 0.4)) = 0
        _OutlineColor ("Outline Colour", Color) = (0, 0, 0, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest [_ZTest]
        Cull Off
        Offset -1, -1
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
                half4 _Color, _OutlineColor; float _Softness, _Outline, _ZTest;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; o.color = v.color * _Color; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                half w = max(fwidth(d) * 0.75, _Softness);
                half face = smoothstep(0.5 - w, 0.5 + w, d) * i.color.a, line_ = smoothstep(0.5 - _Outline - w, 0.5 - _Outline + w, d) * _OutlineColor.a * step(0.001, _Outline) * i.color.a;
                half4 c = half4(i.color.rgb * face, face);
                c += half4(_OutlineColor.rgb, 1) * (line_ * (1 - face));
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
