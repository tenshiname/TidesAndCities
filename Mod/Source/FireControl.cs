using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum Battery { Boarding, Guns, Torpedo, Missile, Wing, Depth, Bow, Ram, Ballista }
    public static class Armament
    {
        public static readonly string[] Names={"接舷","舰炮","鱼雷","导弹","舰载机","深弹","弓弩","撞角","重弩"};
        public static Battery Primary(Blueprint p)
        {
            if(p.Hull.Duty==Duty.Line&&p.Hull.Era==10)return Battery.Guns;
            if(p.Hull.Duty==Duty.Carrier)return Battery.Wing;
            if(p.Hull.Duty==Duty.Sub||p.Hull.Type=="鱼雷快艇")return Battery.Torpedo;
            if(p.Hull.Era==4)return Battery.Ram;
            if(p.Hull.Era<=5)return Battery.Bow;
            return p.Hull.Era==6?Battery.Ballista:p.Hull.Era>=9?Battery.Missile:Battery.Guns;
        }
        public static bool Screen(Blueprint p){return p.Hull.Duty==Duty.Escort&&p.Hull.Era>=8&&p.Guns>0;}
        public static bool Delayed(Battery k){return k==Battery.Torpedo||k==Battery.Missile||k==Battery.Wing;}
        public static string Description(Blueprint p)
        {
            if(p.Reach==0)return "非战斗舰";
            string name=p.Hull.Duty==Duty.Line&&p.Hull.Era==10?"电磁炮":Names[(int)Primary(p)];
            if(Screen(p))return name+" / 深弹 / 近防";
            return name+(p.Guns==0?" · 基础武备":" × "+p.Guns);
        }
        // Cosine relative to last actual course. A stationary, newly commissioned
        // ship has no recorded bow direction and receives no aspect advantage.
        static double Aspect(Contact a,int x,int y)
        {
            var v=a.Ship;int dx=x-a.X,dy=y-a.Y;
            double length=Math.Sqrt((double)(dx*dx+dy*dy)*(v.BowX*v.BowX+v.BowY*v.BowY));
            return length==0?0:(dx*v.BowX+dy*v.BowY)/length;
        }
        public static int Arc(Contact a,Contact b)
        {
            int guns=a.Plan.Guns;
            int allowed=(1<<guns)-1;
            if(a.Battery==Battery.Guns&&guns>=2)
            {
                double angle=Aspect(a,b.X,b.Y);
                if(angle>.72)allowed&=5; // fore turrets 0 and 2
                if(angle<-.72)allowed&=10;
            }
            if(a.Ship.Jammed>0&&(allowed&(allowed-1))!=0)allowed&=allowed-1;
            return allowed;
        }
        public static int Count(int mask)
        {
            int count=0;
            while(mask!=0){count++;mask&=mask-1;}
            return count;
        }
        public static int Penetration(Battery k,Contact b,int x,int y,out string zone)
        {
            if(k==Battery.Torpedo||k==Battery.Depth){zone="水下";return 4;}
            if(k==Battery.Wing){zone="甲板";return 2;}
            double angle=Aspect(b,x,y);
            if(angle<-.72){zone="舰艉";return 3;}
            if(angle>.72){zone="舰艏";return 1;}
            zone="舷侧";return 0;
        }
        public static int Force(Contact a)
        {
            int power=a.Plan.Attack+(a.Battery==Battery.Wing?5:a.Job==Duty.Sub?6:a.Battery==Battery.Depth?7:0);
            if(a.Battery==Battery.Guns)power-=(a.Plan.Hull.Era>=9?6:4)*(a.Plan.Guns-Count(a.Mask));
            if(a.Ship.Jammed>0&&a.Plan.Guns>0)power-=3;
            return Math.Max(2,power);
        }
        public static string Result(int r)
        {
            return r==1?"起火":r==2?"轮机损伤":r==3?"进水":r==4?"火控受损":r==5?"弹库殉爆":"命中";
        }
        public static int Strike(Battery k,Contact b,int x,int y,int power,int roll,out int critical,out string zone)
        {
            int pen=Penetration(k,b,x,y,out zone);
            int damage=Fleet.Damage(b.Plan,power-(b.Has(Art.Belt)?1:0),pen);
            bool magazine=roll<3&&power>=13&&b.Plan.Guns>=2&&b.Ship.Ammo>=b.Plan.Ammo/2&&
                (b.Ship.Fire>0||zone=="舰艉"||zone=="甲板");
            critical=magazine?5:roll<9?1:roll<17?2:roll<23&&(k==Battery.Torpedo||k==Battery.Depth||k==Battery.Missile)?3:
                     roll<31&&b.Plan.Guns>0?4:0;
            if(magazine&&k!=Battery.Ballista&&k!=Battery.Bow)damage+=Math.Min(18,6+b.Ship.Ammo/2);
            if(k==Battery.Ram)critical=roll<15&&b.Plan.Hull.Era<=6?3:0;
            if(k==Battery.Bow||k==Battery.Ballista)critical=b.Plan.Hull.Era<8&&roll<5?1:0;
            if(critical!=0)b.Critical|=1<<critical;
            b.Pending+=damage;
            return damage;
        }
    }

    // One logical strike per mount group. Its interpolated world position drives
    // both the visible flight and the next simulation step, independent of camera.
    public sealed class Flight
    {
        public long From,To,Source,Target,Defender;
        public int Salvo,Number,LaunchX,LaunchY,Start,Duration,Power,Chance,Roll,CritRoll,Damage,Result,Step;
        public float X,Y,NextX,NextY,AimX,AimY;
        public int GuardX,GuardY;
        public Battery Kind;
        public string End,Zone;
        public bool Focus;
        public float Distance2(Contact c)
        {float dx=X-c.X,dy=Y-c.Y;return dx*dx+dy*dy;}
        public void Leg(Contact b,int remaining)
        {
            if(Kind!=Battery.Torpedo){AimX=b.X;AimY=b.Y;}
            NextX=X+(AimX-X)/remaining;NextY=Y+(AimY-Y)/remaining;
        }
    }
    public sealed class FireControl
    {
        public readonly List<Flight> Active=new List<Flight>(),Resolved=new List<Flight>();
        readonly Dictionary<long,Contact> live=new Dictionary<long,Contact>();
        public Func<int,int,bool> Water;
        public void Reset(){Active.Clear();Resolved.Clear();live.Clear();}
        public void Launch(Contact a,Contact b,int power,int tick)
        {
            double d=Math.Sqrt(a.Distance(b));
            int speed=a.Battery==Battery.Torpedo?6:a.Battery==Battery.Wing?10:13;
            int duration=Math.Max(a.Battery==Battery.Missile?1:2,Math.Min(5,(int)Math.Ceiling(d/speed)));
            var f=new Flight{From=a.Nation,To=b.Nation,Source=a.Ship.Id,Number=a.Ship.Number,Target=b.Ship.Id,
                Salvo=Math.Max(1,a.Plan.Guns),Kind=a.Battery,Start=tick,Duration=duration,Power=power,Chance=a.Chance,
                X=a.X,Y=a.Y,LaunchX=a.X,LaunchY=a.Y,Focus=a.Group!=null&&a.Group.Focus==b.Ship.Id,
                Roll=Fleet.Roll(a.Ship.Id,b.Ship.Id,tick,1),CritRoll=Fleet.Roll(a.Ship.Id,b.Ship.Id,tick,2)};
            // Torpedoes commit to a fixed lead; later changes of course can evade them.
            f.AimX=b.X+Math.Max(-3,Math.Min(3,b.VX*duration));
            f.AimY=b.Y+Math.Max(-3,Math.Min(3,b.VY*duration));
            f.Leg(b,duration);Active.Add(f);a.InFlight=true;
        }
        bool Blocked(Flight f)
        {
            if(f.Kind!=Battery.Torpedo||Water==null)return false;
            float dx=f.NextX-f.X,dy=f.NextY-f.Y;
            int n=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(dx),Math.Abs(dy))*2));
            for(int i=1;i<=n;i++)
            {
                float x=f.X+dx*i/n,y=f.Y+dy*i/n;
                if(!Water((int)Math.Round(x),(int)Math.Round(y))){f.X=x;f.Y=y;return true;}
            }
            return false;
        }
        static bool Intercept(Flight f,Contact b,List<Contact> ships,int tick)
        {
            Contact best=null;int rank=int.MaxValue;
            foreach(var escort in ships)
            {
                var v=escort.Ship;
                if(escort.Nation!=b.Nation||escort.Sea!=b.Sea||escort.Job!=Duty.Escort||
                    !Armament.Screen(escort.Plan)||v.Retreat||v.Ammo<=0||v.Defence>0||v.Jammed>0||
                    escort.Distance(b)>81||f.Distance2(escort)>100)continue;
                int score=escort.Distance(b)-escort.Plan.Guns*4;
                if(score<rank){rank=score;best=escort;}
            }
            if(best==null)return false;
            best.Ship.Defence=3;best.Screened=true;
            f.Defender=best.Ship.Id;f.GuardX=best.X;f.GuardY=best.Y;
            int chance=(f.Kind==Battery.Torpedo?17:f.Kind==Battery.Wing?35:25)+best.Plan.Guns*6+(best.Plan.Hull.Era-8)*5;
            return Fleet.Roll(best.Ship.Id,f.Source,tick,6)<chance;
        }
        public void Advance(List<Contact> ships,Func<long,long,bool> hostile,int tick)
        {
            Resolved.Clear();live.Clear();
            foreach(var a in ships)live[a.Ship.Id]=a;
            int keep=0;
            foreach(var f in Active)
            {
                Contact b,source;
                if(!live.TryGetValue(f.Target,out b)||b.Nation!=f.To||b.Life<=0||!hostile(f.From,f.To)||
                   live.TryGetValue(f.Source,out source)&&source.Sea!=b.Sea){f.End="失联";continue;}
                // Strong time acceleration can skip whole seconds between host calls.
                int left=f.Start+f.Duration-tick;
                int legs=Math.Min(tick-f.Start,f.Duration)-f.Step;
                if(legs<=0)continue;
                if(legs>1)
                {
                    f.NextX=f.X+(f.NextX-f.X)*legs;
                    f.NextY=f.Y+(f.NextY-f.Y)*legs;
                }
                f.Step+=legs;
                if(Blocked(f))f.End="触岸";
                else
                {
                    f.X=f.NextX;f.Y=f.NextY;
                    if(left>0)
                    {
                        f.Leg(b,left);
                        // Do not look at the pre-rolled hit: the admiral only knows its odds.
                        if(source!=null&&source.Nation==f.From&&source.Group!=null)
                            source.Group.ReserveStrike(f.Kind,b,f.Power,f.LaunchX,f.LaunchY,f.Chance);
                        continue;
                    }
                    if(f.Distance2(b)>(f.Kind==Battery.Torpedo?6.25f:64f))f.End="规避";
                    else if(Intercept(f,b,ships,tick))f.End=f.Kind==Battery.Torpedo?"诱饵干扰":"近防拦截";
                    else if(f.Roll>=f.Chance)f.End="未中";
                    else
                    {
                        f.X=b.X;f.Y=b.Y;
                        f.Damage=Armament.Strike(f.Kind,b,f.LaunchX,f.LaunchY,f.Power,f.CritRoll,out f.Result,out f.Zone);
                        f.End=Armament.Result(f.Result);
                        if(live.TryGetValue(f.Source,out source)&&source.Nation==f.From)
                        {
                            if(source.Group!=null)source.Group.Hits++;
                            if(source.Job==Duty.Raider&&b.Job==Duty.Transport&&source.Has(Art.Raid))
                                source.Ship.Ammo=Math.Min(source.Plan.Ammo,source.Ship.Ammo+1);
                        }
                    }
                }
                Resolved.Add(f);
            }
            // Remove completed or invalid attacks without invalidating enumeration.
            for(int i=0;i<Active.Count;i++)
            {
                var f=Active[i];
                if(f.End==null)Active[keep++]=f;
            }
            Active.RemoveRange(keep,Active.Count-keep);
        }
        public void Warn()
        {
            foreach(var f in Active)
            {
                if(f.Kind!=Battery.Torpedo)continue;
                Contact a;
                if(!live.TryGetValue(f.Target,out a)||a.Evading||a.Job==Duty.Transport||a.Ship.Retreat||
                    a.Ship.Engine>0||a.Tempo<4||a.Plan.Hull.Era<7||f.Distance2(a)>144)continue;
                float dx=f.AimX-f.LaunchX,dy=f.AimY-f.LaunchY;
                double d=Math.Sqrt(dx*dx+dy*dy);
                if(d<1)continue;
                int side=(a.Ship.Number%2==0?1:-1)*Math.Min(6,a.Tempo);
                a.Sail(a.X+(int)Math.Round(dy*side/d),a.Y-(int)Math.Round(dx*side/d),"规避鱼雷");
                a.Evading=true;
            }
        }
    }
}
