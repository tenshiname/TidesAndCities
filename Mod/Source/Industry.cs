using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public sealed class Works
    {
        public static readonly string[] Names={"工地","石器棚","木作坊","铸模场","锻铁铺","齿轮工坊","机巧工场","蒸汽机厂","电机车间","自动化产线","聚变合成塔"};
        public long City;
        public int Tools,ToolJob=-1;
        public int Received,Sent,Batches,Recycled;
        public bool Relocating;
        public int X=-1,Y=-1,Tier,Build,Blanks,Parts,Made,Spent,Timber,Next;
        [JsonIgnore] public long Worker;
        [JsonIgnore] public int Lease,Survey;
        [JsonIgnore] public string Status="勘察地块";
        public int Labour(){return 2+Tier/4;}
        public int Limit(){return 6+Tier*2;}
        public bool Valid()
        {
            return Tier>=0&&Tier<=10&&Build>=0&&Build<Labour()&&Blanks>=0&&Blanks<=10&&
                Parts>=0&&Parts<=Limit()&&Spent>=0&&Made>=0&&Sent>=0&&Received>=0&&Batches>=0&&Recycled>=0&&
                (long)Made+Received-Sent-Spent==Parts&&Timber>=0&&Next>=0;
        }
        public bool Spend(int count=1)
        {
            if(count<1||Parts<count)return false;
            Parts-=count;Spent+=count;return true;
        }
        public int Reserve(Realm r){return (r.Law==0?8:5)-(r.Has(Art.Camp)?2:0);}
        public int RequiredVisits(Realm r){return Labour()-(r.Has(Art.Modular)?1:0);}
        public void Renew(Realm r,int day)
        {
            if(Tier<=0||Blanks>=8)return;
            if(r.Has(Art.Orchard)&&day%(r.Has(Art.Tree)?15:45)==0){Blanks++;Status="林圃育材";}
            if(!r.Has(Art.Recycle))Recycled=Spent/4;
            else if(Blanks<8&&Recycled<Spent/4){Recycled++;Blanks++;Status="回炉再用";}
        }
        // Timber is withdrawn only on the final visit, after validating workers and stock again.
        public int WoodNeed(Realm r,int wood)
        {
            if(Tier<r.Tech[1]&&wood>Reserve(r))return 1;
            if(Tier>0&&Blanks>0&&Parts<Limit())return 0;
            if(Tier>0&&Parts>=Limit())return -2;
            return wood>Reserve(r)&&Tier>0?1:-1;
        }
        public void Visit(Realm r,int wood)
        {
            if(r.Tick<Next||WoodNeed(r,wood)<0)return;
            Next=r.Tick+4;
            r.Lineage.Inspire(0);
            if(Tier<r.Tech[1]&&wood>Reserve(r))
            {
                if(r.Has(Art.Wedge))Next=r.Tick+2;
                if(++Build<RequiredVisits(r)){Status="施工中";return;}
                Build=0;Tier++;Timber++;Status="建成 "+Names[Tier];
                r.Note="城 "+City+" · "+Status;return;
            }
            if(Blanks==0)
            {
                Timber++;Blanks=3+Tier/3+(r.Special(0)?2:0)+(r.Has(Art.Sprout)?1:0);Status="开料";return;
            }
            Blanks--;
            Batches++;
            int yield=(r.Special(6)?2:1)+(r.Has(Art.Line)&&Batches%3==0?1:0)+(r.Has(Art.Forge)?1:0)
                +(r.Has(Art.Foundry)&&r.Mobilized&&Batches%2==0?1:0);
            int output=Math.Min(Limit()-Parts,yield);
            Parts+=output;Made+=output;
            if(r.Special(3))r.Lessons=Math.Min(12,r.Lessons+4);
            if(r.Has(Art.Rune))r.Lessons=Math.Min(12,r.Lessons+3);
            int speed=r.Has(Art.Hypha)?3:r.Has(Art.Hammer)?4:r.Has(Art.March)&&r.Mobilized?5:0;
            var local=r.DistrictLife(City);
            if(local!=null)speed+=(local.Level(TownLife.Industry)+local.Level(TownLife.Power))/5;
            Next=r.Tick+Math.Max(5,21-Tier-(r.Law==1?4:0)-speed);
            Status="器件 +"+output;
        }
        public int Tool(Realm r)
        {
            if((r.Law!=1&&Parts<3)||!Spend())return 0;
            return r.Special(4)||r.Has(Art.Gears)?2:1;
        }
        public int Fitting(Realm r)
        {
            if((r.Law!=2&&Parts<3)||!Spend())return 0;
            return (r.Law==2?2:1)+(r.Special(2)?2:0)+(r.Has(Art.Slip)?2:0);
        }
        public bool Patch(Realm r,Fort f)
        {
            if(f==null||f.Hp==null||f.Rest<=0||Parts<2||!r.Special(7))return false;
            for(int i=0;i<f.Hp.Length;i++)
                if(f.Hp[i]>0&&f.Hp[i]<f.Strength(i))
                {
                    Spend(2);f.Hp[i]=Math.Min(f.Strength(i),f.Hp[i]+6);return true;
                }
            return false;
        }
    }

    public sealed partial class Realm
    {
        public static readonly string[] Laws={"乡社互济","营造行会","港务商会"};
        public static readonly string[] LawText={"保留 8 木材，优先照护伤员，每次恢复 6 点","保留 5 木材，缩短加工周期，筑墙优先用器件","保留 5 木材，船台优先用器件，额外推进 2 工时"};
        public static readonly int[] Required={3,6,9},Price={3,6,12};
        public static readonly string[] Patents={"榫接开料","夯土模架","搭接船板","活字工谱","预制棱堡","联合船台","柔性制造","应急抢修网","智能干船坞"};
        public static readonly string[] PatentText={"每根木料多出 2 坯","隔次用工具筑墙省 1 木","船用器件额外提速 2 工时",
            "每批器件附带 4 轮授课","用工具可当场完成一道工序","船坞 +1（限4），设计预算 +12",
            "每坯可出 2 件","遇袭消耗 2 件修复 6 耐久","靠港消耗 1 件抢修轮机与漏水"};
        public int Law,Edict=-1,Review,LastTrial=-60;
        public string Mandate="待议";
        public int[] Licensed={-1,-1,-1},Pledge={-1,-1,-1},Trials=new int[3];
        public List<Works> Shops=new List<Works>();
        public bool Special(int id){return Licensed[id/3]==id%3;}
        public void CheckIndustry()
        {
            if(Edict< -1||Edict>2||Law<0||Law>2||Shops==null||Trials==null||Trials.Length!=3||
               Licensed==null||Licensed.Length!=3||Pledge==null||Pledge.Length!=3)throw new FormatException("Industry");
            for(int i=0;i<3;i++)
                if(Trials[i]<0||Trials[i]>Price[i]||Licensed[i]< -1||Licensed[i]>2||
                   (Licensed[i]>=0)!=(Trials[i]==Price[i])||Pledge[i]< -1||Pledge[i]>2)
                    throw new FormatException("National design");
            var seen=new HashSet<long>();
            foreach(var b in Shops)if(b==null||!b.Valid()||!seen.Add(b.City))throw new FormatException("Workshop");
        }
        public void Govern(bool hungry,bool war,bool coast,int ports=1,int food=100,int pop=40)
        {
            if(Edict>=0){Law=Edict;Mandate="手动指定";return;}
            if(Tick<Review&&!(Law==2&&!coast))return;
            Review=Tick+60;
            int gap=0,expansion=0;
            foreach(var f in Forts)if(f.Hp!=null)
                for(int j=0;j<f.Hp.Length;j++)
                {
                    if(f.Tier[j]==0)expansion++;
                    else if(f.Hp[j]==0)gap++;
                }
            if(hungry){Law=0;Mandate="粮食告急";return;}
            if(war||gap>0){Law=1;Mandate=gap>0?"修复缺口":"战时筑防";return;}
            int tradition=(int)((ulong)Owner%3);
            int relief=(pop<32?5:1)+(food<pop?6:0)+(tradition==0?4:0);
            int build=1+Math.Min(5,expansion)+(tradition==1?4:0);
            bool busy=Order!=null&&Order.Work>0;
            int sea=coast?2+Math.Min(3,ports-1)*3+(busy?4:0)+(tradition==2?4:0):-1;
            if(relief>=build&&relief>=sea){Law=0;Mandate=food<pop?"粮储偏低":pop<32?"小城休养":"乡社传统";}
            else if(build>=sea){Law=1;Mandate=expansion>0?"城防扩建":"工匠传统";}
            else {Law=2;Mandate=busy?"船台在建":ports>1?"多港贸易":"海运传统";}
        }
        public int Choice(int row,bool coast)
        {
            if(Licensed[row]>=0)return Licensed[row];
            if(Pledge[row]>=0)return Pledge[row];
            if(Law==2&&(!coast||Tech[5]<Required[row]))return (int)((ulong)Owner%2);
            return Law;
        }
        public int FirstOpen()
        {
            for(int i=0;i<3;i++)if(Licensed[i]<0)return i;
            return -1;
        }
        // Trials are common prototypes for a tier. One national contribution per game year.
        public bool Invest(Works b,bool coast)
        {
            int row=FirstOpen();
            if(row<0||Tick-LastTrial<(Has(Art.Assembly)?45:60)||b.Parts<2||b.Tier<Required[row]||Tech[3]<Required[row])return false;
            int branch=Choice(row,coast);
            if(branch==2&&(!coast||Tech[5]<Required[row]))return false;
            b.Spend();LastTrial=Tick;Trials[row]++;
            if(Trials[row]==Price[row])
            {
                Licensed[row]=branch;Note="国家专长 · "+Patents[3*row+branch];
            }
            return true;
        }
    }
}
