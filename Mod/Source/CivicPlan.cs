using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public sealed class CivicSite
    {
        public int Tile,Level,Style;
        public long Id;
        public int Frame(){return Style*10+Level-1;}
    }
    public sealed class CivicPlan
    {
        public const int Housing=0,Granary=1,Market=2,School=3,Clinic=4;
        public static readonly string[] Names={"民居院落","粮仓","集市","学堂","诊所"};
        public static readonly int[] Axis={TownLife.Urban,TownLife.Farm,TownLife.Trade,TownLife.School,TownLife.Health};
        public static readonly int[] Residents={5,6,9,12,15};
        public CivicSite[] Lots=new CivicSite[5];
        public int Job=-1,Plot,Done,Delay,Wood,Parts,Served;
        public string Status="等待勘察";
        [JsonIgnore] public long Worker;
        [JsonIgnore] public int Lease;
        public int Tier(int kind){return Lots[kind]?.Level??0;}
        public int Count(){
            int n=0;foreach(var lot in Lots)if(lot!=null)n++;return n;
        }
        public bool Valid(){
            if(Lots==null||Lots.Length!=5||Job< -1||Job>=5||Done<0||Done>5||Delay<0||Delay>80||
               Wood<0||Parts<0||Served<0||Job<0&&Done!=0)return false;
            for(int i=0;i<5;i++){
                var p=Lots[i];if(p==null)continue;
                if(p.Id<=0||p.Level<1||p.Level>10||p.Style<0||p.Style>3)return false;
                for(int j=0;j<i;j++)if(Lots[j]!=null&&(Lots[j].Id==p.Id||Lots[j].Tile==p.Tile))return false;
            }
            return true;
        }
        public int Limit(TownLife t,int kind){
            if(t.Population<Residents[kind])return 0;
            return Math.Min(t.Era(),t.Level(Axis[kind]));
        }
        public static int Timber(int level){return level==1?2:1;}
        public static int Components(int level){return level>=7?1:0;}
        public static int Visits(int level){return level==1?3:level>=7?4:2;}
        public bool Funded(int kind,int wood,int parts){
            int level=Tier(kind)+1;
            return wood>=6+Timber(level)&&(Components(level)==0||parts>1);
        }
        public int Select(TownLife t,int wood,int parts){
            int best=int.MinValue,chosen=-1;bool shortage=false;
            for(int i=0;i<5;i++){
                int n=Tier(i);
                if(Limit(t,i)<=n)continue;
                if(!Funded(i,wood,parts)){shortage=true;continue;}
                int score=100-n*14-i+t.Living.Need(i);
                if(i==Granary&&t.Shock>0||i==Market&&t.Survey.Port||i==Clinic&&t.Shock>0)score+=6;
                score+=TownLife.Affinity(t.Survey.Family,Axis[i])*3;
                if(score>best){best=score;chosen=i;}
            }
            if(chosen<0)Status=shortage?"材料不足 · 保留 6 木及 1 器件":"等待人口或本地技术";
            return chosen;
        }
        public void Stop(string note,int wait){
            Worker=0;Lease=Done=Plot=0;Job=-1;Delay=wait;Status=note;
        }
        public void Lost(TownLife t,int kind){
            if(Lots[kind]==null)return;
            Lots[kind]=null;
            t.Score[Axis[kind]]=Math.Max(0,t.Score[Axis[kind]]-5);
            t.Shock=Math.Min(100,t.Shock+8);t.Event=Names[kind]+"损毁";
            if(Job==kind||Job<0)Stop(t.Event+" · 等待重建",24);
        }
        // Settlement is separate from labour: a failed native placement
        // leaves no debit and can never replace another building.
        public bool Complete(long id,int style){
            if(Job<0||id<=0||style<0||style>3)return false;
            var old=Lots[Job];int next=Tier(Job)+1;
            if(next>10||Done<Visits(next)||old!=null&&(id!=old.Id||Plot!=old.Tile))return false;
            Lots[Job]=new CivicSite{Tile=Plot,Id=id,Level=next,Style=style};
            Wood+=Timber(next);Parts+=Components(next);
            Stop(Names[Job]+(next==1?"落成":"改建至 "+Knowledge.Ages[next-1]),8);
            return true;
        }
    }
}
