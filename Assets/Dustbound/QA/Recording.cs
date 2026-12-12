#if DUSTBOUND_QA
using UnityEngine;
using Unity.Collections;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Driver
    {
        int trick=-1,turnSign;
        float slideTime,handTime,inward,catchSteer,entrySpeed;
        static int Value(string key,int fallback)=>int.Parse(Arg("-dust"+key,fallback.ToString()));
        int channelCount;
        FileStream soundtrack;
        Texture2D frame;
        byte[] raw;
        int fps;
        IEnumerator RecordSequence(){
            bool film=mode=="film";
            int cam=Value("Cam",0), section=Value("Start",0), duration=Value("Length",10);
            fps=Value("Fps",60);
            int captureAt=Value("At",0),warm=Value("Warm",0);
            g.plan.mode=(EventType)Value("Mode",0);
            g.plan.seed=Value("Seed",4317);
            g.plan.profile=(Route)Value("Profile",1);
            g.plan.weather=(Weather)Value("Weather",0);
            g.plan.start=(Biome)Value("Biome",0);
            g.plan.light=(Sun)Value("Light",0);
            g.career.selected=Value("Car",1);
            g.prefs.quality=2;g.prefs.limit=-1;g.prefs.camera=cam;
            g.prefs.damage=true;
            g.prefs.notes=Value("Notes",1)==1;
            g.career.odometer=1234;
            g.career.garage=63;g.career.outfits[g.career.selected].paint=Value("Paint",g.career.outfits[g.career.selected].paint);
            g.plan.tour=Value("Tour",1)==1;
            trick=Value("Slide",-1);
            turnSign=g.plan.Heading(trick+45)>g.plan.Heading(trick)?1:-1;
            handTime=Value("Hand",34)*.01f;
            inward=Value("In",82)*.01f;
            catchSteer=Value("Catch",28)*.01f;
            entrySpeed=Value("Speed",19);
            if(film||mode=="drift")Time.captureFramerate=fps;
            g.Generate();g.StartRun();steer=true;
            if(section>0){
                for(int s=96;s<section;s+=96)g.road.Stream(s,g.road.Get(s).p,2);
                g.ResetAt(section);
            }
            if(g.reference!=null)Save($"Ghost available={g.reference.Available} previous={g.run.previousBest:F2}");
            float before=g.run.seconds;
            while((g.loc.distance<captureAt||g.run.seconds<warm)&&g.run.seconds-before<150)yield return null;
            var song=GameObject.Find("Wayward").GetComponent<AudioSource>();
            if(film){
                frame=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
                soundtrack=new FileStream(Path.Combine(Folder,"sound.f32"),FileMode.Create,FileAccess.Write);
                channelCount=AudioSettings.speakerMode.ChannelCount();
                Save("Audio "+AudioSettings.outputSampleRate+" x "+channelCount+" st="+AudioRenderer.Start());
                song.time=Value("MusicTime",10);g.prefs.music=Value("Music",60)*.01f;
            }
            int shifts=g.road.shifts;
            var region=g.plan.Region(0);
            float maxGap=0,peakStep=0;
            Vector3 prevCam=lens.transform.position-g.car.transform.position;
            float t0=g.run.seconds;
            int k=0;
            var eof=new WaitForEndOfFrame();
            while(film?k<duration*fps:g.page==Page.Race && g.run.seconds<t0+duration){
                yield return eof;
                if(film){
                    var old=RenderTexture.active;RenderTexture.active=buffer;
                    frame.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0,false);
                    RenderTexture.active=old;
                    File.WriteAllBytes(Path.Combine(Folder,"shot"+k.ToString("D5")+".jpg"),frame.EncodeToJPG(96));
                    int count=AudioRenderer.GetSampleCountForCaptureFrame()*channelCount;
                    var audio=new NativeArray<float>(count,Allocator.Temp);
                    AudioRenderer.Render(audio);
                    if(count>0) {
                        if(raw==null||raw.Length<count*4)raw=new byte[count*4];
                        System.Buffer.BlockCopy(audio.ToArray(),0,raw,0,count*4);
                        soundtrack.Write(raw,0,count*4);
                    }
                    audio.Dispose();
                }
                drift=Max(drift,Abs(g.car.angle));if(g.car.planted==0)air++;
                if(Abs(g.loc.offset)>g.loc.half)off+=Time.deltaTime;
                if(g.run.blocked>2.1f && !film)g.Recover();
                if(g.page==Page.Results && k%30==0)Save($"Finish frame {k} time={g.run.seconds} medal={g.run.medal}");
                var cameraRel=lens.transform.position-g.car.transform.position;
                float camStep=(cameraRel-prevCam).magnitude;
                peakStep=Max(peakStep,camStep);maxGap=Max(maxGap,cameraRel.magnitude);
                if(shifts!=g.road.shifts) {
                    shifts=g.road.shifts;
                    Save($"Origin {shifts} at {g.loc.distance:F1} planted={g.car.planted} gap={cameraRel.magnitude:F3} change={camStep:F3}");
                }
                prevCam=cameraRel;
                var area=g.plan.Region((int)g.loc.distance);
                if(region!=area){region=area;Save($"Tour {area} {g.loc.distance:F1} count={g.road.Count} ms={System.GC.GetTotalMemory(false)/1048576d:F1}");}
                if(k%Max(1,duration>=100?fps*4:fps/6)==0)Save($"t={g.run.seconds-t0:F2} {k} s={g.loc.distance:F1} v={g.car.speed*3.6f:F1} x={g.loc.offset:F1} slip={g.car.angle:F1} turn={g.car.steer:F2} h={g.car.hand:F1} planted={g.car.planted} damage={g.car.damage:F2} prog={g.run.Total} ghost={g.reference?.Visible} delta={g.reference?.delta:F2}");
                k++;
            }
            if(film){
                AudioRenderer.Stop();soundtrack.Dispose();Destroy(frame);
            }
            Time.captureFramerate=0;
            Save($"Route shifts={shifts}, sectors={g.road.Count}, builds={g.road.streamed}, max camera distance={maxGap:F2}, peak rel. camera step={peakStep:F2}");
            Save($"FINAL {k} frames: peak={drift:F1} slide={g.run.highestDrift:F2} bank={g.run.style:F1} hits={g.run.crashes} damage={g.car.damage:F2} recovery={g.run.recoveries} airframes={air} off={off:F2}s s={g.loc.distance:F1}");
        }
    }
}
#endif
