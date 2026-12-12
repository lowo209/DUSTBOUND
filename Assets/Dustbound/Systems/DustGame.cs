using UnityEngine;
namespace Dustbound
{
    public sealed class DustGame : MonoBehaviour, IGround
    {
        public RallyTuning handling;
        public RallyCar car;
        FollowRig rig;
        DriveInput input;
        public Surface Sample(Vector3 p) => Mathf.Abs(p.x)>6?Surface.Grass:p.z<34?Surface.Asphalt:p.z<95?Surface.Gravel:Surface.Dirt;
        static GameObject Box(Transform root,Vector3 pos,Vector3 size, Color color,bool solid=false) {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(root,false); part.transform.localPosition=pos;
            part.transform.localScale=size; part.GetComponent<Renderer>().material.color=color;
            if(solid) part.layer=8; else part.GetComponent<Collider>().enabled=false;
            return part;
        }
        void Start(){
            car=new GameObject("Kite 16").AddComponent<RallyCar>();car.Prepare(handling,0,this);
            car.Place(Vector3.zero,Quaternion.identity);
            rig=new FollowRig(Camera.main);
            Box(null,new Vector3(0,-.5f,100),new Vector3(800,1,800),Color.green,true);
            for(int i=0;i<5;i++) Box(null,new Vector3(0,.01f,3+i*62),new Vector3(12,.02f,62),i==0?Color.gray:i==1?new Color(.72f,.58f,.39f):new Color(.55f,.34f,.23f),true);
            Box(car.transform,new Vector3(0,.61f,0),new Vector3(1.59f,.61f,3.7f),new Color(1,.2f,.04f));
            Box(car.transform,new Vector3(0,1.08f,-.2f),new Vector3(1.42f,.5f,1.9f),new Color(.15f,.23f,.27f));
            for(int i=0;i<4;i++) Box(car.transform,car.Hub(i),new Vector3(.26f,.61f,.61f),Color.black);
            rig.Follow(car,0,true);
        }
        void Update(){
            input=Controls.Drive(.12f);
            if(Controls.Reset) car.Place(Vector3.zero,Quaternion.identity);
            if(Controls.View) rig.mode=(rig.mode+1)%4;
        }
        void FixedUpdate()=>car.Step(input,Time.fixedDeltaTime);
        void LateUpdate()=>rig.Follow(car,Time.deltaTime);
    }
}
