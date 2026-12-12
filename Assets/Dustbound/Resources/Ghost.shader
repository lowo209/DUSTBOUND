Shader "Dustbound/Personal Best"
{
    Properties { _Visibility("Visibility",Range(0,1))=.5 }
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZTest Equal ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            Name "Pace car"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct F {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 v:TEXCOORD1;half2 shade:TEXCOORD2;};
            CBUFFER_START(UnityPerMaterial)
                float _Visibility;
            CBUFFER_END
            F Vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR,float4 uv:TEXCOORD0) {
                F o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);o.n=TransformObjectToWorldNormal(n);
                o.v=_WorldSpaceCameraPos-w;o.shade=half2(dot(c.rgb,half3(.24,.59,.17)),uv.z);return o;
            }
            half4 Frag(F f):SV_Target {
                // The companion depth renderer keeps the interior and far side out
                // of the blend. Body panels follow the colour of the saved vehicle.
                float face=abs(dot(normalize(f.n),normalize(f.v)));
                float edge=pow(1-face,2);
                float lum=smoothstep(.103,.75,f.shade.x)+max(0,f.n.y)*.25;
                if(abs(f.shade.y-5)<.2)lum=.049;
                if(f.shade.y>5.5)lum=1.28;
                float3 tone=lerp(float3(.008,.066,.094),float3(.28,.99,.77),lum);
                return float4(tone+float3(.3,.36,.41)*edge,_Visibility);
            }
            ENDHLSL
        }
    }
}
