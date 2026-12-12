Shader "TWITexe/Cartridge Halo"
{
    Properties
    {
        [HDR] _Tint ("Emission colour", Color) = (0.25, 1, 0.78, 1)
        _Intensity ("Glow intensity", Range(0,12)) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Emissive silhouette"
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Intensity;
            CBUFFER_END
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }
            half4 Frag() : SV_Target { return half4(_Tint.rgb * _Intensity, 1); }
            ENDHLSL
        }
    }
}
