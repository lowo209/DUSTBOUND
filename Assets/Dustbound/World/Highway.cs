using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Dustbound.Itinerary;

namespace Dustbound
{
    // Bounded ring of scenery, road and collision buffers. Geometry is local to each tile.
    public sealed class Highway : IGround
    {
        public readonly Itinerary plan;
        public readonly Look style;
        public readonly Transform parent;
        public int Count=>track.Count;
        public int First=>track[0].number;
        public int Last=>track[track.Count-1].number;
        readonly List<Sector> track=new(18);
        readonly Shapes builder=new();
        public int streamed, shifts;
        public Highway(Itinerary source,Look look) {
            plan=source;style=look;parent=new GameObject("Route "+source.seed).transform;
            for(int i=-4;i<=10;i++) track.Add(new Sector(this,i,builder));
            var delta=-track[4].origin;
            for(int i=0;i<track.Count;i++) track[i].Shift(delta);
            Physics.SyncTransforms();
        }
        public Vector3 Tail=>Count==0?Vector3.zero:track[Count-1].End;
        public void Dispose() {
            if(parent)parent.gameObject.SetActive(false);
            foreach(var sector in track) sector.Release();
            if(parent)Object.Destroy(parent.gameObject);
        }
        public void Hide(bool hide) => parent.gameObject.SetActive(!hide);
        public Vector3 Stream(float at,Vector3 car,int quality) {
            int tile=FloorToInt(at/Length);
            if(tile>First+4) {
                var old=track[0];track.RemoveAt(0);
                old.Reuse(Last+1,Tail,builder); track.Add(old);streamed++;
            }
            if(tile<First+3) {
                var old=track[Count-1]; track.RemoveAt(Count-1);
                old.Reuse(First-1,Vector3.zero,builder);
                old.Shift(Vector3.ProjectOnPlane(track[0].origin-old.End,Vector3.up));track.Insert(0,old);streamed++;
            }
            for(int i=0;i<track.Count;i++) track[i].Lod(car,tile,quality);
            if(Abs(car.z)<1800 && Abs(car.x)<1800) return Vector3.zero;
            Vector3 shift=new Vector3(-Round(car.x/256)*256,0,-Round(car.z/256)*256);
            for(int i=0;i<Count;i++) track[i].Shift(shift);
            shifts++;
            return shift;
        }
        public Knot Get(int s) {
            int n=Clamp(Div(s,Length)-First,0,Count-1);
            var sec=track[n];
            var k=sec.rows[Clamp((s-sec.number*Length)/Stride,0,Steps)];
            k.p+=sec.origin;return k;
        }
        public Vector3 Point(float distance) {
            int s=FloorToInt(distance/Stride)*Stride;
            return Vector3.Lerp(Get(s).p,Get(s+Stride).p,(distance-s)/Stride);
        }
        public Location Locate(Vector3 p) {
            float best=float.MaxValue;
            Location result=default;
            // The player is normally in slot 4 or 3. Establish an early distance
            // bound there before visiting the other 13 sectors.
            for(int jx=0;jx<track.Count;jx++) {
                int q=jx<5?4-jx:jx;
                Sector sector=track[q];
                Vector3 test=p-sector.origin;
                float z=Max(-test.z,test.z-sector.rows[Steps].p.z);
                if(z>0 && z*z>best) continue;
                float d=Max(0,Abs(test.x)-Length);if(d*d>best)continue;
                for(int j=0;j<Steps;j++) {
                    ref Knot a=ref sector.rows[j];
                    ref Knot b=ref sector.rows[j+1];
                    float x=test.x-a.p.x, y=test.z-a.p.z;
                    float dx=b.p.x-a.p.x, dz=b.p.z-a.p.z;
                    float t=Clamp01((x*dx+y*dz)*.25f);
                    float u=x-t*dx, v=y-t*dz;
                    float sq=u*u+v*v;
                    if(sq>=best)continue;
                    best=sq;
                    result.distance=a.s+t*Stride;
                    result.offset=(x*dz-y*dx)*.5f;
                    result.p=sector.origin+Vector3.Lerp(a.p,b.p,t);
                    result.half=Lerp(a.half,b.half,t);
                }
            }
            return result;
        }
        public Surface Sample(Vector3 p) {
            var loc=Locate(p);
            return plan.SurfaceAt(FloorToInt(loc.distance),!loc.OnRoad);
        }
        public float Bend(float at,int range=50) => Mathf.DeltaAngle(plan.Heading((int)at),plan.Heading((int)at+range));
    }
}
