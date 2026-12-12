#if DUSTBOUND_QA
using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Compiled exclusively in the instrumented QA player. Never touches the driver's real profile.
    [DefaultExecutionOrder(800)]
    public sealed partial class Driver:MonoBehaviour
    {
        static string Arg(string key,string alt=""){
            var a=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(a,key);
            return i<0||i+1>=a.Length?alt:a[i+1];
        }
        public static string Folder=>Arg("-dustFolder",Application.temporaryCachePath);
        public static string Sandbox=>Path.Combine(Folder,"bench.json");
        DustGame g;
        bool steer, record;
        string mode;
        RenderTexture buffer;
        Camera lens;
        int n,air,rendered;
        float start;
        float drift,off;
        readonly List<float> frames=new List<float>(100000);
        static void Save(string line)=>File.AppendAllText(Path.Combine(Folder,"results.log"),line+System.Environment.NewLine);
        public DriveInput Follow() {
            if(!steer)return default;
            var car=g.car;
            Vector3 p=car.body.position;
            float s=g.loc.distance;
            float v=car.speed;
            var road=g.road;
            float dist=Clamp(4+v*.63f,5,21);
            var toward=road.Point(s+dist)-p;toward.y=0;
            var vel=Vector3.ProjectOnPlane(car.body.linearVelocity,Vector3.up);
            var aim=Vector3.Slerp(car.transform.forward,vel.normalized,InverseLerp(6,15,v)*.62f);
            float desired=Vector3.SignedAngle(aim,toward,Vector3.up);
            float rate=Atan2(2*car.spec.wheelbase*Sin(Clamp(desired,-88,88)*Deg2Rad),dist)*Rad2Deg;
            float limit=Max(4.5f,car.spec.steer/(1+.0078f*v*v));
            float turn=Clamp(rate*1.14f/limit-car.body.angularVelocity.y*.11f,-1,1);
            float target=36;
            float grip=g.handling.surfaces[(int)car.wheels[0].surface].lateral;
            for(int i=0;i<80;i+=5){
                float arc=Abs(road.Bend(s+i-1,12))*Deg2Rad;
                float allowed=Sqrt(12*7.3f*grip/Max(.006f,arc));
                target=Min(target,Sqrt(allowed*allowed+Max(i-4,0)*12*grip));
            }
            if(Abs(g.loc.offset)>3)target*=.65f;
            float gas=Clamp01((target-v)*.68f+.15f),brake=Clamp01((v-target-1)*.39f);
            if(trick>=0 && s>trick-36 && slideTime<=.08f){
                target=Min(target+9,entrySpeed);
                gas=Clamp01((target-v)*.68f+.15f);
                brake=Clamp01((v-target-1)*.52f);
            }
            if(trick>=0 && (s>trick || slideTime>0) && slideTime<2.8f){
                slideTime+=Time.fixedDeltaTime;
                if(slideTime<=handTime)return new DriveInput(turnSign*inward,.32f,0,1);
                if(slideTime<handTime+.35f) return new DriveInput(turn*.38f-turnSign*catchSteer,.78f);
            }
            return new DriveInput(turn,gas,brake);
        }
        IEnumerator Shot(string name){
            yield return new WaitForSecondsRealtime(.41f);
            yield return new WaitForEndOfFrame();
            RenderTexture.active=buffer;
            var pixels=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0,false);
            pixels.Apply();RenderTexture.active=null;
            if(pixels!=null){
                File.WriteAllBytes(Path.Combine(Folder,name+".png"),pixels.EncodeToPNG()); Destroy(pixels);
            } else Save("NO TARGET");
            
            Save(name+" "+g.page+" "+g.preview);
        }
        IEnumerator Start(){
            g=GetComponent<DustGame>();mode=Arg("-dustSuite","bench");
            Directory.CreateDirectory(Folder);
            buffer=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            buffer.antiAliasing=4;buffer.Create();
            lens=Camera.main;lens.targetTexture=buffer;
            g.ui.renderMode=RenderMode.ScreenSpaceCamera;g.ui.worldCamera=Camera.main;g.ui.planeDistance=.45f;
            lens.enabled=false;
            Application.runInBackground=true;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=(_,cam)=>{if(record)rendered++;};
            yield return new WaitForSecondsRealtime(.63f);
            Save("Start "+mode+" | "+Screen.width+"x"+Screen.height+" | "+SystemInfo.graphicsDeviceName+" | "+Application.unityVersion);
            var song=Resources.Load<AudioClip>("Sound/Wayward");
            var channel=GameObject.Find("Wayward").GetComponent<AudioSource>();
            Save($"Audio {song.loadType} {song.channels}ch {song.frequency} Hz | device {AudioSettings.outputSampleRate} | playing={channel.isPlaying} t={channel.time:F2}");
            if(mode=="film"||mode=="drift"||mode=="trip"){
                yield return RecordSequence();
            }
            else if(mode=="screens"){
                yield return Shot("Home");
                foreach(var pg in new[]{Page.Play,Page.Settings,Page.Controls,Page.Challenges,Page.Garage,Page.Paint,Page.Tune}){
                    g.Switch(pg);yield return Shot(pg.ToString());
                }
                g.Switch(Page.Garage);
                for(int i=0;i<6;i++) {
                    g.preview=i;g.Preview();g.bay.angle=i%2==0?44:132;
                    yield return Shot("car"+i);
                }
                g.Switch(Page.Home);
                for(int i=0;i<5;i++){
                    g.plan.start=(Biome)i;g.plan.weather=i==3?Weather.Snow:i==4?Weather.Rain:Weather.Clear;
                    g.plan.light=i==1?Sun.Sunset:Sun.Afternoon;
                    g.plan.mode=(EventType)(i%4);
                    g.career.selected=i;
                    g.Generate();g.StartRun();steer=true;
                    yield return new WaitForSecondsRealtime(2.84f);
                    yield return Shot("race"+i);
                    if(i==0){
                        g.Switch(Page.Pause);yield return Shot("Paused");
                        g.Switch(Page.Photo);yield return Shot("Photo");
                        g.Back();g.Back();
                        for(int cam=1;cam<=3;cam++){g.rig.mode=cam;yield return Shot("angle"+cam);}
                    }
                    steer=false;g.Switch(Page.Home);
                }
                g.plan.mode=EventType.TimeAttack;
                g.StartRun();g.run.seconds=100;g.ResetAt(20);g.run.Tick(.01f,g.car,new Location{distance=2000,half=5},g.road);g.Switch(Page.Results);yield return Shot("Results");
            } else {
                g.plan.mode=EventType.TimeAttack;g.plan.seed=int.Parse(Arg("-dustSeed","4317"));
                g.plan.profile=(Route)int.Parse(Arg("-dustProfile","1"));
                g.plan.weather=(Weather)int.Parse(Arg("-dustWeather","0"));
                g.plan.start=(Biome)int.Parse(Arg("-dustBiome","0"));
                g.career.selected=int.Parse(Arg("-dustCar","0"));g.career.garage|=1<<g.career.selected;
                g.prefs.quality=int.Parse(Arg("-dustQuality","2"));g.prefs.limit=-1;
                g.Generate();g.StartRun();steer=true;
                Save($"Start stage ghost={g.reference.Available} previousBest={g.run.previousBest:F2} first={g.road.First}");
                int seconds=int.Parse(Arg("-dustLength","55"));
                yield return new WaitForSecondsRealtime(3);
                start=Time.realtimeSinceStartup;
                int gc=System.GC.CollectionCount(0);
                record=true;
                while(g.page==Page.Race && Time.realtimeSinceStartup-start<seconds){
                    var run=g.run;
                    if(n++%250==0)Save($"at {g.loc.distance:F1} m, {g.car.speed*3.6f:F1} km/h, angle {g.car.angle:F1}, lateral {g.loc.offset:F1} m, impacts {run.crashes}");
                    if(Abs(g.loc.offset)>g.loc.half)off+=Time.unscaledDeltaTime;
                    if(g.car.planted==0)air++;
                    drift=Max(drift,Abs(g.car.angle));
                    if(run.blocked>2.1f)g.Recover();
                    if(Time.timeScale==0)break;
                    yield return null;
                }
                record=false;
                double duration=Time.realtimeSinceStartup-start;
                frames.Sort();
                float pct(float t)=>frames[Min(frames.Count-1,(int)(frames.Count*t))];
                Save($"RESULT {Screen.width}x{Screen.height} quality={g.prefs.quality} duration={duration:F2}s frames={frames.Count} rendered={rendered} mean={frames.Count/duration:F1}fps p50={pct(.50f):F2}ms p95={pct(.95f):F2}ms p99={pct(.99f):F2}ms worst={pct(1):F2}ms >16.67ms={frames.FindAll(t=>t>16.667f).Count} gc={System.GC.CollectionCount(0)-gc}");
                Save($"distance={g.loc.distance:F1}m time={g.run.seconds:F2}s gates={g.run.gates} crashes={g.run.crashes} recovery={g.run.recoveries} airframes={air} peakDrift={drift:F1} offroad={off:F2}s streamed={g.road.streamed} finish={g.run.done}");
            }
            if(g.reference!=null) Save($"Replay ghost={g.reference.Available} delta={g.reference.delta:F2} PB={g.run.personalBest}");
            Save($"Audio end playing={channel.isPlaying} t={channel.time:F2}");
            g.Save();
            yield return new WaitForSecondsRealtime(.7f);
            Save("COMPLETE");
            Application.Quit();
        }
        void LateUpdate(){
            if(!lens)return;
            Canvas.ForceUpdateCanvases();
            lens.Render();
            if(record)frames.Add(Time.unscaledDeltaTime*1000);
        }
    }
}
#endif
