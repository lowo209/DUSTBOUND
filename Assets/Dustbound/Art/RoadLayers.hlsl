#ifndef DUSTBOUND_ROAD_LAYERS
#define DUSTBOUND_ROAD_LAYERS

// Road-space masks on the ribbon itself. No decals suspended over banked turns.
// v.tint.a carries the signed station, uv.w the lane towards the affected edge.
void RoadLayer(inout float3 ground,inout float gloss, float incident, float along,
               float lane,float2 uv,float3 grit,float3 large,float3 view,float3 normal)
{
    float radius=incident==1?13:incident==2?10:incident==3?22:incident==4?24:incident==5?25:
                 incident==6?16:incident==7?20:incident==8?23:incident==9?17:14;
    float edge=(large.r-.5)*.24+(grit.r-.5)*.08;
    float depth=1-smoothstep(.58,1,abs(along)/radius+edge);
    float across=smoothstep(-.48,.24,lane+edge);
    float weight=depth*across;
    float speck=grit.b-.5;
    float3 tint=ground;

    if(incident==1) {
        // A gravel lip, a shallow blue-green ford and narrow bands of foam.
        float pool=depth*lerp(.23,1,across);
        float2 ripple=uv*float2(.26,.65)+float2(-_Time.y*.38,_Time.y*.06);
        float3 water=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,ripple).rgb;
        float3 mud=float3(.155,.068,.026)*(.79+.51*grit.r);
        float wet=smoothstep(.13,.43,pool+.095*speck);
        wet=lerp(wet,1,smoothstep(.25,.36,pool));
        float3 sky=lerp(float3(.038,.19,.19),_DBFog.rgb,.09+.20*pow(1-saturate(dot(view,normal)),2));
        float flow=water.r+water.g*.5;
        float froth=smoothstep(.92,1.14,flow)*.33;
        float lip=(1-smoothstep(.0,.044,abs(pool-.21)))*.28;
        float crest=abs(frac(uv.y*.8+uv.x*.08+water.b*.21+_Time.y*.17)-.5);
        froth+=.36*(1-smoothstep(.0,.048,crest))*smoothstep(.42,.65,water.r);
        tint=lerp(mud,sky*(.68+.46*water.b)+float3(.6,.81,.76)*(froth+lip),wet);
        weight=smoothstep(.025,.115,pool);
        gloss=max(gloss,wet*.64);
    } else if(incident==7) {
        float streak=abs(frac(uv.x*.67+large.b*.122)-.5);
        float film=(1-smoothstep(0,.085,streak))*.15;
        float3 ice=lerp(float3(.088,.328,.47),float3(.45,.746,.798),large.b);
        tint=ice*(.82+.24*grit.g)+film+pow(1-saturate(dot(view,normal)),3)*.14;
        // Intersecting seams in the blue glaze.
        float seam=min(abs(frac(uv.x*.28+uv.y*.14+large.g*.23)-.5),
                       abs(frac(uv.y*.101-uv.x*.418+grit.g*.057)-.5));
        tint+=.31*(1-smoothstep(.002,.016,seam));
        weight=smoothstep(.085,.45,weight);
        gloss=max(gloss,.95*weight);
    } else if(incident==3 || incident==4) {
        float dune=.5+.5*sin(uv.y*2.9+uv.x*1.6+large.g*3.2);
        tint=float3(.94,.556,.217)*(.81+.2*dune+.27*speck);
        weight=smoothstep(.01,.67,weight);
    } else if(incident==8) {
        tint=float3(.86,.95,1)*(.9+.13*grit.b);
    } else if(incident==9 || incident==6) {
        tint=float3(.37,.29,.21)*(.52+grit.r*grit.r*1.3+large.b*.5);
    } else if(incident==10) {
        tint=float3(.43,.258,.066)*(.54+grit.g);
        weight*=.77;
    } else if(incident==2) {
        tint=float3(.157,.071,.02)*(.72+grit.r);
    } else weight=0;
    float bank=1-smoothstep(1.11,1.93,abs(lane)+edge);
    ground=lerp(ground,tint,weight*bank);
    gloss*=bank;
}
#endif
