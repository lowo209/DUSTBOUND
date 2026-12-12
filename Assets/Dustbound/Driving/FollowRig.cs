using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class FollowRig
    {
        public Camera camera;
        public int mode;
        public float scale=1, fov=56;
        public float orbit, tilt, zoom;
        Transform t;
        Vector3 heading, focus;
        float slope, lift;
        public FollowRig(Camera view) {
            camera=view; t=view.transform; view.nearClipPlane=.075f; view.farClipPlane=1700;
        }
        public void Follow(RallyCar car,float dt,bool snap=false) {
            var tr=car.transform;
            float km=Clamp01(car.speed/48);
            Vector3 h=Vector3.ProjectOnPlane(tr.forward,Vector3.up).normalized;
            if(h.sqrMagnitude<.01f) h=Vector3.forward;
            Vector3 vel=Vector3.ProjectOnPlane(car.body.linearVelocity,Vector3.up);
            var road=Vector3.Slerp(h,vel.normalized,InverseLerp(2,12,car.forward)*.48f);
            var desired=tr.position;
            if (snap) { heading=road; focus=desired; slope=tr.forward.y; lift=0; }
            heading=Vector3.Slerp(heading,road,1-Exp(-dt*7.9f));
            var up=Vector3.up;
            float delta=desired.y-focus.y;
            focus=desired; focus.y-=Clamp(delta*Exp(-dt*10),-.42f,.42f);
            float grade=Clamp(car.planted>1?-Vector3.Dot(car.up,heading):0,-.22f,.22f);
            slope=Lerp(slope,grade,1-Exp(-dt*5.2f));
            lift=Lerp(lift,car.landing*.14f-car.impact*.14f,1-Exp(-dt*15));
            if(mode==3) {
                t.position=tr.TransformPoint(0,car.spec.height*.87f,car.spec.wheelbase*.35f);
                t.rotation=Quaternion.LookRotation(Vector3.Slerp(tr.forward,h,.25f),Vector3.Slerp(tr.up,up,.5f))*Quaternion.Euler(2,0,0);
                camera.fieldOfView=fov+10+km*6;
                return;
            }
            float d=((mode==2?10.3f:mode==1?4.8f:6.7f)+km*1.12f)*scale;
            float y=((mode==2?6.6f:mode==1?1.95f:3.05f)+km*.55f)*scale;
            Vector3 eye=focus-heading*d+up*(y-slope*d+lift);
            Vector3 anchor=desired+up*1.2f;
            Vector3 dir=eye-anchor;
            if(Physics.SphereCast(anchor,.19f,dir.normalized,out var hit,dir.magnitude,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore))
                eye=anchor+dir.normalized*Max(1,hit.distance-.12f);
            t.position=eye;
            var target=focus+heading*(mode==2?4.5f:3.4f)+up*(1.07f+slope*3.4f)+tr.right*(car.steer*.46f);
            t.rotation=Quaternion.LookRotation(target-eye,up);
            camera.fieldOfView=fov+(mode==2?-6:0)+km*6;
        }
        public void BeginPhoto() {
            orbit=t.eulerAngles.y; tilt=DeltaAngle(0,t.eulerAngles.x); zoom=camera.fieldOfView;
        }
        public void Photo(Vector3 car,float dt) {
            var m=Controls.Mouse; var p=Controls.Pad;
            Vector2 look=m!=null && m.rightButton.isPressed?m.delta.ReadValue()*.14f:Vector2.zero;
            if(p!=null) look+=p.rightStick.ReadValue()*dt*90;
            orbit+=look.x; tilt=Clamp(tilt-look.y,-87,87);
            float Axis(UnityEngine.InputSystem.Key plus,UnityEngine.InputSystem.Key minus)=>(Controls.Held(plus)?1:0)-(Controls.Held(minus)?1:0);
            t.rotation=Quaternion.Euler(tilt,orbit,0);
            var move=new Vector3(Axis(UnityEngine.InputSystem.Key.D,UnityEngine.InputSystem.Key.A),Axis(UnityEngine.InputSystem.Key.E,UnityEngine.InputSystem.Key.Q),Axis(UnityEngine.InputSystem.Key.W,UnityEngine.InputSystem.Key.S));
            if(p!=null) move+=new Vector3(p.leftStick.x.ReadValue(),p.rightTrigger.ReadValue()-p.leftTrigger.ReadValue(),p.leftStick.y.ReadValue());
            t.position=car+Vector3.ClampMagnitude(t.position+t.rotation*move*dt*(Controls.Held(UnityEngine.InputSystem.Key.LeftShift)?18:5)-car,90);
            zoom=Clamp(zoom-(m!=null?m.scroll.y.ReadValue()*.024f:0)+dt*32*((p!=null&&p.leftShoulder.isPressed?1:0)-(p!=null&&p.rightShoulder.isPressed?1:0)),16,88);
            camera.fieldOfView=zoom;
        }
    }
}
