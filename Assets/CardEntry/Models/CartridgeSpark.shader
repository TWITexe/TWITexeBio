Shader "TWITexe/Cartridge Spark"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color;
                o.uv = 2 * v.uv - 1;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half core = saturate(1 - dot(i.uv, i.uv));
                return half4(3 * i.color.rgb * i.color.a * core * core * core, 0);
            }
            ENDHLSL
        }
    }
}
