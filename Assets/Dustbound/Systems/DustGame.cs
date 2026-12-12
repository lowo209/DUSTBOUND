using UnityEngine;
namespace Dustbound
{
    public sealed class DustGame : MonoBehaviour
    {
        public RallyTuning handling;
        public RallyCar car;
        public Itinerary plan=new Itinerary();
        [System.NonSerialized] public Highway road;
        [System.NonSerialized] public FollowRig rig;
        [System.NonSerialized] public Look lightRig;
        [System.NonSerialized] public Ridges hills;
        [System.NonSerialized] public Location loc;
        DriveInput input;
        void Start(){
            lightRig=new Look(Camera.main,Object.FindAnyObjectByType<Light>());
            lightRig.Quality(2,120); lightRig.Set(plan,0);
            road=new Highway(plan,lightRig);
            hills=new Ridges(lightRig,plan.seed);
            car=new GameObject("Kite 16").AddComponent<RallyCar>();car.Prepare(handling,0,road);
            rig=new FollowRig(Camera.main);
            var b=new Shapes();
            b.Box(new Vector3(0,.61f,0),new Vector3(1.59f,.61f,3.7f),Ink.signal);
            b.Box(new Vector3(0,1.08f,-.2f),new Vector3(1.42f,.5f,1.9f),Ink.InkBlue);
            for(int i=0;i<4;i++) b.Box(car.Hub(i),new Vector3(.26f,.61f,.61f),Ink.InkBlue);
            b.Attach(car.transform,"Hatch",lightRig.paint);
            ResetAt(0);
        }
        public void ResetAt(int s){
            var row=road.Get(s);
            car.Place(row.p,row.Facing(plan)); rig.Follow(car,0,true);
        }
        void Update(){
            input=Controls.Drive(.12f);
            if(Controls.Reset)ResetAt((int)loc.distance);
            if(Controls.View)rig.mode=(rig.mode+1)%4;
        }
        void FixedUpdate(){
            car.Step(input,Time.fixedDeltaTime);
            loc=road.Locate(car.body.position);
            var shift=road.Stream(loc.distance,car.body.position,2);
            if(shift!=Vector3.zero){car.body.position+=shift;rig.Follow(car,0,true);}
            if(Mathf.Abs(loc.offset)>54)ResetAt((int)loc.distance);
        }
        void LateUpdate(){
            rig.Follow(car,Time.deltaTime);hills.Move(car.transform.position);
        }
    }
}
