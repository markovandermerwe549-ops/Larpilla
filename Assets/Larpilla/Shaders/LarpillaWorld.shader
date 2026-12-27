Shader "Larpilla/World"
{
    // Static map geometry. One material draws a whole map: texture layer, tint and glow live in the vertices.
    Properties
    {
        [NoScaleOffset] _Albedo ("Albedo Array", 2DArray) = "" {}
        [NoScaleOffset] _Surface ("Surface Array (normal xy, roughness, height)", 2DArray) = "" {}
        [NoScaleOffset] _LightA ("Baked Light", 2D) = "black" {}
        [NoScaleOffset] _LightB ("Baked Light, animated group", 2D) = "black" {}
        _LightRange ("Light Range", Float) = 6
        _Pulse ("Animated Light Strength", Range(0, 2)) = 1
        _Detail ("Normal Detail", Range(0, 1.5)) = 1
        _Sheen ("Wet Sheen", Range(0, 2)) = 1
        _RowFlip ("Array Rows Start At The Bottom", Float) = 0
        _Joins ("Meshes Say Where Ground Materials Meet", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "LarpillaCommon.hlsl"
        TEXTURE2D_ARRAY(_Albedo); SAMPLER(sampler_Albedo);
        TEXTURE2D_ARRAY(_Surface); SAMPLER(sampler_Surface);
        TEXTURE2D(_LightA); SAMPLER(sampler_LightA);
        TEXTURE2D(_LightB); SAMPLER(sampler_LightB);
        CBUFFER_START(UnityPerMaterial)
            float _LightRange, _Pulse, _Detail, _Sheen, _RowFlip, _Joins;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "World"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LARP_LOW
            #pragma multi_compile_fragment _ LARP_SHADOWS // a word of our own: the build throws out the version without Unity's

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT;
                half4 color : COLOR; float2 uv : TEXCOORD0; float2 light : TEXCOORD1; float2 layer : TEXCOORD2;
                float2 second : TEXCOORD3; float2 blend : TEXCOORD4; // where two ground materials meet: the other one's UVs, layer and weight
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2; half4 tangentWS : TEXCOORD3; half4 tint : COLOR;
                nointerpolation float2 layers : TEXCOORD4; float3 second : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Sheets are four wide and five high. Which row an importer calls the first is measured when the project is built.
            float Slice(float n) { return _RowFlip > 0.5 ? n + (4 - 2 * floor((n + 0.5) / 4)) * 4 : n; }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = float4(v.uv, v.light);
                o.layers = float2(Slice(v.layer.x), Slice(v.blend.x)); o.second = float3(v.second, v.blend.y * _Joins); // a channel the mesh does not have reads as one it does, not as zero
                o.tint = half4(LarpDecode(v.color.rgb, 2), v.layer.y * lerp(1, _Pulse, v.color.a));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 layers = floor(i.layers + 0.5), dx = ddx(i.second.xy), dy = ddy(i.second.xy);
                half3 albedo = SAMPLE_TEXTURE2D_ARRAY(_Albedo, sampler_Albedo, i.uv.xy, layers.x).rgb;
                half mix = 0;
                UNITY_BRANCH if (i.second.z > 0.004)
                {   // brighter grains win near the middle of a join, so snow settles into cracks instead of cross-fading
                    half3 other = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Albedo, sampler_Albedo, i.second.xy, layers.y, dx, dy).rgb;
                    half w = i.second.z, lift = clamp(dot(other - albedo, half3(0.5, 0.5, 0.5)), -0.35, 0.35);
                    mix = smoothstep(0.15, 0.85, w + lift * 4 * w * (1 - w));
                    albedo = lerp(albedo, other, mix);
                }
                albedo *= i.tint.rgb;
                half3 light = LarpDecode(SAMPLE_TEXTURE2D(_LightA, sampler_LightA, i.uv.zw).rgb, _LightRange) * _LarpDay.rgb;
                light += LarpDecode(SAMPLE_TEXTURE2D(_LightB, sampler_LightB, i.uv.zw).rgb, _LightRange) * _Pulse;
                half3 colour;
            #if defined(LARP_LOW)
                colour = albedo * (light + i.tint.a);
            #else
                half3 s = SAMPLE_TEXTURE2D_ARRAY(_Surface, sampler_Surface, i.uv.xy, layers.x).rgb;
                UNITY_BRANCH if (mix > 0.5) s = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, i.second.xy, layers.y, dx, dy).rgb;
                half3 n0 = normalize(i.normalWS), t = normalize(i.tangentWS.xyz), b = cross(n0, t) * i.tangentWS.w;
                half3 n = LarpUnpackNormal(s.rg, t, b, n0, _Detail);
                // Nearly every light in these maps hangs overhead, so relief is shaded as if lit from above.
                half3 key = normalize(half3(0.22, 1, 0.16) + n0 * 0.45);
                half relief = (dot(n, key) * 0.5 + 0.5) / (dot(n0, key) * 0.5 + 0.5);
                light *= relief * relief * LarpShadow(i.positionWS);
                colour = albedo * (light + i.tint.a);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half gloss = 1 - s.b, facing = 1 - saturate(dot(n, view));
                half fresnel = 0.04 + 0.96 * facing * facing * facing * facing;
                half3 mirror = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, reflect(-view, n), s.b * 6), unity_SpecCube0_HDR);
                colour += (mirror + light * 0.35) * (fresnel * gloss * gloss * _Sheen) * saturate(dot(light, half3(0.6, 0.6, 0.6)) + 0.1);
            #endif
                return LarpFinish(colour, i.positionWS);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V depthVert(A v) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(v.p.xyz); return o; }
            half4 depthFrag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return i.p.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
