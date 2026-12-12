Shader "TWITexe/CRT Phosphor"
{
    Properties
    {
        _BaseMap ("Signal", 2D) = "black" {}
        _BaseColor ("Signal strength", Color) = (0,0,0,1)
        _HaloColor ("Phosphor halo", Color) = (0.50,0.28,0.68,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HaloColor;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                // Keep the picture on the glass; the extra margin carries only its scattered light.
                position.xy *= 1.24;
                o.position = TransformObjectToHClip(position);
                o.uv = (uv - 0.5) * 1.24 + 0.5;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 edge = abs(i.uv - 0.5) - 0.49;
                float distance = length(max(edge, 0)) + min(max(edge.x,edge.y), 0) - 0.01;
                float aa = max(fwidth(distance), 0.0001);
                half face = 1 - smoothstep(-aa, aa, distance);
                half halo = exp2(-max(distance, 0) * 60) * (1 - smoothstep(.08, .11, distance));
                half3 signal = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(i.uv)).rgb;
                return half4((signal * face + _HaloColor.rgb * halo * (1 - face) * .48) * _BaseColor.rgb, face);
            }
            ENDHLSL
        }
    }
}
