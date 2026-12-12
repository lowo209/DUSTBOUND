Shader "Dustbound/Spray"
{
    Properties { _MainTex("Shape",2D)="white"{} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct F { float4 p:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            F Vert(V v) {
                F o;o.p=TransformObjectToHClip(v.p.xyz);o.c=v.c;o.uv=v.uv;
                return o;
            }
            half4 Frag(F i):SV_Target {return i.c*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);}
            ENDHLSL
        }
    }
}
