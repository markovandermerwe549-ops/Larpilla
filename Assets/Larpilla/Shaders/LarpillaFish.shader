Shader "Larpilla/Fish"
{
    // Every fish in the game: one atlas, one material. The body moves here, in the vertex shader, so a whole school costs no bones.
    Properties
    {
        [NoScaleOffset] _MainTex ("Fish Atlas", 2D) = "grey" {}
        [NoScaleOffset] _GlowTex ("Glow Atlas", 2D) = "black" {}
        _Gloss ("Wetness", Range(0, 1)) = 0.6
        _GlowGain ("Glow", Float) = 2.6
        _Body ("Nose, 1 / Length, Dark, Style", Vector) = (0.5, 1, 0, 0)
        _Swim ("Amplitude, Waves, Beat, Beats Per Second", Vector) = (0.05, 1, 0, 1.6)
        _Flop ("Bend To One Side", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "LarpillaCommon.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_GlowTex); SAMPLER(sampler_GlowTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _Body, _Swim; float _Gloss, _GlowGain, _Flop;
            half4 _Ambient[6];
        CBUFFER_END

        // Colour channels of a fish: r how soft a fin is, g how much a side fin flaps, b painted shade, a 1 where it does not glow by itself.
        void Move(inout float3 p, inout float3 n, half4 c)
        {
            float t = saturate((_Body.x - p.z) * _Body.y), beat = (_Swim.z + _Swim.w * _Time.y) * 6.2832, a = _Swim.x, style = _Body.w;
            if (style < 0.5 || style > 4.5)
            {   // a wave runs from the nose, which hardly moves, to the tail, which does the work. Whales wave up and down.
                float ease = 0.10 + 0.90 * t * t, at = beat - _Swim.y * 6.2832 * t, off = a * (ease * sin(at) + 0.40 * c.r * sin(at - 1.2));
                float slope = a * (1.8 * t * sin(at) - ease * _Swim.y * 6.2832 * cos(at)) * -_Body.y;
                if (style < 0.5) { p.x += off; n.z -= n.x * slope; } else { p.y += off; n.z -= n.y * slope; }
            }
            else if (style < 1.5) { float w = abs(p.x), at = beat - w * 5.0 - t * 2.0; p.y += a * pow(w * 2, 1.4) * sin(at) + a * 0.10 * sin(beat + 1); n.x -= n.y * sign(p.x) * a * 2.4 * cos(at) * w; }
            else if (style < 2.5) { float k = sin(beat + p.y * 5.0); p.xz *= 1 + a * k * (0.5 + c.r); p.y += a * 0.4 * sin(beat - 0.8); }
            else if (style > 3.5) { p.x += a * 0.5 * sin(beat * 0.4 + p.y * 4) + a * c.r * sin(beat * 2 - p.y * 30); p.y += a * 0.4 * sin(beat * 0.5); }
            p.y += c.g * a * 0.9 * sin(beat * 0.55) * saturate(abs(p.x) * 6);
            float u = t - 0.45; p.x += _Flop * u * u * 1.1; n.z += n.x * _Flop * u * 2.2 * _Body.y;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half2 shade : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.positionOS.xyz, n = v.normalOS; Move(p, n, v.color);
                o.positionWS = TransformObjectToWorld(p); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(n); o.uv = v.uv; o.shade = half2(v.color.b, 1 - v.color.a); return o;
            }
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb; half glow = max(SAMPLE_TEXTURE2D(_GlowTex, sampler_GlowTex, i.uv).r, i.shade.y);
                half3 n = normalize(i.normalWS) * (front ? 1 : -1), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 light = LarpAmbientCube(_Ambient, n), colour = albedo * light * i.shade.x;
                half rim = pow(1 - saturate(dot(n, view)), 4); half3 h = normalize(view + half3(0.2, 1, 0.1));
                colour += LarpAmbientCube(_Ambient, reflect(-view, n)) * (_Gloss * (0.05 + rim * 0.45)) + LarpAmbientCube(_Ambient, half3(0, 1, 0)) * (pow(saturate(dot(n, h)), 70) * _Gloss * 0.9);
                colour = lerp(colour + albedo * (glow * _GlowGain), half3(0.004, 0.012, 0.018), _Body.z);
                return LarpFinish(colour, i.positionWS);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex castVert
            #pragma fragment castFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 castVert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v); float3 q = v.p.xyz, n = v.n; Move(q, n, v.c);
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(q), TransformObjectToWorldNormal(n), _LightDirection));
            #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
            #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return p;
            }
            half4 castFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
