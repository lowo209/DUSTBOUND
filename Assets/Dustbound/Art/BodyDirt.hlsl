// Stable in object space, including after a floating-origin rebase.
// The existing packed gravel atlas also supplies chips and broader spatters.
void BodyDirt(inout float3 paint, inout float glint,float3 local,float type,float side,float3 illumination)
{
    float4 soil=lerp(_SoilLeft,_SoilRight,smoothstep(-.49,.49,type==14?side:local.x));
    float amount=dot(soil,float4(1,1,1,1));
    float4 blend=soil/max(.001,amount);
    float2 uv=float2(local.z+local.x*.92,local.y+.31*local.z);
    float3 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.287,.34)).rgb;
    float3 clumps=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(.084,.11)).rgb;
    float height=local.y;
    float sill=1-smoothstep(.22,.96,height+.32*(clumps.b-.45));
    float wheels=1-smoothstep(.12,.7,abs(abs(local.z)-_Wheelbase*.5));
    float back=1-smoothstep(-1.88,-1.2,local.z);
    float streak=(clumps.g-.5)*.49+(grain.g-.5)*.38;
    float scattered=smoothstep(.65,.756,grain.g*.65+clumps.r*.35);
    float spray=saturate(sill+.26*wheels+.14*back+streak);
    float sprayTop=(1-smoothstep(.73,1.23,height-streak))*(.2+.65*wheels+.33*back);
    float mask=amount*(spray*.78+scattered*sprayTop);
    float chunks=smoothstep(.58,.68,clumps.g+.38*(grain.r-.5)+.19*spray);
    mask+=amount*chunks*sprayTop*(.39+.65*blend.z+.37*blend.w);
    if(type==14)mask=amount*(.22+.46*chunks+.22*grain.r);
    else if(type>4.5)mask*=.38;
    float3 tint=blend.x*float3(.439,.247,.122)+blend.y*float3(.79,.45,.152)
        +blend.z*float3(.095,.046,.026)+blend.w*float3(.743,.84,.91);
    tint*=lerp(.62,1.35,grain.r)*lerp(.84,1.09,clumps.b);
    mask=saturate(mask);
    paint=lerp(paint,tint*illumination,mask);
    glint=lerp(glint,.07+.38*blend.z,mask);
}
