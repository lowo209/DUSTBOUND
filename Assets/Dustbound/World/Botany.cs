using UnityEngine;
using static UnityEngine.Mathf;
using static Dustbound.Ink;

namespace Dustbound
{
    // Silhouettes are assembled in tile buffers, with no behaviours or renderers per plant.
    public static class Botany
    {
        public static void Fir(Shapes b,Vector3 p,float h,Color c,bool snow,ref Dice r,bool far=false) {
            var top=new Vector3(r.R(-.033f,.033f),1,r.R(-.033f,.033f))*h;
            b.Tube(p-Vector3.up*.27f,p+top*.62f,h*.027f,h*.015f,Hex(0x563e31),far?3:5,false);
            int lobes=far?2:r.N(2)+3;
            float width=r.R(.148f,.249f);
            float a=r.R(0,6);
            for(int j=0;j<lobes;j++) {
                float t=j/(float)lobes;
                float y=.17f+t*.68f;
                Vector3 peak=p+top*(j==lobes-1?1:y+(.39f-t*.09f));
                float sz=h*width*(1-.72f*t);
                int verts=far?5:7;
                Color leaf=Color.Lerp(c*.76f,c*1.22f,t);
                Vector3 first=default,last=default;
                for(int i=0;i<=verts;i++){
                    float angle=a+i*2*PI/verts;
                    Vector3 branch=p+top*(y+r.R(-.04f,.035f))+new Vector3(Cos(angle),0,Sin(angle))*(sz*r.R(.77f,1.22f));
                    if(i==verts) branch=first;
                    if(i==0) first=branch;
                    else {
                        if(snow){
                            var u=Vector3.Lerp(last,peak,.21f); var v=Vector3.Lerp(branch,peak,.18f);
                            b.Quad(last,u,v,branch,leaf);b.Tri(u,peak,v,Hex(0xe4f0f3));
                        } else b.Tri(last,peak,branch,leaf*r.R(.94f,1.06f));
                        if(!far)b.Tri(branch,p+top*(y-.025f),last,c*.55f);
                    }
                    last=branch;
                }
                a+=.61f;
            }
        }
        public static void Deciduous(Shapes b,Vector3 p,float h,Color c,ref Dice r) {
            Color wood=Hex(0x644539);
            var u=Vector3.up*h;
            b.Tube(p-Vector3.up*.34f,p+u*.72f,h*.035f,h*.012f,wood,5,false);
            for(int i=0;i<4;i++) {
                float a=i*2.35f;
                var t=p+u*(i==0?.79f:r.R(.5f,.69f))+new Vector3(Cos(a),0,Sin(a))*h*(i==0?0:.19f);
                if(i!=0)b.Tube(p+u*.28f,t,h*.017f,h*.008f,wood,4,false);
                var sz=new Vector3(.26f,.265f,.236f)*h*r.R(.77f,1.15f);
                b.Boulder(t,sz,c*r.R(.9f,1.14f),7,.31f);
                b.Boulder(t-Vector3.up*h*.062f,sz*.94f,c*.91f,5,-.4f);
            }
        }
        public static void Cactus(Shapes b,Vector3 p,float h,ref Dice r) {
            Color c=Hex(0x588d68)*r.R(.78f,1.25f);
            b.Tube(p-Vector3.up*.2f,p+Vector3.up*h,h*.063f,h*.051f,c,7);
            for(int j=-1;j<=1;j+=2){
                var root=p+Vector3.up*h*r.R(.29f,.48f);
                var joint=root+new Vector3(.18f*j,.03f,0)*h;
                b.Tube(root,joint,h*.041f,h*.045f,c,6);
                b.Tube(joint-Vector3.up*h*.04f,joint+Vector3.up*h*r.R(.17f,.36f),h*.045f,h*.04f,c,6);
            }
        }
        public static void Hut(Shapes b,Vector3 p,Quaternion q,float scale,Color color) {
            Vector3 P(float x,float y,float z)=>p+q*(new Vector3(x,y,z)*scale);
            void Box(float x,float y,float z,float w,float h,float l,Color c,float roll=0) =>
                b.Box(P(x,y,z),new Vector3(w,h,l)*scale,c,q*Quaternion.Euler(0,0,roll));
            Color wood=Hex(0x673e32),roof=Hex(0x41444b);
            Box(0,1,0,5,4.2f,7,color);
            Box(0,.15f,0,5.08f,1,7.1f,wood);
            for(int j=-1;j<=1;j+=2){
                b.Tri(P(-2.51f,3.06f,j*3.5f),P(0,4.9f,j*3.5f),P(2.51f,3.06f,j*3.5f),color);
                Box(j*1.54f,3.88f,0,3.94f,.23f,8.05f,roof,-35*j);
                Box(j*1.55f,1.73f,-3.53f,1.1f,1.34f,.09f,cream);
                Box(j*1.55f,1.73f,-3.6f,.87f,1.12f,.09f,InkBlue);
                for(int n=-1;n<=1;n++){
                    Box(j*2.51f,1.66f,n*2.19f,.15f,1.33f,1.26f,cream);
                    Box(j*2.6f,1.66f,n*2.19f,.08f,1.11f,1.03f,InkBlue);
                }
            }
            Box(-1.3f,4.42f,1.5f,.6f,2,.75f,wood);
            Box(0,1,-3.54f,1.26f,2.4f,.12f,wood);
        }
        public static void Wind(Shapes b,Vector3 p,ref Dice r) {
            float h=r.R(18,26);
            Vector3 hub=p+Vector3.up*h;
            b.Tube(p-Vector3.up*3,hub,.73f,.47f,cream,8);
            b.Box(hub,new Vector3(1.7f,1.5f,3.7f),cream);
            hub+=Vector3.back*2;
            float a=r.R(0,PI);
            for(int i=0;i<3;i++){
                var dir=new Vector3(Cos(a),Sin(a),0);
                b.Tri(hub-Vector3.Cross(dir,Vector3.forward)*.42f,hub+dir*11.6f,hub+dir*3+Vector3.Cross(dir,Vector3.forward)*.63f,cream);
                a+=PI*2/3;
            }
            b.Boulder(hub,new Vector3(.85f,.85f,.67f),signal);
        }
    }
}
