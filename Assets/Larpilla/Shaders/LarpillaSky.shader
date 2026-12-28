Shader "Larpilla/Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.2, 0.4, 0.56, 1)
        _Low ("Horizon", Color) = (0.91, 0.71, 0.55, 1)
        _Strength ("Strength", Float) = 1
        _Cloud ("Cloud Colour", Color) = (1, 0.8, 0.66, 1)
        _CloudAmount ("Cloud Amount", Range(0, 1)) = 0.35
        _Stars ("Stars", Range(0, 1)) = 0
        _Floor ("Below The Horizon (alpha: how much)", Color) = (0, 0, 0, 0)
        [NoScaleOffset] _Noise ("Noise", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Low, _Cloud, _Floor; float _Strength, _CloudAmount, _Stars;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.dir = v.positionOS.xyz; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                half h = saturate((d.y + 0.15) / 1.15), g = smoothstep(0.12, 0.72, h);
                half3 c = lerp(_Low.rgb, _Top.rgb, g) * _Strength;
                half sun = saturate(dot(d, _LarpSun.xyz));
                c += _LarpFogSun.rgb * (pow(sun, 6) * 0.35 + pow(sun, 700) * 6) * _LarpFogSun.a;
                float2 uv = d.xz / max(d.y + 0.22, 0.05) * 0.10;
                half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv + _Time.y * 0.0012).b * 0.6 + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv * 2.7 - _Time.y * 0.002).b * 0.4;
                half cover = smoothstep(1 - _CloudAmount, 1.25 - _CloudAmount * 0.6, n + 0.18) * saturate(d.y * 5);
                c = lerp(c, _Cloud.rgb * _Strength * (0.75 + 0.5 * sun), cover * 0.7);
                if (_Stars > 0.01)
                {   // one star somewhere in every tenth cell: round, some big, some small, each twinkling in its own time
                    float3 p = d * 62, cell = floor(p), r = frac(sin(float3(dot(cell, float3(12.99, 78.23, 37.72)), dot(cell, float3(39.35, 11.14, 83.16)), dot(cell, float3(73.16, 52.24, 9.15)))) * 43758.55);
                    float far = length(p - cell - 0.25 - r * 0.5); half star = step(0.88, frac(r.x * 57.3 + r.y)) * smoothstep(0.17, 0.02, far) * (0.7 + 0.3 * sin(_Time.y * (0.8 + r.z * 2.4) + r.x * 6.283));
                    c += _Stars * star * 1.25 * lerp(half3(1, 0.86, 0.68), half3(0.74, 0.86, 1), r.z) * saturate(d.y * 3) * (1 - cover);
                }
                // Meet the haze at the horizon, so distant geometry never shows an edge against the sky.
                half glow = saturate(dot(d, _LarpSun.xyz) * 1.111 - 0.111);
                half3 haze = lerp(_LarpFog.rgb, _LarpFogSun.rgb, glow * glow * glow * _LarpFogSun.a);
                c = lerp(haze, c, saturate(d.y * 4 + 0.15));
                c = lerp(c, _Floor.rgb * _LarpDay.rgb, _Floor.a * smoothstep(-0.015, -0.10, d.y)); // what shows through the sea where the sea bed ends
                return half4(LarpFilm(c), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
