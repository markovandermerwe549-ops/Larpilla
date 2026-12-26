Shader "Hidden/Larpilla/Nv12"
{
    // Rearranges a picture into the layout video chips read: all the brightness first, then colour at half size.
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _Size;
            struct V { float4 p : SV_POSITION; };
            V vert(float4 p : POSITION) { V o; o.p = float4(p.xy * 2 - 1, 0.5, 1); return o; }
            float4 frag(V i) : SV_Target
            {
                // Rows count down from the top of the picture, whichever way up this graphics chip draws.
                float2 at = floor(i.p.xy); bool light = at.y < _Size.y; float2 uv = light ? float2((at.x + 0.5) / _Size.x, 1 - (at.y + 0.5) / _Size.y) : float2((floor(at.x * 0.5) * 2 + 1) / _Size.x, 1 - ((at.y - _Size.y) * 2 + 1) / _Size.y);
                float3 c = LinearToSRGB(saturate(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb)); float y = dot(c, float3(0.2126, 0.7152, 0.0722));
                if (light) return (16 + 219 * y) / 255.0;
                return fmod(at.x, 2) < 0.5 ? (128 + 224 * (c.b - y) / 1.8556) / 255.0 : (128 + 224 * (c.r - y) / 1.5748) / 255.0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
