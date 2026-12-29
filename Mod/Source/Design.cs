using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum Duty { Transport, Escort, Raider, Line, Scout, Support, Carrier, Sub }
    public sealed class Hull
    {
        public readonly string Type;
        public readonly Duty Duty;
        public readonly int Era, Dock, Slots, Cost, Hp, Speed;
        public Hull(int era,string type,Duty duty,int dock,int slots,int cost,int hp,int speed)
        { Era=era; Type=type; Duty=duty; Dock=dock; Slots=slots; Cost=cost; Hp=hp; Speed=speed; }
    }
    public static class Yard
    {
        public static readonly Hull[] Hulls = {
            new Hull(1,"独木舟",Duty.Scout,1,0,2,8,3),
            new Hull(2,"沿岸板船",Duty.Transport,1,1,4,14,3),
            new Hull(3,"弓手桨船",Duty.Escort,1,1,6,22,4),
            new Hull(4,"撞角战船",Duty.Raider,1,2,10,28,5),
            new Hull(5,"远洋商帆",Duty.Transport,1,2,12,32,4),
            new Hull(5,"快帆侦察船",Duty.Scout,1,2,11,20,6),
            new Hull(6,"武装运输帆船",Duty.Transport,2,3,22,50,4),
            new Hull(6,"护航巡防舰",Duty.Escort,2,4,25,55,6),
            new Hull(6,"私掠快舰",Duty.Raider,2,3,23,42,7),
            new Hull(6,"战列帆舰",Duty.Line,3,6,52,96,3),
            new Hull(7,"铁甲舰",Duty.Line,3,7,65,128,4),
            new Hull(7,"通报舰",Duty.Scout,2,4,30,42,8),
            new Hull(7,"运煤补给舰",Duty.Support,2,4,29,55,4),
            new Hull(7,"装甲巡洋舰",Duty.Raider,3,6,56,90,6),
            new Hull(8,"远洋运输舰",Duty.Transport,2,5,42,70,5),
            new Hull(8,"护航驱逐舰",Duty.Escort,2,5,40,64,7),
            new Hull(8,"鱼雷快艇",Duty.Raider,1,3,30,66,9),
            new Hull(8,"潜艇",Duty.Sub,2,4,45,38,5),
            new Hull(8,"战列舰",Duty.Line,4,9,98,174,4),
            new Hull(8,"轻型航母",Duty.Carrier,4,7,90,105,5),
            new Hull(9,"导弹巡洋舰",Duty.Raider,3,7,88,104,8),
            new Hull(9,"导弹战列舰",Duty.Line,4,10,119,196,5),
            new Hull(9,"多用途护卫舰",Duty.Escort,2,6,55,77,8),
            new Hull(9,"远洋补给舰",Duty.Support,3,6,56,85,6),
            new Hull(9,"舰队航母",Duty.Carrier,4,9,130,145,6),
            new Hull(9,"远洋潜艇",Duty.Sub,3,6,75,59,6),
            new Hull(10,"电磁重型战舰",Duty.Line,4,10,145,235,6),
            new Hull(10,"无人侦察艇",Duty.Scout,1,4,35,35,10),
            new Hull(10,"无人母舰",Duty.Carrier,4,10,155,170,6),
            new Hull(10,"自修复护航舰",Duty.Escort,3,8,82,102,8)
        };
    }
    public struct Country
    {
        public readonly long Id;
        public readonly int Era, Dock, Budget, Trade, Threat, Distance;
        public Country(long id,int era,int dock,int budget,int trade,int threat,int distance)
        {
            if(era<1||era>10||dock<0||budget<0||trade<0||trade>10||threat<0||threat>10||distance<0||distance>10)
                throw new ArgumentOutOfRangeException();
            Id=id; Era=era; Dock=dock; Budget=budget; Trade=trade; Threat=threat; Distance=distance;
        }
    }
    // A commissioned ship keeps its original specification across redesigns.
    public sealed class Blueprint
    {
        public readonly Hull Hull;
        public readonly long Nation;
        public readonly int Revision, Guns, Plate, Drive, Stores, Cost;
        public readonly string Key, Name;
        public bool SameFit(Blueprint b)
        {
            return b!=null&&b.Hull==Hull&&b.Nation==Nation&&b.Guns==Guns&&b.Plate==Plate&&b.Drive==Drive&&b.Stores==Stores;
        }
        public int Reach {get{return Hull.Duty==Duty.Transport||Hull.Duty==Duty.Support||Hull.Duty==Duty.Scout?0:
            (Hull.Era==4?3:Hull.Era<=5?7:Hull.Era==6?8+Guns:Range)+(Hull.Duty==Duty.Carrier?14:Hull.Duty==Duty.Sub?4:0);}}
        public int Speed { get { return Math.Max(2,Hull.Speed+Drive-Plate/2); } }
        public int Hp { get { int level=Hull.Era;return Hull.Hp+Plate*(6+level)+Math.Max(0,level-6)*Math.Max(0,level-6)*9; } }
        public int Attack { get { if(Reach==0)return 0;
            int era=Hull.Era;
            if(era<=5)return era==4?6:3;
            return (era>=9&&Hull.Duty==Duty.Line?era==10?17:11:4)+(era-6)*(era-5)+Guns*(era>=9?6:era>=7?4:2)+(Hull.Duty==Duty.Line?era-4:0); } }
        public int Range { get { return 6+Hull.Era+Guns+Math.Max(0,Hull.Era-8)*5; } }
        public int Ammo { get { return 6+Stores*4+Math.Max(0,Hull.Era-7)*2; } }
        public int Vision { get { return Range+8+Stores*2; } }
        internal Blueprint(Country c,Hull h,int rev,int g,int p,int d,int s)
        {
            Hull=h; Nation=c.Id; Revision=rev; Guns=g; Plate=p; Drive=d; Stores=s;
            Cost=h.Cost+g*5+p*4+d*4+s*2;
            string root=rev==0 ? "通型" : Names[(int)(((ulong)c.Id*7+(uint)h.Duty*3u+(uint)rev)%(ulong)Names.Length)]+"级";
            Key=c.Id+"/"+h.Duty+"/"+rev+(rev==0?"/"+h.Type:"");
            Name=root+"·"+h.Type+(rev>1?" 第"+rev+"案":"");
        }
        static readonly string[] Names={"岬角","逐浪","海燕","长风","望潮","苍穹","白帆","星河","雪松","霜湾","海隼","云鲸","远星","沧澜","赤霄","龙骧","玄铁","潮音","暮光","雷鸣","镇海","破晓","寒鸦","鲸脊"};
        public override string ToString() { return Name+" ["+Key+"] 火"+Guns+" 甲"+Plate+" 机"+Drive+" 储"+Stores+" 造价"+Cost; }
    }

    public sealed class Admiralty
    {
        readonly Dictionary<string,Blueprint> active=new Dictionary<string,Blueprint>();
        internal void Restore(Blueprint plan)
        {
            string key=plan.Nation+"/"+plan.Hull.Duty;
            Blueprint prior;
            if(plan.Revision>0 && (!active.TryGetValue(key,out prior)||plan.Revision>prior.Revision))
                active[key]=plan;
        }
        public Duty Need(Country c,int transports,int escorts,int lines)
        {
            if(transports==0 && c.Trade>0) return Duty.Transport;
            if(escorts*2<transports+(c.Threat>=6?2:0)) return Duty.Escort;
            if(c.Threat>=7 && lines==0 && c.Dock>=3 && c.Budget>=64) return Duty.Line;
            return c.Trade>=c.Threat ? Duty.Transport : Duty.Raider;
        }
        static int Score(Country c,Blueprint b)
        {
            int g=b.Guns,p=b.Plate,d=b.Drive,s=b.Stores;
            bool cargo=b.Hull.Duty==Duty.Transport||b.Hull.Duty==Duty.Support;
            int fire=cargo?0:11+c.Threat*2+(b.Hull.Duty==Duty.Line?8:0);
            int armor=8+c.Threat+(b.Hull.Duty==Duty.Line?6:0);
            int drive=10+c.Distance+(b.Hull.Duty==Duty.Raider?8:0);
            int stores=7+c.Trade+c.Distance+(cargo?8:0);
            return 20*b.Hull.Era+Math.Max(0,b.Hull.Era-8)*17+b.Hull.Slots*4+fire*g+armor*p+drive*d+stores*s
                -3*(g*g+p*p+d*d+s*s)-b.Cost/3;
        }
        public Blueprint Design(Country c,Duty job)
        {
            string key=c.Id+"/"+job;
            Blueprint old; active.TryGetValue(key,out old);
            int rev=c.Era<6?0:(old==null?1:old.Revision+1);
            Blueprint best=null; int value=int.MinValue;
            foreach(Hull h in Yard.Hulls)
            {
                if(h.Duty!=job||h.Era>c.Era||h.Dock>c.Dock||h.Cost>c.Budget) continue;
                if(rev==0)
                {
                    if(h.Era>value){best=new Blueprint(c,h,0,0,0,0,0);value=h.Era;}
                    continue;
                }
                for(int g=0;g<=Math.Min(4,h.Slots);g++)
                for(int p=0;p<=Math.Min(4,h.Slots-g);p++)
                for(int d=0;d<=Math.Min(3,h.Slots-g-p);d++)
                {
                    if((job==Duty.Transport||job==Duty.Support||job==Duty.Scout)&&g!=0) continue;
                    int left=c.Budget-h.Cost-g*5-p*4-d*4;
                    if(left<0) continue;
                    int s=Math.Min(h.Slots-g-p-d,left/2);
                    for(int k=job==Duty.Transport?1:0;k<=s;k++)
                    {
                        var b=new Blueprint(c,h,rev,g,p,d,k);
                        int v=Score(c,b);
                        if(v>value){best=b;value=v;}
                    }
                }
            }
            if(rev==0||best==null) return best;
            // Minor shifts in demand do not trigger a new class.
            if(old!=null && old.Hull.Era<=c.Era && old.Hull.Dock<=c.Dock)
            {
                if(old.Cost<=c.Budget&&value<=Score(c,old)+4) return old;
            }
            active[key]=best;
            return best;
        }
    }
}
