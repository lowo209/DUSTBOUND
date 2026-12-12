using UnityEngine;
using static UnityEngine.Mathf;
using static Dustbound.Itinerary;
using static Dustbound.Ink;

namespace Dustbound
{
    public sealed partial class Sector
    {
        static readonly Color[] Pines={Hex(0x205651),Hex(0x327359),Hex(0x4c8258),Hex(0x426e4a),Hex(0x246057)};
        static readonly Color[] Leaves={Hex(0xe28131),Hex(0xe6b533),Hex(0x95ac41),Hex(0xaabb42),Hex(0xcf4f23)};
        static readonly Color[] Flowers={Hex(0xf6ebbc),Hex(0xffc72b),Hex(0xed7154),Hex(0x9784bb)};
        Vector3 Land(int side,int i,float d) {
            int k=1;while(k<BandCount-1 && bands[k]<d)k++;
            return Vector3.Lerp(land[side,i,k-1],land[side,i,k],InverseLerp(bands[k-1],bands[k],d));
        }
        void Scenery(Shapes b) {
            var rng=new Dice(unchecked(plan.seed+number*1897+3346));
            var up=Vector3.up;
            if(crossing)Bridge(b);
            for(int side=0;side<2;side++) {
                int sign=side==0?-1:1;
                for(int n=0;n<Steps;n++) {
                    var row=rows[n];
                    if(row.s%500==0 && row.s>0 && (plan.mode==EventType.TimeAttack || plan.mode==EventType.EndlessRally))
                        Gate(b,row,n,side);
                    if(crossing && n>1 && n<Steps-2)continue;
                    var biome=plan.Region(row.s,out var next,out float blend);
                    if(rng.Next()<blend) biome=next;
                    bool snow=biome==Biome.Snow,desert=biome==Biome.Desert, forest=biome==Biome.Forest;
                    bool field=biome==Biome.Meadow;
                    float dense=Clamp01(.72f+.43f*Sin((row.s%4096)*.055f+sign*1.4f));
                    float chance=field?.08f:desert?.1f:forest?.78f:snow?.49f:.34f;
                    if(row.s>-13 && row.s<20) chance*=.43f;
                    for(int t=0;t<3;t++){
                        float chanceHere=t==0?chance*.54f:t==1?chance:chance*1.45f;
                        if(rng.Next()>chanceHere*(t==2?1:dense)) continue;
                        float d=t==0?rng.R(3.5f,9.7f):t==1?rng.R(10,25):rng.R(28,66);
                        float h=rng.R(5,14.7f)*(t==2?1.32f:1);
                        var p=Land(side,n,d)-up*(t==2?1:.25f);
                        if(desert) {Botany.Cactus(b,p,h*.31f,ref rng);continue;}
                        if(field || (!snow && rng.Next()<(t==0?.29f:.13f))) {
                            h*=.81f;Botany.Deciduous(b,p,h,Leaves[rng.N(Leaves.Length)],ref rng,t!=0);
                        } else Botany.Fir(b,p,h,Pines[rng.N(Pines.Length)],snow,ref rng,t!=0);
                        if(d<20) Block(p+up*h*.26f,new Vector3(h*.049f,h*.67f,h*.049f),Quaternion.identity);
                    }
                    if(rng.Next()<(desert?.44f:biome==Biome.Alpine?.52f:.11f)){
                        float d=rng.R(3.2f,desert?35:22);
                        float size=Min(d*.44f,rng.R(.53f,desert?6.6f:biome==Biome.Alpine?7.2f:2.4f));
                        Vector3 p=Land(side,n,d);
                        Color stone=Hex(desert?0xb75c37:0x777371)*rng.R(.76f,1.32f);
                        var extent=new Vector3(size,size*rng.R(.65f,1.8f),size*.87f);
                        Botany.Stone(b,p,extent,stone,snow,desert,ref rng);
                        if(size>1.3f)
                            Botany.Stone(b,p+row.fwd*size*.8f,extent*.46f,stone*.91f,snow,desert,ref rng);
                        if(d<20)Block(p,extent*1.27f,Quaternion.identity);
                    }
                    var dir=row.Facing(plan);
                    bool rail=Abs(row.camber)>.019f && row.camber*sign<0 && n%2==0;
                    if(rail) {
                        var p=Land(side,n,1.22f);var nextP=Land(side,n+2,1.22f);
                        var mid=(p+nextP)*.5f;
                        var q=Quaternion.LookRotation(nextP-p,up);
                        var span=Vector3.Distance(p,nextP)+.17f;
                        b.Box(mid+up*.61f,new Vector3(.12f,.26f,span),Hex(0xd0cfbd),q);
                        b.Box(mid+up*.6f,new Vector3(.14f,.047f,span),Hex(0x99978c),q);
                        b.Box(p+up*.3f,new Vector3(.13f,.71f,.14f),InkBlue,dir);
                        Block(mid+up*.41f,new Vector3(.21f,.85f,span),q);
                        if(n%6==0) Chevron(b,p+up*1.43f,dir,-sign);
                    } else if(n%8==0 && !rail) {
                        var marker=Land(side,n,.77f);
                        b.Box(marker+up*.4f,new Vector3(.13f,.89f,.13f),cream,dir);
                        b.Box(marker+up*.69f,new Vector3(.145f,.19f,.145f),InkBlue,dir);
                        b.Box(marker+up*.7f,new Vector3(.15f,.08f,.15f),sign<0?cream:signal,dir);
                    }
                    if(field && n%2==0 && side==1) {
                        var a=Land(side,n,3.5f);var e=Land(side,n+2,3.5f);
                        b.Box(a+up*.47f,new Vector3(.15f,1.21f,.16f),Hex(0x956239),dir);
                        for(int k=0;k<2;k++)b.Box((a+e)*.5f+up*(.4f+k*.43f),
                            new Vector3(.087f,.13f,Vector3.Distance(a,e)+.1f),Hex(0xb8834a),Quaternion.LookRotation(e-a));
                    }
                    if(n==31 && (field || number%6==2) && !desert) {
                        var p=Land(side,n,27);
                        if(side==0)Botany.Hut(b,p,dir,1.23f,Hex(0xc25638));
                        else if(field)Botany.Wind(b,p,ref rng);
                    }
                    if(row.s%800==28 && side==1) {
                        Vector3 p=Land(side,n,2.7f);
                        b.Tube(p-up*.2f,p+up*4.6f,.042f,.035f,InkBlue,6);
                        for(int k=0;k<6;k++){
                            Vector3 A(int j)=>p+new Vector3(.38f*j,4.25f-.012f*j*j,.13f*j);
                            b.Tube(A(k),A(k+1),.29f-k*.032f,.26f-k*.032f,k%2==0?signal:cream,8,false);
                        }
                    }
                }
            }
        }
        void Chevron(Shapes b,Vector3 p,Quaternion q,int sign) {
            b.Box(p-Vector3.up*.55f,new Vector3(.077f,1.4f,.07f),InkBlue,q);
            b.Box(p,new Vector3(.93f,.81f,.068f),Hex(0xffb52b),q);
            for(int i=-1;i<=1;i+=2)
                b.Box(p+q*new Vector3(0,i*.16f,-.05f),new Vector3(.54f,.17f,.04f),InkBlue,q*Quaternion.Euler(0,0,-i*sign*43));
        }
        void Gate(Shapes b,Knot row,int n,int side) {
            var up=Vector3.up;
            int sign=side==0?-1:1;
            var dir=row.Facing(plan);
            Vector3 p=Land(side,n,crossing?.40f:.7f);
            bool finish=plan.mode==EventType.TimeAttack && row.s==StageLength;
            b.Box(p+up*2,new Vector3(.072f,4.3f,.072f),InkBlue);
            // Keep the flag on the driver's side of a bridge's truss.
            var off=row.side*sign*(crossing?-.44f:.44f);
            b.Box(p+up*2.66f+off,new Vector3(.87f,2.85f,.03f),finish?InkBlue:signal,dir);
            for(int k=0;k<3;k++)b.Box(p+up*(2.5f+k*.38f)+off-row.fwd*.04f,new Vector3(.89f,.16f,.05f),cream,dir*Quaternion.Euler(0,0,15*sign));
            if(finish && side==0)Finish(b,row);
        }
        void Finish(Shapes b,Knot row) {
            Quaternion q=Quaternion.LookRotation(row.fwd);
            var a=row.p+Vector3.up*3.76f;
            for(int r=0;r<3;r++) for(int j=-18;j<18;j++)
                b.Box(a+row.side*((j+.5f)*.38f)+Vector3.up*(r*.33f),new Vector3(.38f,.34f,.11f),((j+r)&1)==0?cream:InkBlue,q);
        }
        void Verge(Shapes b) {
            var rng=new Dice(unchecked(plan.seed+number*3743+19));
            for(int side=0;side<2;side++)for(int n=0;n<Steps;n++) {
                if(crossing && n>1 && n<Steps-2)continue;
                Knot row=rows[n]; int sign=side==0?-1:1;
                var region=plan.Region(row.s);bool cold=region==Biome.Snow;
                bool arid=region==Biome.Desert;
                Color green=Grass(row.s); Color flower=Flowers[rng.N(4)];
                if(rng.Next()<.52f && !arid) {
                    var p=Land(side,n,rng.R(2.5f,8));
                    float sz=rng.R(.34f,1.18f);
                    Color c=(cold?Hex(0xc8dbe2):rng.Next()<.1f?Leaves[rng.N(3)]:Hex(0x6e9937))*rng.R(.86f,1.12f);
                    for(int j=0;j<3;j++)
                        Botany.Crown(b,p+row.fwd*((j-1)*sz*.71f),new Vector3(sz*.77f,sz*rng.R(.48f,1.24f),sz*.69f),c*rng.R(.89f,1.11f),ref rng,5);
                }
                if(!cold)for(int j=0;j<(arid?3:15);j++) {
                    var p=Land(side,n,rng.R(1.25f,7.5f))+row.fwd*rng.R(-.82f,.83f)-Vector3.up*.063f;
                    var h=rng.R(.16f,.48f);
                    bool bloom=rng.Next()<.23f;
                    var c=green*rng.R(.73f,1.18f);
                    for(int k=-1;k<=1;k++){
                        var a=p+row.side*(k*.071f);
                        var tip=a+Vector3.up*h*rng.R(.61f,1.2f)+row.side*(k*h*.4f+.05f);
                        b.Tri(a-row.side*.045f,tip,a+row.side*.045f,c);
                        if(bloom&&k==0)b.Boulder(tip,new Vector3(.056f,.039f,.058f),flower,4);
                    }
                }
                for(int j=0;j<8;j++){
                    float x=row.half+rng.R(-.38f,1.4f);
                    var p=(x<row.half?row.At(sign*x)-Vector3.up*.003f:Land(side,n,x-row.half))+row.fwd*rng.R(-.85f,.85f);
                    float d=rng.R(.029f,.119f);
                    b.Boulder(p,new Vector3(d*1.31f,d*.68f,d),roads[(int)plan.SurfaceAt(row.s)]*rng.R(.63f,1.14f),4);
                }
            }
        }
    }
}
