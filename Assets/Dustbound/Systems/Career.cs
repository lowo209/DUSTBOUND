using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Dustbound
{
    [Serializable]
    public sealed class Preferences
    {
        public int quality=2,limit=120,resolution=0,camera,screen;
        public float steering=1,deadZone=.12f,assist=.75f,fov=56,volume=.72f,music=.37f,effects=.83f;
        public bool damage,notes=true;
    }
    [Serializable]
    public sealed class Record { public string key; public float seconds; public int medal; }

    [Serializable]
    public sealed class Career
    {
        public int version=1,selected,garage=1,credits=400,earned,badges,stages,gold,cleanStages;
        public int bestScore,bestDriftScore;
        public float odometer,endless,fastest,longest;
        public float[] driven=new float[6], regions=new float[5];
        public Outfit[] outfits=new Outfit[6];
        public List<Record> records=new List<Record>();
        public Preferences options=new Preferences();
        public Itinerary route=new Itinerary();
        public static string FileName=>Path.Combine(Application.persistentDataPath,Application.isEditor?"workshop.json":"career.json");
        public static readonly string[] Titles={"Full throttle","Sideways","Clean sheet","Top step","Long way home","Postcards"};
        public static readonly string[] Goals={"Reach 140 km/h","Hold a drift for 3 seconds","Finish a clean timed stage","Win a gold medal","Drive 25 km in Endless Rally","Drive 1 km in every region"};
        public static readonly int[] Reward={220,350,480,750,1200,900};
        public bool Own(int id)=>(garage&(1<<id))!=0;
        public bool Done(int n)=>(badges&(1<<n))!=0;
        public int Favourite {
            get {
                int best=0;
                for(int i=1;i<driven.Length;i++) if(driven[i]>driven[best])best=i;
                return best;
            }
        }
        public bool Buy(int cost) {
            if(cost<0 || credits<cost)return false;
            credits-=cost;return true;
        }
        public void Earn(int amount){if(amount>0){credits+=amount;earned+=amount;}}
        public int CheckGoals() {
            int finished=-1;
            for(int i=0;i<6;i++) {
                if(Done(i))continue;
                bool won=i switch {
                    0=>fastest>=140,1=>longest>=3,2=>cleanStages>0,3=>gold>0,4=>endless>=25000,
                    _=>regions[0]>=1000&&regions[1]>=1000&&regions[2]>=1000&&regions[3]>=1000&&regions[4]>=1000
                };
                if(!won)continue;
                finished=i;badges|=1<<i;Earn(Reward[i]);
                if(i==1||i==3||i==5) foreach(var v in outfits) v.ownedPaint|=1<<(i==1?8:i==3?9:7);
            }
            return finished;
        }
        public static string CourseKey(Itinerary plan) => $"{plan.seed}.{(int)plan.profile}.{(int)plan.start}.{(int)plan.weather}.{(plan.tour?1:0)}";
        public Record Best(Itinerary plan) {
            var key=CourseKey(plan);return records.Find(r=>r.key==key);
        }
        public bool Complete(Itinerary plan,float time,int medal,bool clean) {
            stages++; if(medal==3)gold++; if(clean)cleanStages++;
            var record=Best(plan);
            if(record!=null&&record.seconds<=time)return false;
            if(record==null){record=new Record{key=CourseKey(plan)};records.Add(record);}
            record.seconds=time;record.medal=medal;return true;
        }
        public static Career Fresh() {
            var c=new Career();
            int[] paints={0,3,2,1,3,2};
            for(int i=0;i<6;i++)c.outfits[i]=new Outfit{paint=paints[i],number=27+i*9,pattern=i==0?1:1,spoiler=i==1?0:1,wheel=i%2};
            return c;
        }
        public static Career Load(string file) {
            foreach(string path in new[]{file,file+".bak"}) {
                try{
                    if(!File.Exists(path))continue;
                    var c=JsonUtility.FromJson<Career>(File.ReadAllText(path));
                    if(c==null||c.version!=1||c.outfits?.Length!=6||c.driven?.Length!=6||c.regions?.Length!=5||
                       c.selected<0||c.selected>5||!c.Own(c.selected)||c.options==null||c.route==null) continue;
                    bool valid=true;
                    foreach(var v in c.outfits) if(v==null || v.paint<0 || v.paint>=Outfit.Colours.Length || v.number<0||v.number>99) valid=false;
                    if(valid)return c;
                }catch(Exception e){Debug.LogWarning("Cannot read rally profile: "+e.Message);}
            }
            return Fresh();
        }
        public bool Save(string file) {
            try {
                string tmp=file+".new";
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(tmp,JsonUtility.ToJson(this,true));
                if(File.Exists(file))File.Replace(tmp,file,file+".bak");
                else File.Move(tmp,file);
                return true;
            } catch(Exception e){Debug.LogWarning("Profile save failed: "+e.Message);return false;}
        }
    }
}
