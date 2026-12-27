Shader "Larpilla/Water"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Ripple Noise (normal xy, foam)", 2D) = "grey" {}
        _Shallow ("Shallow", Color) = (0.20, 0.42, 0.42, 1)
        _Deep ("Deep", Color) = (0.03, 0.10, 0.13, 1)
        _FoamColor ("Foam", Color) = (0.85, 0.93, 0.95, 1)
        _Flow ("Flow (xy speed, z scale, w ripple)", Vector) = (0, 0.12, 0.35, 0.35)
        _Foam ("Foam Amount", Range(0, 1)) = 0.25
        _Alpha ("Opacity", Range(0, 1)) = 0.82
        _Room ("Mirrors The Reflection Probe (indoors) Instead Of Only The Sky", Range(0, 1)) = 1
        _Open ("How Much Of The Sky Is Above It", Range(0, 1)) = 1
        [Toggle(LARP_FALL)] _Fall ("Waterfall", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Blend SrcAlpha OneMinusSrcAlpha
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
            #pragma shader_feature_local LARP_FALL
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _FoamColor; float4 _Flow; float _Foam, _Alpha, _Room, _Open, _Fall;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; o.color = v.color; return o;
            }
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), light = max(_LarpFog.rgb, 0.12) * 1.6;
                float2 uv = i.uv * _Flow.z;
            #if defined(LARP_FALL)
                float t = _Time.y;
                half a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 1.3, i.uv.y * 0.22 + t * 0.85)).b, b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 2.9 + 0.4, i.uv.y * 0.35 + t * 1.25)).b;
                half streak = saturate(a * 0.7 + b * 0.6 - 0.18), edge = saturate(min(i.color.r, 1 - i.color.r) * 7);
                half3 colour = lerp(_Shallow.rgb, _FoamColor.rgb, streak) * light * 1.5;
                half alpha = saturate(streak * 1.25 + 0.12) * edge * _Alpha;
                return half4(LarpFilm(LarpHaze(colour, i.positionWS)), alpha);
            #else
                half3 r1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv + _Flow.xy * _Time.y).rgb, r2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv * 1.73 + float2(0.3, 0.1) - _Flow.yx * _Time.y * 0.6).rgb;
                half2 w = (r1.rg + r2.rg - 1) * _Flow.w;
                half3 n = normalize(half3(w.x, 1, w.y)) * (front ? 1 : -1);
                half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, view)), 5);
                half3 r = reflect(-view, n);
                half3 sky = lerp(_LarpSkyLow.rgb, _LarpSkyTop.rgb, saturate(r.y * 1.6)) * _Open, room = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, r, 1), unity_SpecCube0_HDR) * _Room;
                half depth = i.color.g; // 0 at the bank, 1 mid-channel
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, depth) * light;
                half foam = smoothstep(1 - _Foam, 1.05 - _Foam * 0.6, (r1.b + r2.b) * 0.5 + (1 - depth) * 0.42);
                half sparkle = pow(saturate(dot(r, _LarpSun.xyz)), 220) * 3 * _Open;
                half3 colour = lerp(body, max(sky, room), fresnel) + _LarpFogSun.rgb * sparkle;
                colour = lerp(colour, _FoamColor.rgb * light * 1.4, foam * 0.8);
                half alpha = saturate(lerp(_Alpha * 0.72, _Alpha, depth) + fresnel + foam * 0.4);
                return half4(LarpFilm(LarpHaze(colour, i.positionWS)), alpha);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
