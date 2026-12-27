Shader "Larpilla/Prop"
{
    // Anything that moves or is carried: cosmetics, balls, keys, shutters, foam swords. Lit from the light volume.
    Properties
    {
        [NoScaleOffset] _MainTex ("Palette or Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HDR] _Emission ("Emission (vertex alpha masks it)", Color) = (0, 0, 0, 1)
        _Gloss ("Gloss", Range(0, 1)) = 0.35
        _HideHead ("Hide From Own Camera", Float) = 0
        _Bend ("Bend At The Tip (xy), Length (z)", Vector) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]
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
                half4 _Color, _Emission; float4 _Bend; float _Gloss, _HideHead, _Cull;
                half4 _Ambient[6];
            CBUFFER_END
            float _LarpFirstPerson;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            // A rod that bends: nothing at the handle, everything at the tip. RodView does the same sum on the CPU.
            float3 Bent(float3 p) { if (_Bend.z > 0) { float t = saturate((p.z - 0.1) / (_Bend.z - 0.1)); p.xy += _Bend.xy * t * t; p.z -= dot(_Bend.xy, _Bend.xy) * t * t * t * 0.6 / _Bend.z; } return p; }
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(Bent(v.positionOS.xyz)); o.positionCS = TransformWorldToHClip(o.positionWS);
                if (_HideHead * _LarpFirstPerson > 0.5) o.positionCS = float4(0, 0, -2, 1);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; o.color = half4(LarpDecode(v.color.rgb, 2), v.color.a); return o;
            }
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * i.color.rgb * _Color.rgb;
                half3 n = normalize(i.normalWS) * (front ? 1 : -1), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 colour = albedo * LarpAmbientCube(_Ambient, n);
                half gloss = _Gloss, rim = pow(1 - saturate(dot(n, view)), 4);
                half3 h = normalize(view + half3(0.2, 1, 0.1));
                colour += LarpAmbientCube(_Ambient, reflect(-view, n)) * (gloss * (0.04 + rim * 0.5)) + LarpAmbientCube(_Ambient, half3(0, 1, 0)) * pow(saturate(dot(n, h)), 6 + gloss * gloss * 180) * gloss * gloss;
                colour += _Emission.rgb * (1 - i.color.a) * albedo;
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
