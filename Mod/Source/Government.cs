using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum Charter { Capital, Direct, Local, Recovery, Isolated }
    public sealed class Province
    {
        public static readonly string[] Titles={"首都","直辖","自治","休养","失联自治"};
        public static readonly string[] Utilities={"常规运输","蒸汽货运","电网通信","自动化物流"};
        public Charter Rule=Charter.Direct;
        public int Efficiency,Transition,Pressure,Native,Effect,Tax,Grant,Grain,Supply,Service;
        public bool Funded;
        public string Reason="等待调查";
        public bool Valid(){
            return (uint)Rule<Titles.Length&&(uint)Efficiency<=100&&(uint)Transition<=3&&
                (uint)Pressure<=12&&Effect>=-12&&Effect<=10&&(uint)Tax<=5&&(uint)Grant<=3&&
                (uint)Grain<=4&&(uint)Supply<=1&&(uint)Service<=3&&Reason!=null;
        }
        public void Transfer(){
            Transition=3;Pressure=Effect=Native=Efficiency=Tax=Grant=Grain=Supply=Service=0;
            Rule=Charter.Recovery;Funded=false;Reason="城市易主，暂免上缴";
        }
    }

    // Per-session snapshot. Never serialize city handles or keep a second inventory.
    public sealed class FiscalCity
    {
        public TownLife Town;
        public Province Local=>Town.Office;
        public Depot Depot;
        public Works Shop;
        public int Gold,Population,Food,Distance,Loyalty;
        public bool Capital,Alarm,Linked;
        public int Floor=>Production.EmergencyFloor(Population,Town);
        public int Reserve=>Prosperity.Reserve(Population)+6;
        public bool Emergency=>Food<Floor||Alarm||Town.Living.Hardship>=2;
        public int Priority=> (Food<Floor?100:0)+(Alarm?45:0)+Town.Shock+Town.Living.Hardship*10+
            (Gold<Reserve?15:0)+(Loyalty<0?10:0);
    }

    public sealed class Treasury
    {
        public int Cash,Next,Years,Efficiency,Autonomous,Disconnected,Deficit;
        public bool Continuity(int assessed,int loyal){
            return Years>=2&&Efficiency>=60&&Deficit<=1&&assessed>0&&loyal*3>=assessed*2;
        }
        public int Income,Aid,Works,Army,Cost;
        public long Inherited,Separated;
        public long Collected,Relief,Construction,Military,Administration;
        public string Policy="等待年度议事";
        public bool Valid(int tick){
            return (uint)Cash<=240&&Next>=0&&(long)Next<=tick+60L&&Years>=0&&(uint)Efficiency<=100&&
                Autonomous>=0&&Disconnected>=0&&Deficit>=0&&Income>=0&&Aid>=0&&Works>=0&&Army>=0&&Cost>=0&&
                Collected>=0&&Relief>=0&&Construction>=0&&Military>=0&&Administration>=0&&
                Inherited>=0&&Separated>=0&&Collected+Inherited-Separated-Relief-Construction-Military-Administration==Cash&&Policy!=null;
        }
        public void Partition(Treasury parent,int count){
            if(parent==this||count<=0)return;
            int share=Math.Min(240-Cash,parent.Cash/count);
            parent.Cash-=share;parent.Separated+=share;
            Cash+=share;Inherited+=share;
        }
        public static bool ServiceReady(Realm r,TownLife t,Works w){
            return w!=null&&w.X>=0&&!w.Relocating&&w.Tier>=7&&r.Tech[1]>=7&&
                t.Level(TownLife.Road)>=4&&t.Level(TownLife.Industry)>=4;
        }
        static void Maintain(Realm r,FiscalCity d){
            var t=d.Town;var w=d.Shop;var p=d.Local;p.Service=0;
            if(d.Alarm||d.Food<d.Floor||!ServiceReady(r,t,w)||w.Parts<=4)return;
            // One actual spare part for a year's operation. No service without maintenance.
            if(!w.Spend())return;
            p.Service=1;
            if(r.Tech[1]>=8&&r.Tech[3]>=8&&w.Tier>=8&&t.Level(TownLife.Power)>=4)p.Service=2;
            if(p.Service==2&&r.Tech[1]>=9&&r.Tech[3]>=9&&w.Tier>=9&&t.Level(TownLife.Power)>=6)p.Service=3;
        }
        void Assess(Realm r,FiscalCity d,int burden){
            var p=d.Local;var t=d.Town;var prior=p.Rule;
            p.Funded=false;p.Grant=p.Grain=p.Tax=p.Supply=0;p.Native=d.Loyalty;
            Maintain(r,d);
            int reach=100-burden-Math.Min(50,d.Distance/4)+t.Level(TownLife.Road)*3+
                t.Level(TownLife.School)+p.Service*7-(d.Alarm?16:0)-Deficit*3;
            p.Efficiency=d.Capital?100:!d.Linked?15:Math.Max(20,Math.Min(100,reach));
            bool fragile=d.Loyalty<0||p.Efficiency<60||prior==Charter.Local&&(d.Loyalty<10||p.Efficiency<70);
            if(d.Capital){p.Rule=Charter.Capital;p.Reason="统筹财政";}
            else if(!d.Linked){p.Rule=Charter.Isolated;p.Reason="交通中断，地方留用";}
            else if(p.Transition>0||d.Emergency||t.Shock>=35){
                p.Rule=Charter.Recovery;p.Reason=p.Transition>0?"易主后休养":d.Alarm?"战火减免":"赈济重建";
            }else if(fragile){
                p.Rule=Charter.Local;p.Reason=d.Loyalty<10?"让利安民":"路远分权";
            }else {p.Rule=Charter.Direct;p.Reason="交通畅通";}
            if(p.Rule==Charter.Local||p.Rule==Charter.Isolated)Autonomous++;
            if(!d.Linked)Disconnected++;
        }
        static int Levy(FiscalCity d,bool war,int room){
            var p=d.Local;
            if(!d.Linked||d.Emergency||d.Town.Shock>=35||p.Transition>0||d.Population<6||room<=0)return 0;
            int surplus=d.Gold-d.Reserve;
            if(surplus<6)return 0;
            int request=Math.Min(war?5:4,1+surplus/36);
            if(p.Rule==Charter.Local)request=surplus>=48&&p.Native>=0?1:0;
            return Math.Min(room,Math.Min(surplus/6,request));
        }
        void Rescue(FiscalCity d,List<FiscalCity> cities,Func<FiscalCity,string,int,int> deliver){
            if(!d.Linked||Cash==0||d.Population<1)return;
            var p=d.Local;
            if(d.Food<d.Floor){
                FiscalCity donor=null;int best=0;
                foreach(var s in cities){
                    if(s==d||!s.Linked||s.Alarm||s.Food<Production.Target(s.Population,s.Town))continue;
                    int spare=s.Town.Output.Grain-Math.Max(2,Production.Reserve(s.Town));
                    if(spare>best){best=spare;donor=s;}
                }
                if(donor!=null){
                    int qty=Math.Min(Math.Min(4,best),Math.Min(Cash,d.Floor-d.Food));
                    int n=deliver(d,donor.Town.Output.Mills>0?"bread":"wheat",qty);
                    if(n>0){
                        var a=donor.Town.Output;var b=d.Town.Output;
                        a.Grain-=n;a.GrainOut+=n;b.GrainIn+=n;b.Delivered+=n;b.Relief+=n;
                        d.Food+=n;p.Grain=n;Cash-=n;Aid+=n;
                    }
                }
            }
            if(Cash>0&&d.Gold<d.Reserve&&p.Tax==0&&(d.Emergency||d.Town.Shock>0||p.Native<0)){
                int n=deliver(d,"gold",Math.Min(3,Math.Min(Cash,d.Reserve-d.Gold)));
                p.Grant=n;Cash-=n;Aid+=n;d.Gold+=n;
            }
        }
        void Mobilize(FiscalCity d){
            var stock=d.Depot;var w=d.Shop;
            if(Cash<=0||!d.Linked||d.Alarm||d.Food<d.Floor||stock==null||w==null||
               w.X<0||w.Relocating||w.Parts<=2||stock.Ammo>=Depot.AmmoMax/2&&stock.Kits>=Depot.KitMax/2||
               !w.Spend())return;
            stock.Ammo=Math.Min(Depot.AmmoMax,stock.Ammo+10);
            stock.Kits=Math.Min(Depot.KitMax,stock.Kits+3);stock.Converted++;
            d.Local.Supply=1;Army++;Cash--;
        }
        static void Consent(FiscalCity d,int shortfall){
            var p=d.Local;int poverty=d.Town.Living.Hardship;
            p.Pressure=Math.Max(0,Math.Min(12,p.Pressure+(p.Tax>=4?2:p.Tax>=3?1:-2)));
            int benefit=(p.Rule==Charter.Local?5:p.Rule==Charter.Recovery?3:0)+
                (p.Grain+p.Grant>0?4:0)+(p.Funded?2:0);
            int strain=(100-p.Efficiency)/16+p.Pressure/2+poverty+Math.Min(3,shortfall);
            if(p.Rule==Charter.Isolated)strain+=2;
            p.Effect=d.Capital?0:Math.Max(-12,Math.Min(10,benefit-strain));
            if(p.Transition>0)p.Transition--;
        }
        public bool Settle(Realm r,List<FiscalCity> cities,bool war,Func<FiscalCity,int,int> collect,
            Func<FiscalCity,string,int,int> deliver){
            if(r.Tick<Next||cities.Count==0||!cities.Exists(x=>x.Capital))return false;
            Next=r.Tick+60;Years++;Income=Aid=Army=Works=Cost=Efficiency=Autonomous=Disconnected=0;
            int excess=Math.Max(0,cities.Count-2-r.Tech[3]);
            int burden=Math.Min(50,excess*5);
            cities.Sort((a,b)=>a.Town.City.CompareTo(b.Town.City));
            foreach(var d in cities){
                Assess(r,d,burden);Efficiency+=d.Local.Efficiency;
                int ask=Levy(d,war,Math.Min(240,20+6*cities.Count)-Cash);
                if(ask<=0)continue;
                int n=collect(d,ask);d.Gold-=n;d.Local.Tax=n;Cash+=n;Income+=n;
            }
            Efficiency/=cities.Count;
            cities.Sort((a,b)=>a.Priority!=b.Priority?b.Priority.CompareTo(a.Priority):a.Town.City.CompareTo(b.Town.City));
            foreach(var d in cities)Rescue(d,cities,deliver);
            int upkeep=Math.Max(0,(cities.Count-1-Autonomous/2)/3+excess/2);
            Cost=Math.Min(upkeep,Cash);Cash-=Cost;Deficit=Math.Min(10,upkeep-Cost);
            if(war)foreach(var d in cities)Mobilize(d);
            foreach(var d in cities){
                if(!d.Linked||d.Alarm||d.Food<d.Floor||Cash<2||d.Town.Project<0||
                   d.Town.Project==TownLife.Power&&r.Tech[1]<3)continue;
                d.Local.Funded=true;Cash--;Works++;
            }
            foreach(var d in cities)Consent(d,Deficit);
            Collected+=Income;Relief+=Aid;Construction+=Works;Military+=Army;Administration+=Cost;
            Policy=Aid>0?"赈济优先":Deficit>0?"减负休养":war?"战时动员":Autonomous>0?"地方分权":"发展民生";
            return true;
        }
    }
}
