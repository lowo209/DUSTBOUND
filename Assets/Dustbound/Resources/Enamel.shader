Shader "Dustbound/Enamel"
{
    Properties {
        _Grain("Grain", 2D) = "gray" {}
        _Dust("Road dust", Range(0,1)) = 0
        _SoilLeft("Left deposits", Vector) = (0,0,0,0)
        _SoilRight("Right deposits", Vector) = (0,0,0,0)
        _Wheelbase("Axle separation", Float) = 2.45
        _Stop("Brake", Float) = 0
        _Polish("Polish", Float) = 1
        _Cull("Cull", Float) = 0
        _Cover("Chase camera clearance", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        float3 _DBCar, _DBRight, _DBForward;
        float3 Brush(float3 world,float4 tex) {
            if(tex.z==13) {
                float3 d=world-_DBCar;
                float2 local=float2(dot(d,_DBRight),dot(d,_DBForward));
                float wake=(1-smoothstep(.82,1.54,abs(local.x)))*
                    smoothstep(-5.3,-1.7,local.y)*(1-smoothstep(1.48,2.38,local.y))*
                    (1-smoothstep(.36,1.3,abs(d.y)))*tex.w;
                world+=wake*(_DBRight*sign(local.x)*.18-_DBForward*.23-float3(0,.27,0));
            }
            return world;
        }
        float3 WindPosition(float3 p, float4 tex, float time) {
            if(tex.z==15)return p+tex.xyw*sin(time*.216);
            if(tex.z>11.5)return p;
            if(tex.z>10.5) {
                float phase=tex.y*.4-tex.x*4.5;
                p.y+=tex.x*(.12*sin(5.3*time+phase)+.04*sin(8.7*time+phase*1.6));
                p.z+=tex.x*.18*sin(3.2*time+phase);
            } else if(tex.z>9.5) {
                float s,c;
                sincos(time*.93,s,c);
                p.xy=tex.xy+mul(float2x2(c,-s,s,c),p.xy-tex.xy);
            }
            return p;
        }
        ENDHLSL
        Pass {
            Name "Enamel"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ DUSTBOUND_RIVAL
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 position:POSITION; float3 normal:NORMAL; float4 tint:COLOR; float4 uv:TEXCOORD0; };
            struct F { float4 position:SV_POSITION; float3 n:TEXCOORD0; half4 c:COLOR; float4 uv:TEXCOORD1; float3 world:TEXCOORD2; float3 local:TEXCOORD3; };
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float _Dust, _Stop, _Polish, _Cull;
                float4 _SoilLeft, _SoilRight;
                float _Wheelbase, _Cover;
            CBUFFER_END
            float4 _DBFog, _DBZenith, _DBFill, _DBSun;
            float _DBRain, _DBReady;
            #include "../Art/RoadLayers.hlsl"
            #include "../Art/BodyDirt.hlsl"
            // Cross-fade only the outer rim of a cascade. The two samples must
            // both lie in valid split spheres (the last split fades to sunlight).
            half SunShadow(float3 world) {
                if (!MainLightShadowsAvailable()) return 1;
                float fade=GetMainLightShadowFade(world);
                if (fade>=1) return 1;
                if (!_MAIN_LIGHT_SHADOWS_CASCADE)
                    return lerp(SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(world),false),1,fade);

                float3 d0=world-_CascadeShadowSplitSpheres0.xyz;
                float3 d1=world-_CascadeShadowSplitSpheres1.xyz;
                float3 d2=world-_CascadeShadowSplitSpheres2.xyz;
                float3 d3=world-_CascadeShadowSplitSpheres3.xyz;
                float4 distSq=float4(dot(d0,d0),dot(d1,d1),dot(d2,d2),dot(d3,d3));
                float4 radiiSq=_CascadeShadowSplitSphereRadii;
                bool4 inside=distSq<radiiSq;
                if (!any(inside)) return 1;
                uint split=inside.x?0u:inside.y?1u:inside.z?2u:3u;
                float4 coord=mul(_MainLightWorldToShadow[split],float4(world,1));
                half shadow=SampleMainLightRealtimeShadow(coord,false);
                uint next=min(split+1u,3u);
                float t=distSq[split]/radiiSq[split];
                UNITY_BRANCH
                if (t>.72 && split<3 && inside[next]) {
                    float4 outer=mul(_MainLightWorldToShadow[next],float4(world,1));
                    half coarse=SampleMainLightRealtimeShadow(outer,false);
                    shadow=lerp(shadow,coarse,smoothstep(.72,.985,t));
                }
                return lerp(shadow,1,fade);
            }
            F Vert(V v) {
                F o;
                o.world=Brush(TransformObjectToWorld(WindPosition(v.position.xyz,v.uv,_Time.y)),v.uv);
                o.position=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.normal);
                o.local=v.position.xyz;
                o.c=half4(SRGBToLinear(v.tint.rgb),v.tint.a);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(F f):SV_Target {
                #if defined(DUSTBOUND_RIVAL)
                    // Stable screen-space coverage on the foreground rival only.
                    // All panels and wheels share the same mask, including their back faces.
                    float coverage = frac(52.982 * frac(dot(floor(f.position.xy), float2(.06711056,.00583715))));
                    clip(coverage - _Cover);
                #endif
                float3 view=_WorldSpaceCameraPos-f.world;
                float dist=length(view);
                view/=max(dist,.0001);
                float3 n=normalize(f.n);
                n=dot(n,view)<0?-n:n;
                Light sun=GetMainLight();
                float shadow=SunShadow(f.world);
                float nl=dot(n,sun.direction);
                float light=(.77*saturate(nl)+.23*smoothstep(-.12,.30,nl))*shadow;
                float3 c=f.c.rgb;
                float incident=floor(f.uv.z/16);
                float type=f.uv.z-incident*16;
                float glint=0;
                if(type>.5 && type<2.5) {
                    // The running lines of the tyres and fine aggregate use continuous arc-length UVs.
                    float2 uv=f.uv.xy;
                    float3 grit=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.21,.12)).rgb;
                    float3 large=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.038,.024)).rgb;
                    float ruts=abs(uv.x+(large.g-.5)*.51+(grit.g-.5)*.16);
                    float trace=min(abs(ruts-.815),abs(ruts-2.95)+.072);
                    float worn=1-smoothstep(.082,.42,trace);
                    float edge=smoothstep(.83,1.01,abs(f.uv.w)+.16*(grit.g-.5)+.074*(grit.r-.5));
                    float fleck=(grit.r-.5)*.64+(grit.g-.5)*.47+(large.g-.5)*.41;
                    float scatter=smoothstep(.77,.89,grit.r)*.35;
                    c*=1+(fleck+scatter-(worn-.27)*.178-edge*.24)*(type<1.5?1:.445);
                    c*=1-_DBRain*.30;
                    glint=_DBRain*smoothstep(.51,.68,large.g)*.42;
                    UNITY_BRANCH
                    if(incident>0) RoadLayer(c,glint,incident,f.c.a*255-128,f.uv.w,uv,grit,large,view,n);
                } else if(type>2.5 && type<3.5) {
                    float mottling=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,f.world.xz*.0625).g;
                    float fleck=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,f.world.xz*.25).r;
                    c*=.88+.20*smoothstep(.28,.71,mottling)+.055*fleck;
                    UNITY_BRANCH
                    if(incident>0) {
                        float2 uv=f.uv.xy;
                        float3 grit=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.21,.12)).rgb;
                        float3 large=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.038,.024)).rgb;
                        RoadLayer(c,glint,incident,f.c.a*255-128,f.uv.w,uv,grit,large,view,n);
                    }
                }
                float3 ambient=_DBFill.rgb*lerp(.57,1.05,n.y*.5+.5);
                float3 color=c*(ambient+sun.color*light);
                if(type>3.5 && type<5.5) {
                    // Lacquer and smoked glass. Reflect a stylised horizon.
                    float3 refl=reflect(-view,n);
                    float edge=pow(1-saturate(dot(view,n)),3);
                    float3 sky=lerp(float3(.047,.065,.078),lerp(_DBFog.rgb,_DBZenith.rgb,saturate(refl.y*2)),smoothstep(-.09,.14,refl.y));
                    if(type>4.5) {
                        float2 rf=refl.xz*float2(.89,.63)+float2(.41,.19);
                        float ridge=.24*SAMPLE_TEXTURE2D(_Grain,sampler_Grain,rf).b-.038;
                        float reflectedHills=1-smoothstep(ridge-.016,ridge+.05,refl.y);
                        sky=lerp(sky,float3(.028,.073,.098),reflectedHills*.76);
                        sky+=.29*pow(saturate(1-abs(refl.y-.24)*2.8),4);
                        color=lerp(c*.39,sky,.17+.5*edge);
                    }
                    else color+=sky*(.052+.25*edge)*_Polish;
                    glint=type>4.5?1:_Polish;
                }
                UNITY_BRANCH
                if(_Dust>.001 && (type<5.5||type==14)) BodyDirt(color,glint,f.local,type,f.uv.w,ambient+sun.color*light);
                if(glint>0) color+=sun.color*pow(saturate(dot(reflect(-view,n),sun.direction)),76)*glint*shadow*.85;
                if(type<3.5||type==14) {
                    float3 rel=f.world-_DBCar;
                    float2 carSpace=float2(dot(rel,_DBRight),dot(rel,_DBForward));
                    float2 edge=max(abs(carSpace)-float2(.725,1.64),0);
                    float ao=1-smoothstep(0,.68,length(edge));
                    color*=1-.69*ao*(1-smoothstep(.03,.34,abs(rel.y)));
                }
                if(type>5.5&&type<6.5) color=c*2.7;
                if(type>6.5&&type<7.5) color=c*(.77+_Stop*4);
                if(type>7.5 && type<8.5) color=c;
                if(type>8.1 && type<8.4) {
                    float2 race=float2(f.world.z*.055,(f.world.y+_Time.y*19)*.029);
                    float fall=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,race).r;
                    color=lerp(color,half3(.94,1,1),smoothstep(.42,.82,fall)*.57);
                }
                if(type>11.5 && type<12.5) color=lerp(float3(.12,2.5,.87),float3(2.6,.15,.035),_DBReady);
                // Overhead spans may be between the raised chase camera and the roof.
                if(((type>8.5 && type<9.5)||(type>11.5 && type<12.5)) && _WorldSpaceCameraPos.y-_DBCar.y>3.32) {
                    float depth=dot(f.world.xz-_DBCar.xz,normalize(_WorldSpaceCameraPos.xz-_DBCar.xz));
                    clip(1.05-depth);
                }
                float fog=1-exp(-max(0,dist-12)*_DBFog.a);
                float3 haze=lerp(_DBFog.rgb,_DBSun.rgb,.27*pow(saturate(dot(-view,sun.direction)),5));
                return half4(lerp(color,haze,fog),1);
            }
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            CBUFFER_START(UnityPerMaterial)
                float _Dust, _Stop, _Polish, _Cull;
                float4 _SoilLeft, _SoilRight;
                float _Wheelbase, _Cover;
            CBUFFER_END
            float4 ShadowVert(float4 pos:POSITION,float3 normal:NORMAL,float4 uv:TEXCOORD0):SV_POSITION {
                float3 n=TransformObjectToWorldNormal(normal);
                n=dot(n,_LightDirection)<0?-n:n;
                float3 p=ApplyShadowBias(Brush(TransformObjectToWorld(WindPosition(pos.xyz,uv,_Time.y)),uv),n,_LightDirection);
                // The directional light's near plane moves with each cascade.
                // Keep treetops and gantries in the shadow map as the camera passes.
                return ApplyShadowClamping(TransformWorldToHClip(p));
            }
            half4 ShadowFrag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
