#ifndef DUSTBOUND_ROAD_LAYERS
#define DUSTBOUND_ROAD_LAYERS

// Road-space masks on the ribbon itself. No decals suspended over banked turns.
// v.tint.a carries the signed station, uv.w the lane towards the affected edge.
void RoadLayer(inout float3 ground,inout float gloss, float incident, float along,
               float lane,float2 uv,float3 grit,float3 large,float3 view,float3 normal)
{
    float radius=incident==1?13:incident==2?10:incident==3?22:incident==4?24:incident==5?25:
                 incident==6?16:incident==7?20:incident==8?23:incident==9?17:incident==10?14:18;
    float edge=(large.r-.5)*.24+(grit.r-.5)*.08;
    float depth=1-smoothstep(.58,1,abs(along)/radius+edge);
    float across=smoothstep(-.48,.24,lane+edge);
    float weight=depth*across;
    float speck=grit.b-.5;
    float3 tint=ground;

    if(incident==1 || incident==18) {
        // A gravel lip, a shallow blue-green ford and narrow bands of foam.
        float pool=depth*lerp(.23,1,across);
        float2 ripple=uv*float2(.26,.65)+float2(-_Time.y*.38,_Time.y*.06);
        float3 water=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,ripple).rgb;
        float3 mud=float3(.155,.068,.026)*(.79+.51*grit.r);
        float wet=smoothstep(.13,.43,pool+.095*speck);
        wet=lerp(wet,1,smoothstep(.25,.36,pool));
        float3 sky=lerp(float3(.038,.19,.19),_DBFog.rgb,.09+.20*pow(1-saturate(dot(view,normal)),2));
        if(incident==18) sky=lerp(float3(.33,.145,.05),sky,.47);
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
    } else if(incident==3 || incident==4 || incident==16) {
        float dune=.5+.5*sin(uv.y*2.9+uv.x*1.6+large.g*3.2);
        tint=float3(.94,.556,.217)*(.81+.2*dune+.27*speck);
        weight=smoothstep(.01,.67,weight);
    } else if(incident==8 || incident==24 || incident==26) {
        tint=float3(.86,.95,1)*(.9+.13*grit.b);
    } else if(incident==9 || incident==6 || incident==20 || incident==21) {
        tint=float3(.37,.29,.21)*(.52+grit.r*grit.r*1.3+large.b*.5);
    } else if(incident==10) {
        tint=float3(.43,.258,.066)*(.54+grit.g);
        weight*=.77;
    } else if(incident==2) {
        tint=float3(.157,.071,.02)*(.72+grit.r);
    } else if(incident==11 || incident==12 || incident==29 || incident==28 || incident==30) {
        // Flecks of wet leaf litter, wood chips or golden chaff.
        float scatter=smoothstep(.22,.71,grit.r+large.g*.35);
        float3 dark=incident==11?float3(.144,.034,.008):float3(.26,.108,.023);
        float3 light=incident==11?float3(.83,.20,.012):float3(.92,.56,.127);
        if(incident==28) light=float3(.98,.309,.024);
        tint=lerp(dark,light,scatter)*(.65+.57*grit.b);
        float clumps=smoothstep(.22,.72,large.r+.48*grit.b-.16);
        weight*=(.15+.81*clumps)*(.51+.49*scatter);
        if(incident==28 || incident==30) weight*=.64;
        if(incident==12 || incident==29) weight*=.82;
        if(incident==11) gloss=max(gloss,.41*weight);
    } else if(incident==13 || incident==14 || incident==23) {
        float tracks=abs(uv.x)+.31*(large.g-.5)+.07*speck;
        float rut=min(abs(tracks-1.11),abs(tracks-3.1));
        float tread=smoothstep(.43,.58,frac(uv.y*3.51+abs(rut)*1.5+grit.r*.29));
        float grooves=(1-smoothstep(.13,.41,rut))*(.55+.33*tread);
        float3 mud=lerp(float3(.24,.102,.034),float3(.055,.032,.019),grooves);
        float3 slush=lerp(float3(.61,.72,.74),float3(.084,.147,.165),grooves);
        tint=(incident==23?slush:mud)*(.56+.77*grit.b);
        gloss=max(gloss,weight*(.31+.46*grooves));
    } else if(incident==15) {
        float ripples=sin(uv.y*6.7+large.r*1.52+abs(uv.x)*.45);
        tint=float3(.75,.409,.176)*(.85+.28*ripples+.21*speck);
    } else if(incident==17) {
        // Warped, staggered crystal polygons with fine tan cracks.
        float2 salt=uv*.67+large.bg*.49+grit.gr*.108;
        salt+=.17*sin(uv.yx*float2(1.71,1.92)+large.r);
        float2 size=float2(1,1.73205);
        float2 a=(frac(salt/size+.5)-.5)*size;
        float2 b=(frac(salt/size)-.5)*size;
        float2 hex=abs(dot(a,a)<dot(b,b)?a:b);
        float edgeDistance=.5-max(hex.x,dot(hex,float2(.5,.866025)));
        float crust=smoothstep(.0,.052,edgeDistance);
        tint=lerp(float3(.45,.325,.206),float3(.88,.841,.687),crust)*(.78+.36*grit.b);
        weight*=smoothstep(.0,.63,depth+.34*speck);
        gloss=max(gloss,weight*.32);
    } else if(incident==19 || incident==22 || incident==25 || incident==27) {
        float2 st=uv*float2(.37,.91)+float2(-_Time.y*.29,.05*_Time.y);
        float ripple=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,st).b;
        float grazing=pow(1-saturate(dot(view,normal)),3);
        float3 reflected=lerp(_DBFog.rgb,float3(.105,.422,.433),incident==25?.74:.18);
        tint=lerp(ground*.48,reflected,.16+.26*grazing+.12*ripple);
        weight*=smoothstep(.075,.73,depth+large.g*.17);
        gloss=max(gloss,weight*(.56+.21*ripple));
    } else if(incident==31 || incident==34) {
        float2 grainUV=uv*float2(3.43,3.83);
        float2 cell=floor(grainUV);
        float paper=frac(52.982*frac(dot(cell,float2(.06711,.00584))));
        float2 off=frac(grainUV)-.13-.74*frac(float2(37.71,19.28)*paper);
        float2 axes=abs(float2(off.x+(paper-.5)*off.y,off.y-(paper-.5)*off.x));
        float flecks=(1-smoothstep(.098,.196,max(axes.x,axes.y*1.93)))*step(.24,paper);
        float3 fleck=paper>.736?float3(1,.41,.018):paper>.487?float3(.91,.065,.016):float3(.04,.62,.56);
        tint=lerp(ground*.87,fleck,flecks);
    } else if(incident==32 || incident==33) {
        float stripe=abs(frac(uv.x*.54+large.r*.34+grit.g*.08)-.5);
        tint=lerp(ground*.71,float3(.034,.024,.021),1-smoothstep(.04,.15,stripe));
    } else weight=0;
    float bank=1-smoothstep(1.11,1.93,abs(lane)+edge);
    ground=lerp(ground,tint,weight*bank);
    gloss*=bank;
}
#endif
