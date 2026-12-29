using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public struct TownSurvey
    {
        public int Population,Buildings,Workshop,Wood,Parts,Family,Organization;
        public bool Fed,Attack,Port,Blockade,Capital;
    }
    public sealed class TownLife
    {
        public const int Farm=0,Industry=1,Trade=2,School=3,Road=4,Health=5,Urban=6,Power=7;
        public static readonly string[] Names={"农业","工业","商业","教育","基建","卫生","城市化","能源"};
        public static readonly string[] Focus={"商贸与城建","农林与医护","工造与动力","工造与道路","多元发展"};
        public static readonly string[] Form={"原始聚落","农耕村庄","青铜城邦","古典城镇","行会城镇","商贸城市","工业城市","电气都市","信息都市","未来都市"};
        public static readonly int[] Branch={0,1,2,3,3,2,2,1};
        public long City;
        public CivicPlan Plan=new CivicPlan();
        public TradePost Market=new TradePost();
        public Production Output=new Production();
        public Province Office=new Province();
        public Prosperity Living=new Prosperity();
        public Movement Migration=new Movement();
        public DailyLife Residents=new DailyLife();
        public int[] Score=new int[8];
        public int Peak=1,Population,Buildings,LastShop,Shock,Visits,Project=-1;
        public string Note="等待首次勘察",Event="新聚落";
        [JsonIgnore] public bool Overseen;
        [JsonIgnore] public long Worker;
        [JsonIgnore] public int Lease;
        [JsonIgnore] public TownSurvey Survey;
        public bool Valid(){
            return City>=0&&Office!=null&&Office.Valid()&&Plan!=null&&Plan.Valid()&&Residents!=null&&Residents.Valid()&&Output!=null&&Output.Valid()&&Market!=null&&Market.Valid(City)&&Migration!=null&&Migration.Valid(City)&&Living!=null&&Living.Valid()&&Score!=null&&Score.Length==8&&Array.TrueForAll(Score,v=>v>=0&&v<=100)&&
                Peak>=1&&Peak<=10&&Population>=0&&Buildings>=0&&LastShop>=0&&LastShop<=10&&
                Shock>=0&&Shock<=100&&Project>=-1&&Project<8&&Visits>=0;
        }
        public int Level(int i){return Score[i]/10;}
        public int Era(){
            for(int n=10;n>1;n--){
                int count=0;for(int i=0;i<8;i++)if(Score[i]>=n*10)count++;
                if(count>=5)return n;
            }
            return 1;
        }
        public int LocalLife(int known){
            // A new social activity needs two of the three civic services.
            var t=Level(Trade);var h=Level(Health);var u=Level(Urban);
            return Math.Min(known,t+h+u-Math.Max(t,Math.Max(h,u))-Math.Min(t,Math.Min(h,u)));
        }
        public static int Affinity(int family,int i){
            if(family==0&&(i==Trade||i==Urban)||family==1&&(i==Farm||i==Health)||
                family==2&&(i==Industry||i==Power)||family==3&&(i==Industry||i==Road))return 1;
            return 0;
        }
        public static int Horizon(int[] tech){
            // Culture is a knowledge ceiling, not a forced world age.
            // A navy is never a prerequisite for an inland civilization.
            for(int n=10;n>1;n--){
                int count=0;for(int i=0;i<4;i++)if(tech[i]>=n)count++;
                if(count>=3)return n;
            }
            return 1;
        }
        public void Observe(TownSurvey s){
            Survey=s;
            int loss=0;string reason=null;
            if(Population>=8&&s.Population*4<Population*3){
                loss+=8;reason="人口流失";Damage(Urban,7);Damage(School,4);
            }
            if(Buildings>=4&&s.Buildings*4<Buildings*3){
                loss+=8;reason="建筑损毁";Damage(Road,8);Damage(Health,5);Damage(Urban,6);
            }
            if(LastShop>0&&s.Workshop<LastShop){
                loss+=6;reason="工坊停运";Damage(Industry,6);Damage(Power,6);
            }
            Population=s.Population;Buildings=s.Buildings;LastShop=s.Workshop;
            if(s.Blockade){Damage(Trade,2);reason="港口受阻";loss++;}
            if(!s.Fed){Damage(Health,2);Damage(Urban,1);reason="粮食短缺";loss+=3;}
            if(s.Attack){Damage(Road,2);Damage(Industry,1);Damage(Trade,1);reason="城市遭袭";loss+=5;}
            if(loss>0){
                Shock=Math.Min(100,Shock+loss);Event=reason+" · 优先恢复民生";
            }else if(Shock>0&&s.Population>=4){
                Shock=Math.Max(0,Shock-3-(Plan.Tier(CivicPlan.Housing)>0?1:0));
                if(Shock==0)Event="秩序恢复 · 重启常规建设";
            }
        }
        void Damage(int i,int amount){Score[i]=Math.Max(0,Score[i]-amount);}
        public int Cost(int i){
            int next=Level(i)+1;
            if(next>=5&&(i==Power||i==Industry))return 2;
            if(next>=3&&(i==Road||i==Urban))return 1;
            return 0;
        }
        public string Block(int i,int[] tech){
            int next=Level(i)+1;
            if(next>tech[Branch[i]])return next>10?"已普及":"等待研究";
            if(Survey.Attack)return "避战停工";
            if(!Survey.Fed)return "等待粮食";
            if(Population<4)return "需要 4 名居民";
            if(next>3&&Population<4+(next-3)*2)return "人口不足";
            if(next>3&&Buildings<next-2)return "建筑不足";
            if(i==Trade&&Survey.Blockade)return "港口被封锁";
            if((i==Industry||i==Power)&&next>=2&&Survey.Workshop<next-1)return "工坊需达 "+(next-1)+" 级";
            if(next>=4&&i!=School&&Level(School)<next-2)return "教育需达 "+(next-2)+" 级";
            if(next>=4&&i!=Road&&Level(Road)<next-2)return "基建需达 "+(next-2)+" 级";
            if(next>=8&&i!=Power&&i!=Road&&i!=School&&Level(Power)<next-1)return "能源需达 "+(next-1)+" 级";
            if(Cost(i)==1&&Survey.Wood<=6)return "需 1 木，保留 6 木";
            if(Cost(i)==2&&Survey.Parts<=1)return "需 1 器件，保留 1 件";
            return null;
        }
        public void Choose(int[] tech){
            int best=int.MinValue,pick=-1,waiting=-1;
            string why=null;
            for(int i=0;i<8;i++){
                if(Level(i)>=tech[Branch[i]])continue;
                string reason=Block(i,tech);
                if(reason!=null){
                    if(waiting<0||Score[i]<Score[waiting]){waiting=i;why=reason;}
                    continue;
                }
                int weight=120-Score[i]+Affinity(Survey.Family,i)*6+(i==Project?3:0);
                if(i==Farm)weight+=Living.Need(CivicPlan.Granary);
                if(i==Urban)weight+=Living.Need(CivicPlan.Housing);
                if(Survey.Port&&i==Trade)weight+=5;
                if(Survey.Capital&&i==School)weight+=4;
                if(Shock>0&&(i==Farm||i==Road||i==Health))weight+=24;
                if(i==Power&&Level(Power)<7&&Level(Industry)>=7)weight+=10;
                if(weight>best){best=weight;pick=i;}
            }
            Project=pick;
            Note=pick<0?(waiting<0?"已采用现有民用技术":Names[waiting]+" · "+why):
                Names[pick]+(Shock>0?" · 恢复建设":" · 等待居民");
        }
        public int Work(){
            int i=Project;
            if(i<0)return 0;
            int speed=2+Survey.Organization/4+Level(School)/4+Affinity(Survey.Family,i)
                +(Survey.Capital?1:0)+(Population>=40?1:0);
            if(Shock>0&&Era()<Peak)speed+=2;
            if(Office.Funded)speed++;
            return Math.Min(10-Score[i]%10,speed);
        }
        // Commit only after checking a resident is on site. Spend materials
        // exactly once, on crossing a level boundary; no saved reservations.
        public bool Visit(int[] tech,Func<int,bool> pay){
            int i=Project;
            if(i<0||Block(i,tech)!=null)return false;
            int work=Work(),cost=Cost(i);bool done=(Score[i]+work)%10==0;
            if(done&&cost!=0&&!pay(cost)){Note="材料已被占用";return false;}
            int old=Era();Score[i]+=work;Visits++;
            Note=Names[i]+(done?" · 已采用":" · 推广中");
            int current=Era();Peak=Math.Max(Peak,current);
            if(current>old)Event="发展为"+Form[current-1];
            else if(done)Event=Names[i]+"达到 "+Level(i)+" 级";
            if(done)Project=-1;
            return true;
        }
    }
    public sealed partial class Realm
    {
        public List<TownLife> Towns=new List<TownLife>();
        public TownLife DistrictLife(long id){return Towns.Find(t=>t.City==id);}
        public void CheckTowns(){
            if(Towns==null||Towns.Count>4096)throw new FormatException("Town development");
            var used=new HashSet<long>();
            foreach(var t in Towns)if(t==null||!t.Valid()||!used.Add(t.City))throw new FormatException("Invalid town");
        }
        public int NationalEra(){
            long total=0,weight=0;
            foreach(var t in Towns){
                int n=Math.Max(1,t.Population);total+=(long)n*t.Era();weight+=n;
            }
            int practice=weight==0?1:(int)(total/weight);
            return Math.Max(1,Math.Min(TownLife.Horizon(Tech),(practice*2+Tech[3]+1)/3));
        }
    }
}
