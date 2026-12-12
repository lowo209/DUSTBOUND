Shader "Dustbound/Daylight"
{
    Properties { _Grain("Clouds",2D)="gray"{} }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            float4 _DBZenith, _DBFog, _DBSun, _DBDir;
            float _DBCloud;
            struct V {float4 p:SV_POSITION; float3 v:TEXCOORD0;};
            V Vert(float4 p:POSITION) {
                V o;o.p=TransformObjectToHClip(p.xyz);o.v=p.xyz;return o;
            }
            half4 Frag(V i):SV_Target {
                float3 dir=normalize(i.v);
                float sun=saturate(dot(dir,_DBDir.xyz));
                float h=saturate(dir.y);
                half3 col=lerp(_DBFog.rgb,_DBZenith.rgb,pow(saturate(h*2.35),.52));
                col=lerp(col,_DBSun.rgb,.44*pow(sun,6));
                col+=_DBSun.rgb*(pow(sun,174)*.46+smoothstep(.9987,.99895,sun)*2.8)*(1-_DBCloud);
                float2 uv=dir.xz/max(.055,dir.y+.08)*float2(.062,.13)+_Time.y*float2(.00068,.0002);
                float noise=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv).b*.62+
                    SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*2.9).b*.25+
                    SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*6.4).b*.13;
                float mist=smoothstep(.555,.594,noise+_DBCloud*.155);
                float bottom=smoothstep(.563,.65,noise);
                half3 cloud=lerp(_DBFog.rgb*.86,_DBSun.rgb*1.22,bottom);
                return half4(lerp(col,cloud,mist*smoothstep(.018,.19,h)*.88),1);
            }
            ENDHLSL
        }
    }
}
