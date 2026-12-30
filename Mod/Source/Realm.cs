using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public sealed class PlanRecord
    {
        public string HullId,Lead;
        public bool Launched;
        public int Revision,Guns,Plate,Drive,Stores;
        public PlanRecord(){}
        public PlanRecord(Blueprint p)
        { Lead=p.Lead; HullId=p.Hull.Type; Revision=p.Revision; Guns=p.Guns; Plate=p.Plate; Drive=p.Drive; Stores=p.Stores; }
        public Blueprint Read(long id)
        {
            Hull h=Array.Find(Yard.Hulls,x=>x.Type==HullId);
            if(h==null||Revision<0||Guns<0||Plate<0||Drive<0||Stores<0||
               Guns>4||Plate>4||Drive>3||Stores>10||Guns+Plate+Drive+Stores>h.Slots)
                throw new FormatException("Invalid design");
            return new Blueprint(new Country(id,10,4,999,0,0,0),h,Revision,Guns,Plate,Drive,Stores);
        }
    }
    public sealed partial class Fort
    {
        public long City;
        public int X,Y,Level,Work,Left,Gate,Right;
        public long Worker;
        public int Lease;
        public int Max(){return Level==0?0:18+Level*12;}
        public int Segment(int x){return x<X-1?Left:x>X+1?Right:Gate;}
        public void Strike(int x,int damage)
        {
            if(x<X-1)Left=Math.Max(0,Left-damage);
            else if(x>X+1)Right=Math.Max(0,Right-damage);
            else Gate=Math.Max(0,Gate-damage);
        }
        public bool Needs(int tech){return Level<tech||Left<Max()||Gate<Max()||Right<Max();}
        public void Build(int tech)
        {
            if(!Needs(tech)||tech<2)return;
            Work++;
            if(Work<3)return;
            Work=0;
            if(Level<tech)Level=Level==0?2:Level+1;
            if(Gate<Max())Gate=Max();
            else if(Left<Max())Left=Max();
            else if(Right<Max())Right=Max();
        }
    }
    public sealed class Vessel
    {
        public long Id,Home;
        public bool NavalBerth;
        public int Class,Number,Ammo,Cooldown,Fire,Leak,Engine,Sorties,Retrofit;
        public string CallSign,PreviousName;
        public bool AwaitingName;
        public List<string> Log=new List<string>();
        public int Hits,Sunk;
        public int Jammed;
        public int Defence;
        [JsonIgnore] public int BowX,BowY,LastX,LastY,RouteX,RouteY,RouteTick;
        [JsonIgnore] public bool Tracked;
        public bool Retreat;
        public string Task="编入舰队";
    }
    public sealed class Project
    {
        public long Port;
        public int Class,Work,Delay,Cost,Retries;
    }

    public sealed partial class Realm
    {
        public const string DataKey="tides.realm.v1";
        public int Schema=1;
        public Treasury Fiscal=new Treasury();
        public long Owner;
        public int[] Tech=new int[6];
        public string Founding,Succession;
        public int PartitionTick=-1,CrownTick=-1;
        public int Research=-1,Progress,Tick,Credits=30,Serial,Goods,Lessons,Repairs;
        public string Note="初建聚落";
        public List<PlanRecord> Archive=new List<PlanRecord>();
        public List<Vessel> Ships=new List<Vessel>();
        public List<Fort> Forts=new List<Fort>();
        public Project Order;
        [JsonIgnore] public readonly List<Blueprint> Plans=new List<Blueprint>();
        [JsonIgnore] public readonly Admiralty Designer=new Admiralty();

        public static Realm Load(long id,string json)
        {
            if(string.IsNullOrEmpty(json))return new Realm{Owner=id};
            var r=JsonConvert.DeserializeObject<Realm>(json,new JsonSerializerSettings{MaxDepth=16,TypeNameHandling=TypeNameHandling.None});
            if(r==null||r.Schema!=1||r.Owner!=id||r.Tech==null||r.Tech.Length!=6||r.Archive==null||r.Ships==null||
               r.Forts==null||r.Progress<0||r.Research< -1||r.Research>=60||r.Credits<0||r.Credits>600||
               r.Archive.Count>4096||r.Serial<0||r.Tick<0)throw new FormatException("Unknown realm schema or owner");
            foreach(int v in r.Tech)if(v<0||v>10)throw new FormatException("Technology level");
            for(int i=0;i<60;i++)if(Knowledge.Has(r.Tech,i))
                foreach(int j in Knowledge.Prerequisites[i])if(!Knowledge.Has(r.Tech,j))throw new FormatException("Missing prerequisite");
            if(r.Research>=0&&!Knowledge.CanStart(r.Tech,r.Research))throw new FormatException("Research");
            var council=r.Council;
            if(council==null||council.Column==null||council.Column.Count>288||council.Diary==null||council.Diary.Count>5||
                (uint)council.Aim>(uint)WarAim.Regroup||council.Next>r.Tick+5)r.Council=new Strategy();
            if(r.Fiscal==null||!r.Fiscal.Valid(r.Tick))throw new FormatException("Treasury");
            r.ReadStudies();
            r.CheckIndustry();r.ReadMotors();r.ReadSupply();r.CheckTowns();
            if(r.Lineage==null)throw new FormatException("Missing heritage");
            r.Lineage.Validate(r.Tech);
            var keys=new HashSet<string>();
            foreach(var saved in r.Archive)
            {
                var p=saved.Read(id);
                if(!keys.Add(p.Key))throw new FormatException("Duplicate class");
                r.Enrol(p,saved);r.Designer.Restore(p);
            }
            r.CheckPatterns();
            var actors=new HashSet<long>();
            foreach(var v in r.Ships)
                if(!actors.Add(v.Id)||v.Class<0||v.Class>=r.Plans.Count||v.Number>r.Serial||v.Ammo<0||v.Jammed<0||v.Jammed>6||v.Defence<0||v.Defence>3)
                    throw new FormatException("Corrupt ship");
            r.ReadPennants();
            if(r.Order!=null && (r.Order.Class<0||r.Order.Class>=r.Plans.Count||r.Order.Cost!=r.Plans[r.Order.Class].Cost))
                throw new FormatException("Corrupt order");
            foreach(var f in r.Forts)if(f==null||f.Level<0||f.Level>10||f.Work<0||f.Work>2||!f.Valid())throw new FormatException("Corrupt fort");
            return r;
        }
        public string Save(){StudyVersion=1;return JsonConvert.SerializeObject(this,Formatting.None);}
        // This is a view only. Never renumber old ship, order or manual-pattern references.
        [JsonIgnore] readonly List<int> fittings=new List<int>();
        [JsonIgnore] int catalogCount=-1;
        public List<int> UniqueDesigns()
        {
            if(catalogCount==Plans.Count)return fittings;
            fittings.Clear();var seen=new HashSet<int>();
            for(int i=Plans.Count-1;i>=0;i--)
            {
                var b=Plans[i];
                int key=((((Array.IndexOf(Yard.Hulls,b.Hull)*5+b.Guns)*5+b.Plate)*4+b.Drive)*11+b.Stores);
                if(seen.Add(key))fittings.Add(i);
            }
            catalogCount=Plans.Count;
            return fittings;
        }
        public void TakeCity(Realm source,long city,bool inherit)
        {
            if(source==null||source==this)return;
            if(inherit)Inherit(source.Tech);
            var civic=source.DistrictLife(city);
            if(civic!=null){
                civic.Office.Transfer();
                if(inherit)Fiscal.Partition(source.Fiscal,source.Towns.Count);
                if(!inherit)Contact.Learn(this,source,ContactKind.City,null,3+Math.Min(3,civic.Plan.Tier(CivicPlan.School)));
                source.Towns.Remove(civic);Towns.RemoveAll(t=>t.City==city);
                civic.Living.View=null;civic.Living.Hardship=0;civic.Migration.Transfer();civic.Residents.Transfer();civic.Market.Cancel("城市易主");
                civic.Plan.Stop("城市易主 · 重新规划",8);
                civic.Worker=0;civic.Overseen=false;civic.Project=-1;civic.Survey=default(TownSurvey);
                civic.Shock=Math.Min(100,civic.Shock+12);civic.Event="城市易主 · 接管旧设施";
                Towns.Add(civic);
            }
            var depot=source.Store(city);
            if(depot!=null){source.Depots.Remove(depot);Depots.RemoveAll(d=>d.City==city);Depots.Add(depot);}
            var lines=source.Forts.FindAll(z=>z.City==city);
            if(lines.Count>0)Forts.RemoveAll(z=>z.City==city);
            foreach(var f in lines)
            {
                source.Forts.Remove(f);
                f.TransferWatch();f.Helpers.Clear();f.Posts.Clear();f.Worker=0;f.Lease=f.Work=0;f.Job=-1;f.Recheck=true;
                f.SurveyAt=Tick+12;Forts.Add(f);
            }
            var shop=source.Shops.Find(z=>z.City==city);
            if(shop!=null&&shop.Tier<=Tech[1]&&!Shops.Exists(z=>z.City==city))
            {source.Shops.Remove(shop);shop.Worker=0;Shops.Add(shop);}
        }
        public int Register(Country c,Duty duty)
        {
            if(c.Id!=Owner)throw new ArgumentException("Nation mismatch");
            int preset=Patterns[(int)duty]-1;
            if(preset>=0&&CheckDesign(c,Plans[preset])==null)return preset;
            if(Plans.Count>=4096)return -1;
            var p=Designer.Design(c,duty);
            if(p==null)return -1;
            int old=Plans.FindLastIndex(x=>x.SameFit(p));
            if(old>=0)return old;
            Enrol(p);
            Note="定型 "+p.Name;
            return Plans.Count-1;
        }
        public int Choose(Country c,bool war)
        {
            int[] count=new int[8];
            foreach(var v in Ships)count[(int)Plans[v.Class].Hull.Duty]++;
            int cargo=count[0],guards=count[1];
            Duty duty=Designer.Need(c,cargo,guards,count[3]);
            if(c.Era==1)duty=Duty.Scout;
            else if(c.Era==2)duty=Duty.Transport;
            else if(cargo==0)duty=Duty.Transport;
            else if(guards==0)duty=Duty.Escort;
            else if(Doctrine==0)
            {
                // Build the core before specialists. Keep a peacetime cadre so a full
                // harbour of merchantmen does not prevent mobilisation when war starts.
                int line=count[3],capital=line+count[6],combat=capital+guards+count[2]+count[7];
                bool heavy=c.Era>=6&&c.Dock>=3&&c.Budget>=52;
                if(heavy&&line==0)duty=Duty.Line;
                else if(guards<2||guards*2<capital+1)duty=Duty.Escort;
                else if(heavy&&line<2)duty=Duty.Line;
                else if(c.Era>=7&&c.Dock>=2&&count[5]*12<combat)duty=Duty.Support;
                else if(c.Era>=8&&c.Dock==4&&c.Budget>=90&&count[6]*4<line)duty=Duty.Carrier;
                else if(c.Era>=5&&count[4]==0)duty=Duty.Scout;
                else if(c.Era>=8&&c.Dock>=2&&count[7]*12<combat)duty=Duty.Sub;
                else if(c.Era>=4&&count[2]*11<combat)duty=Duty.Raider;
                else if(!war&&cargo*4<combat)duty=Duty.Transport;
                else duty=heavy?Duty.Line:Duty.Escort;
            }
            else if(c.Era>=7 && Ships.Count>=4 && count[5]==0)duty=Duty.Support;
            else if(war && c.Era>=8 && count[7]==0)duty=Duty.Sub;
            else if(war && c.Era>=8 && c.Dock==4 && count[6]==0)duty=Duty.Carrier;
            else if(c.Era>=5 && count[4]==0 && guards>=2)duty=Duty.Scout;
            else if(war && c.Era>=4 && count[2]==0)duty=Duty.Raider;
            int plan=Register(c,duty);
            if(plan<0 && c.Era>=3)plan=Register(c,Duty.Escort);
            return plan<0?Register(c,Duty.Transport):plan;
        }
        public bool Queue(long port,int index)
        {
            if(Order!=null||index<0||index>=Plans.Count||Plans[index].Cost>Credits)return false;
            int cost=Plans[index].Cost;
            Credits-=cost;
            Order=new Project{Port=port,Class=index,Cost=cost,Work=2+cost/8};
            Note="开工 "+Plans[index].Name;return true;
        }
        public void Cancel()
        {
            if(Order==null)return;
            Credits=Math.Min(600,Credits+Order.Cost);Order=null;Note="撤单，退回造船点";
        }
        public Vessel Commission(long actor,long port,int index)
        {
            var existing=Ships.Find(v=>v.Id==actor);
            if(existing!=null)return existing;
            var p=Plans[index];
            var ship=new Vessel{Id=actor,Home=port,Number=++Serial,Class=index,Ammo=p.Ammo,Sorties=3};
            ship.CallSign=Christen(ship);ship.AwaitingName=true;
            Ships.Add(ship);Note=ship.CallSign+" 入役";
            return ship;
        }
        public Vessel Launch(long actor)
        {
            if(Order==null||Order.Work>0||Ships.Exists(x=>x.Id==actor))return null;
            var ship=Commission(actor,Order.Port,Order.Class);
            Order=null;return ship;
        }
        public bool Refit(Vessel v,int next)
        {
            if(next<0||next>=Plans.Count||v.Class==next||v.Retreat||v.Fire>0||v.Leak>0)return false;
            var old=Plans[v.Class];var p=Plans[next];
            if(old.Hull.Duty!=p.Hull.Duty||p.Revision<=old.Revision||p.Hull.Dock!=old.Hull.Dock)return false;
            int cost=Math.Max(4,p.Cost-old.Cost+4);
            if(Credits<cost)return false;
            Credits-=cost;v.Class=next;v.Ammo=Math.Min(v.Ammo,p.Ammo);v.Retrofit++;
            Note="#"+v.Number+" 在港改装为 "+p.Name;return true;
        }
    }
}
