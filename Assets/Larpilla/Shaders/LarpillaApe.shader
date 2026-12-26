Shader "Larpilla/Ape"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Albedo (A = fur mask)", 2D) = "grey" {}
        [NoScaleOffset] _Surface ("Normal xy, roughness, fuzz", 2D) = "bump" {}
        _FurColor ("Fur Colour", Color) = (0.09, 0.65, 0.59, 1)
        _FurGain ("Fur Brightness", Float) = 2.6
        _Fuzz ("Fuzz", Range(0, 2)) = 1
        _HideHead ("Hide Head From Own Camera", Float) = 0
        _Collar ("Patch of plain fur: u, v, half size", Vector) = (0.438, 0.19, 0.062, 0)
        _State ("0 none, 1 infected, 2 frozen, 3 downed", Float) = 0
        _StateAmount ("State Amount", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Ape"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "LarpillaCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
            CBUFFER_START(UnityPerMaterial)
                half4 _FurColor; float4 _Collar; float _FurGain, _Fuzz, _HideHead, _State, _StateAmount;
                half4 _Ambient[6];
            CBUFFER_END
            float4 _LarpNeck, _LarpNeckRight, _LarpNeckFront; // where the wearer's hidden head is folded away to, and which way that faces
            float _LarpFirstPerson; // 1 while the wearer's own eyes are rendering, 0 for mirrors and spectators

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half4 tangentWS : TEXCOORD3; half fold : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                // The wearer's head is folded down into a collar. Shadows, mirrors and other players still get the whole ape.
                o.fold = _HideHead * _LarpFirstPerson * v.color.r > 0.5; if (o.fold > 0.5) o.positionWS = _LarpNeck.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = o.fold > 0.5 ? cross(_LarpNeckFront.xyz, _LarpNeckRight.xyz) : TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // The collar borrows a patch of plain fur, laid flat over the shoulders and mirrored where it runs out.
                float3 d = i.positionWS - _LarpNeck.xyz; float2 patch = abs(frac(float2(dot(d, _LarpNeckRight.xyz), dot(d, _LarpNeckFront.xyz)) / 0.66 + 0.25) * 2 - 1) * 2 - 1;
                float2 uv = i.fold > 0.001 ? _Collar.xy + patch * float2(_Collar.z, -_Collar.z) : i.uv;
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 s = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, uv);
                half3 n0 = normalize(i.normalWS), t = normalize(i.tangentWS.xyz);
                half3 n = LarpUnpackNormal(s.rg, t, cross(n0, t) * i.tangentWS.w, n0, 1);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = lerp(a.rgb, a.rgb * _FurColor.rgb * _FurGain, a.a);
                half3 glow = 0;

                half pattern = saturate(a.g * 2.2 - 0.25);
                half infected = saturate(1 - abs(_State - 1)) * _StateAmount, frozen = saturate(1 - abs(_State - 2)) * _StateAmount, downed = saturate(1 - abs(_State - 3)) * _StateAmount;
                half vein = saturate(sin(i.positionWS.y * 21 + a.g * 19 + _Time.y * 2.2) * 2 - 0.9);
                albedo = lerp(albedo, half3(0.30, 0.035, 0.02) * (0.5 + pattern), infected * a.a);
                glow += half3(1.6, 0.28, 0.05) * (infected * vein * pattern * a.a);
                albedo = lerp(albedo, half3(0.55, 0.80, 0.95) * (0.45 + 0.7 * pattern), frozen * 0.88);
                albedo = lerp(albedo, dot(albedo, half3(0.3, 0.6, 0.1)) * half3(0.8, 0.82, 0.9), downed * 0.8);

                half3 light = LarpAmbientCube(_Ambient, n);
                half3 over = LarpAmbientCube(_Ambient, normalize(n + view * 0.6));
                half rim = 1 - saturate(dot(n, view));
                half3 colour = albedo * light;
                colour += lerp(albedo, half3(0.6, 0.6, 0.6), 0.25) * over * (rim * rim * rim * s.a * _Fuzz * 1.3); // light caught in the fur's edge
                half gloss = 1 - s.b;
                half3 h = normalize(view + half3(0.2, 1, 0.1));
                half spec = pow(saturate(dot(n, h)), 8 + gloss * gloss * 160) * gloss * gloss * 1.6 + frozen * pow(rim, 3) * 0.9;
                colour += LarpAmbientCube(_Ambient, half3(0, 1, 0)) * spec + glow;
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 castVert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.p.xyz), TransformObjectToWorldNormal(v.n), _LightDirection));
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
