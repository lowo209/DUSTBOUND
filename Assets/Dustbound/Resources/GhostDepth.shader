Shader "Dustbound/Ghost Depth"
{
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-110" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Name "Front surface"
            Tags { "LightMode"="UniversalForward" }
            ColorMask 0 Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 p:POSITION):SV_POSITION {
                float3 w=TransformObjectToWorld(p);
                return TransformWorldToHClip(w);
            }
            half4 Frag():SV_Target {return 0;}
            ENDHLSL
        }
    }
}
