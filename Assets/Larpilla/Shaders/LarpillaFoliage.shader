Shader "Larpilla/Foliage"
{
    // Leaves and grass as real geometry with light baked into the vertices. No alpha test, so tiled GPUs stay fast.
    Properties
    {
        _Wind ("Wind Strength", Range(0, 1)) = 0.35
        _WindSpeed ("Wind Speed", Float) = 1.1
        _Glow ("Light Through Leaves", Range(0, 1)) = 0.45
        [HDR] _Fire ("Animated Light Colour", Color) = (1, 0.6, 0.25, 1)
        _Pulse ("Animated Light Strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off
        Pass
        {
            Name "Foliage"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "LarpillaCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Fire; float _Wind, _WindSpeed, _Glow, _Pulse;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 data : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half3 colour : COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _WindSpeed, phase = v.data.x * 6.2832;
                float gust = sin(t * 0.55 + p.x * 0.09 + p.z * 0.07) * 0.5 + 0.5;
                float flutter = sin(t * 5.3 + phase) * 0.35 + sin(t * 2.1 + phase * 2 + p.y) * 0.65;
                p += float3(0.6, -0.18, 0.4) * (v.color.a * _Wind * (0.35 + gust) * flutter * 0.5);
                p.xz += float2(0.7, 0.45) * (v.color.a * _Wind * gust * 0.35);
                half3 c = LarpDecode(v.color.rgb, 4);
                c *= _LarpDay.rgb + _Fire.rgb * (v.data.y * _Pulse);
                float3 view = p - GetCameraPositionWS();
                half back = saturate(dot(normalize(view), _LarpSun.xyz));
                c *= 1 + _Glow * back * back * _LarpDay.r;
                o.colour = LarpHaze(c, p); // hazed per vertex: leaves are small
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(LarpFilm(i.colour), 1); }
            ENDHLSL
        }
    }
    FallBack Off
}
