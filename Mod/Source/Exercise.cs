using System;

namespace Tides.Naval
{
    public enum Policy { Chase, Screen }
    public enum Order { Deliver, Follow, Intercept, Withdraw, Lure, Raid, Search }
    public sealed class Ship
    {
        public readonly Blueprint Plan;
        public double X,Y,NextX,NextY;
        public int Hp,Ammo,Reload,Fire,Pending;
        public bool EngineHit,Disengaged;
        public Order Order;
        public Ship(Blueprint plan,double x,double y)
        { Plan=plan; Hp=plan.Hp; Ammo=plan.Ammo; X=x; Y=y; }
        public double Gap(double x,double y)
        { double dx=X-x,dy=Y-y;return Math.Sqrt(dx*dx+dy*dy); }
        public double Gap(Ship other){return Gap(other.X,other.Y);}
        public void Steer(Order order,double x,double y)
        {
            Order=order;
            double step=Plan.Speed*(EngineHit?0.55:1.0)*0.5;
            double t=Math.Min(1,step/Math.Max(0.01,Gap(x,y)));
            NextX=X+(x-X)*t;NextY=Y+(y-Y)*t;
        }
    }
    public static class Captain
    {
        public static bool CanSee(Ship observer,Ship target,int fog)
        { return target.Hp>0 && observer.Gap(target)<=observer.Plan.Vision-fog; }

        // Called on a single frame of shared positions, never on future positions.
        public static Ship Guard(Ship guard,Ship cargo,Ship[] contacts,Policy policy,int fog)
        {
            if(guard.Disengaged || guard.Hp*4<=guard.Plan.Hp || guard.Ammo==0)
            {
                guard.Disengaged=true;
                guard.Steer(Order.Withdraw,0,-12);
                return null;
            }
            double best=double.MaxValue; Ship target=null;
            foreach(Ship enemy in contacts)
            {
                if(!CanSee(guard,enemy,fog)) continue;
                double priority=guard.Gap(enemy);
                if(policy==Policy.Screen)
                {
                    if(cargo.Gap(enemy)>19) continue;
                    priority=cargo.Gap(enemy)*2+priority*0.25;
                }
                if(priority<best){best=priority;target=enemy;}
            }
            if(target==null || (policy==Policy.Screen && guard.Gap(cargo)>11))
                guard.Steer(Order.Follow,cargo.X+5,cargo.Y);
            else if(policy==Policy.Screen)
            {
                // Block the approach without abandoning the merchant.
                double fraction=Math.Min(0.65,7/Math.Max(0.1,cargo.Gap(target)));
                guard.Steer(Order.Intercept,cargo.X+(target.X-cargo.X)*fraction,cargo.Y+(target.Y-cargo.Y)*fraction);
            }
            else guard.Steer(Order.Intercept,target.X,target.Y);
            return target;
        }
    }
    public sealed class Result
    {
        public bool Delivered,Lost,Retreated;
        public int Tick,Shots,Hits,Fires,EngineHits,Separated;
    }
    public static class Exercise
    {
        // Each ship receives its own fixed roll slots, even if it does not fire.
        // Thus changing one policy cannot shift the other side's random stream.
        static void Salvo(Ship a,Ship b,int fog,int hit,int damage,int critical,Result r)
        {
            if(a.Hp<=0||b==null||b.Hp<=0||a.Ammo<=0||a.Reload>0||a.Plan.Attack==0) return;
            double range=a.Gap(b);
            if(range>a.Plan.Range || !Captain.CanSee(a,b,fog)) return;
            a.Ammo--; a.Reload=2; r.Shots++;
            if(hit>=90-30*range/a.Plan.Range-fog*2) return;
            r.Hits++;
            b.Pending+=Math.Max(1,a.Plan.Attack+damage-2-b.Plan.Plate*2);
            if(critical<10){b.Fire=3;r.Fires++;}
            else if(critical<20){b.EngineHit=true;r.EngineHits++;}
        }
        public static Result Run(int seed,Policy policy,bool secondWave=false)
        {
            var rng=new Random(seed);
            var yard=new Admiralty();
            var allies=new Country(1,8,3,90,6,8,5);
            var enemy=new Country(2,8,2,72,1,9,4);
            int fog=rng.Next(0,6), side=rng.Next(2)==0?1:-1;
            var cargo=new Ship(yard.Design(allies,Duty.Transport),0,0);
            var guard=new Ship(yard.Design(allies,Duty.Escort),5,0);
            var lure=new Ship(yard.Design(enemy,Duty.Raider),12,side*rng.Next(9,16));
            var raider=new Ship(lure.Plan,rng.Next(40,62),-side*rng.Next(5,17));
            var reserve=new Ship(lure.Plan,rng.Next(72,95),side*rng.Next(6,20));
            var threats=secondWave?new[]{lure,raider,reserve}:new[]{lure,raider};
            var ships=secondWave?new[]{cargo,guard,lure,raider,reserve}:new[]{cargo,guard,lure,raider};
            var r=new Result();
            for(int tick=1;tick<=55;tick++)
            {
                r.Tick=tick;
                cargo.Steer(Order.Deliver,110,0);
                Ship focus=Captain.Guard(guard,cargo,threats,policy,fog);
                lure.Steer(Order.Lure,36,side*70);
                for(int i=1;i<ships.Length;i++)
                {
                    var a=ships[i];
                    bool seen=Captain.CanSee(a,cargo,fog);
                    if(i>=3)
                    {
                        if(seen) a.Steer(Order.Raid,cargo.X,cargo.Y);
                        else a.Steer(Order.Search,i==3?52:84,i==3?-side*5:side*5);
                    }
                    Ship b=i==1?focus:i==2?guard:seen?cargo:guard;
                    Salvo(a,b,fog,rng.Next(100),rng.Next(5),rng.Next(100),r);
                }
                // Commit all damage together: a destroyed ship can return fire this tick.
                foreach(var a in ships)
                {
                    if(a.Hp<=0) continue;
                    a.Hp=Math.Max(0,a.Hp-a.Pending-(a.Fire>0?2:0));
                    a.Pending=0;
                    if(a.Fire>0) a.Fire--;
                    if(a.Reload>0) a.Reload--;
                    if(a.Hp>0){a.X=a.NextX;a.Y=a.NextY;}
                }
                if(guard.Hp>0 && guard.Gap(cargo)>14) r.Separated++;
                r.Retreated=guard.Disengaged;
                if(cargo.Hp==0){r.Lost=true;break;}
                if(cargo.X>=110){r.Delivered=true;break;}
            }
            return r;
        }
    }
}
