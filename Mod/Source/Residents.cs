using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    // A short, bounded memory of the most recent participants. No native
    // professions or actor stats are changed to assign a shift.
    public sealed class Neighbour
    {
        public long Id;
        public int Tired,Learned,Jobs,Last,Off,LastShop,LastClass,LastMeal;
        public int Fatigue(int now){return Math.Max(0,Tired-Math.Max(0,now-Last)/8);}
        public void Finish(int kind,bool staff,int now){
            int before=Fatigue(now);
            Last=now;Off=now+(staff?6:8);
            if(staff){Jobs++;Tired=Math.Min(100,before+32);return;}
            if(kind==CivicPlan.Market)LastShop=now;
            if(kind==CivicPlan.School){LastClass=now;Learned=Math.Min(12,Learned+1);}
            if(kind==CivicPlan.Granary)LastMeal=now;
            Tired=kind==CivicPlan.Housing?0:kind==CivicPlan.Granary?Math.Max(0,before-25):Math.Min(100,before+8);
        }
    }
    public sealed class Appointment
    {
        public long Guest,Staff,Building;
        public int Kind,Start,Work;
        public bool Contains(long id){return id>0&&(id==Guest||id==Staff);}
        public int Duration(){return Kind==CivicPlan.School?4:Kind==CivicPlan.Market?2:3;}
        // A service takes consecutive rounds at the same venue. This also
        // prevents a save during the walk from awarding a completed visit.
        public bool Arrive(bool client,bool worker){
            Work=client&&(Staff==0||worker)?Work+1:0;
            return Work>=Duration();
        }
    }
    public sealed class DailyLife
    {
        public const int Limit=36;
        public static readonly string[] Roles={"休憩","仓管员","商贩","教师","医师"};
        public static readonly string[] Tasks={"休息","领粮","购物","求学","就诊"};
        public List<Neighbour> Recent=new List<Neighbour>();
        public List<Appointment> Active=new List<Appointment>();
        public int[] Finished=new int[5];
        public int Cancelled,Healing;
        public string News="等待居民到访";
        public Neighbour Find(long id){return Recent.Find(p=>p.Id==id);}
        public bool NeedsBreak(long id,int now){
            var p=Find(id);return p!=null&&(p.Off>now||p.Fatigue(now)>=70);
        }
        public void Labour(long id,int tick){
            if(id<=0)return;
            var p=Touch(id);p.Tired=Math.Min(100,p.Fatigue(tick)+17);
            p.Last=tick;p.Jobs++;p.Off=tick+2;
        }
        public bool Busy(long id){
            if(id<=0)return false;
            foreach(var a in Active)if(a.Contains(id))return true;
            return false;
        }
        public Neighbour Touch(long id){
            var person=Find(id);
            if(person!=null)Recent.Remove(person);
            else person=new Neighbour{Id=id};
            if(Recent.Count>=Limit){
                int index=Recent.FindIndex(p=>!Busy(p.Id));
                Recent.RemoveAt(index);
            }
            Recent.Add(person);return person;
        }
        public int Places(int pop,int urban){return Math.Min(5,1+pop/22+urban/5);}
        public int Occupied(){
            int n=0;foreach(var a in Active)n+=a.Staff==0?1:2;
            return n;
        }
        public bool Book(int kind,long guest,long staff,long site,int tick){
            if(kind<0||kind>4||guest<=0||staff<0||staff==guest||Busy(guest)||Busy(staff)||
               Active.Exists(a=>a.Kind==kind)||site<0||kind!=CivicPlan.Housing&&(staff==0||site==0))return false;
            Active.Add(new Appointment{Kind=kind,Guest=guest,Staff=staff,Building=site,Start=tick});
            return true;
        }
        public void Close(Appointment a,bool served,int tick){
            if(!Active.Remove(a))return;
            if(!served){Cancelled++;return;}
            Finished[a.Kind]++;
            Touch(a.Guest).Finish(a.Kind,false,tick);
            if(a.Staff>0)Touch(a.Staff).Finish(a.Kind,true,tick);
        }
        public void Interrupt(){
            Cancelled+=Active.Count;Active.Clear();
        }
        public void Transfer(){
            Interrupt();Recent.Clear();News="城市易主 · 重新安排值班";
        }
        // Triage first; otherwise residents weigh fatigue, distance, previous
        // errands and their own timetable. A recently served need cools down.
        public static int Desire(Neighbour p,long id,int kind,int tick,int hp,int distance){
            if(p!=null&&tick<p.Off&&!(kind==CivicPlan.Clinic&&hp<60))return -1;
            int fatigue=p?.Fatigue(tick)??0;
            int score=(int)((id*13+tick/6+kind*17)%23)-Math.Min(32,distance);
            switch(kind){
                case CivicPlan.Clinic:return hp>=100?-1:180+100-hp+score;
                case CivicPlan.Housing:return score+12+fatigue+(hp<90?25:0);
                case CivicPlan.Granary:
                    if(p!=null&&p.LastMeal>0&&tick-p.LastMeal<36)return -1;
                    return score+27+fatigue/3;
                case CivicPlan.Market:
                    if(p!=null&&p.LastShop>0&&tick-p.LastShop<40)return -1;
                    return score+38;
                case CivicPlan.School:
                    if(p!=null&&p.LastClass>0&&tick-p.LastClass<46)return -1;
                    return score+37-(p?.Learned??0)*2;
            }
            return -1;
        }
        public static int Aptitude(Neighbour p,long id,int kind,int tick,int hp,int distance){
            if(hp<75||p!=null&&(tick<p.Off||p.Fatigue(tick)>=60))return -1;
            return 42-Math.Min(36,distance*2)+(id%4==kind-1?14:0)+
                (p?.Learned??0)*(kind>=3?3:1)-(p?.Fatigue(tick)??0)/3;
        }
        public bool Valid(){
            if(Recent==null||Active==null||Finished==null||Finished.Length!=5||
               Recent.Count>Limit||Active.Count>5||Cancelled<0||Healing<0||Array.Exists(Finished,n=>n<0))return false;
            var ids=new HashSet<long>();
            foreach(var p in Recent)if(p==null||p.Id<=0||!ids.Add(p.Id)||p.Tired<0||p.Tired>100||
                p.Learned<0||p.Learned>12||p.Last<0||p.Off<0)return false;
            ids.Clear();int mask=0;
            foreach(var a in Active){
                if(a==null||a.Kind<0||a.Kind>4||a.Guest<=0||!ids.Add(a.Guest)||a.Staff<0||
                    a.Staff!=0&&!ids.Add(a.Staff)||a.Building<0||a.Work<0||a.Work>=a.Duration()||
                    a.Start<0||(mask&(1<<a.Kind))!=0||a.Kind!=CivicPlan.Housing&&(a.Staff==0||a.Building==0))return false;
                mask|=1<<a.Kind;
            }
            return true;
        }
    }
}
