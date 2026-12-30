using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    public sealed class Contact
    {
        public Vessel Ship;
        public Blueprint Plan;
        public long Nation;
        public int X,Y,Life,Pending,Repair,TargetX,TargetY;
        public bool Move,Passengers,AtDock,Hit,LandingRun,MilitaryCargo;
        public bool Invasion {get{return Passengers&&(LandingRun||MilitaryCargo);}}
        public long Target;
        public int Doctrine,StrikeX,StrikeY,Impact,Critical,Chance,Result;
        public bool Screened,Flipped,CloseAction;
        public bool War;
        public int Sea;
        public Division Group;
        public Depot Stores;
        public int VX,VY,Mask,FoeX,FoeY;
        public bool Evading,InFlight;
        public Battery Battery;
        public string Zone;
        public string Weapon {get{return Battery==Battery.Guns&&Plan.Hull.Era==10?"电磁炮":Armament.Names[(int)Battery];}}
        public string Outcome {get{return InFlight?"在途":Hit?Armament.Result(Result):"未中";}}
        public int Range {get{return Plan.Reach==0?0:Plan.Hull.Era==4?Plan.Reach:Math.Max(1,Plan.Reach+(Job!=Duty.Sub&&Has(Art.Stars)?2:0)-(Ship.Jammed>0&&Plan.Guns>0?1:0));}}
        public int Tempo {get{return Ship.Engine>0?2:Plan.Speed;}}
        public int Posture
        {
            get
            {
                if(Job==Duty.Carrier||Job==Duty.Support)return 2;
                if(Doctrine==0&&Group!=null&&Group.Engaged&&Range>=9)return 2;
                if(Doctrine==1||Doctrine==2)return Doctrine;
                if(Job==Duty.Raider||Plan.Hull.Era<5||Plan.Plate>Plan.Drive+1)return 1;
                return 2;
            }
        }
        public Heritage Arts;
        public bool Has(Art art){return Arts!=null&&Arts.Has(art);}
        public Duty Job {get{return Passengers||LandingRun?Duty.Transport:Plan.Hull.Duty;}}
        public int Distance(Contact b){int x=X-b.X,y=Y-b.Y;return x*x+y*y;}
        public void Sail(int x,int y,string action)
        {
            TargetX=x;TargetY=y;Ship.Task=action;
            Move=!Passengers&&Job!=Duty.Transport;
        }
    }
    public static class Fleet
    {
        public static int Damage(Blueprint victim,int power,int penetration)
        {
            int armor=Math.Max(0,victim.Plate*(victim.Hull.Era>=8?3:2)+Math.Max(0,victim.Hull.Era-7)*2-penetration);
            int force=Math.Max(2,power-armor);
            int hp=Math.Max(50,victim.Hp);
            return Math.Max(1,(force*100+hp/2)/hp);
        }
        // Cast off from the formation only for a visible local opponent. Keep
        // one tile of slack at bow range and leave a lane after each ram.
        static void CloseIn(Contact a,Contact b)
        {
            a.CloseAction=true;a.FoeX=b.X;a.FoeY=b.Y;
            bool ram=a.Battery==Battery.Ram;
            int dx=b.X-a.X,dy=b.Y-a.Y;
            double d=Math.Sqrt(dx*dx+dy*dy);
            if(d==0){dx=a.Ship.Id<b.Ship.Id?1:-1;d=1;}
            bool reverse=ram?a.Ship.Cooldown>=3&&d<4:d<Math.Max(4,a.Range-2);
            int step=0;
            string order=ram?"抵近":"稳舵待射";
            if(reverse){
                step=-2;order=ram?"退桨脱离":"拉开弩距";
            }else if(d>a.Range&&(!ram||a.Ship.Cooldown<2)){
                step=Math.Max(1,Math.Min(Math.Min(4,a.Tempo),(int)Math.Floor((d-a.Range)/2)));
                order=ram?"加桨冲撞":"接敌占位";
            }
            a.Sail(a.X+(int)Math.Round(dx*step/d),a.Y+(int)Math.Round(dy*step/d),order);
            a.Move=step!=0;
        }
        static void Maneuver(Contact a,Contact target,int range)
        {
            int dx=target.X-a.X,dy=target.Y-a.Y;
            int distance=Math.Max(1,(int)Math.Sqrt(dx*dx+dy*dy));
            int ideal=a.Posture==1?Math.Min(4,range):Math.Max(4,range*4/5);
            int stride=Math.Max(2,Math.Min(9,a.Tempo));
            if(distance>ideal+1)
            {
                int step=Math.Min(stride,distance-ideal);
                a.Sail(a.X+dx*step/distance,a.Y+dy*step/distance,a.Posture==1?"接敌突击":"接敌占位");
            }
            else if(distance<ideal-1&&a.Posture==2)
            {
                int step=Math.Min(stride,ideal-distance);
                a.Sail(a.X-(dx==0&&dy==0?step:dx*step/distance),a.Y-dy*step/distance,"拉开射距");
            }
            else if(a.Plan.Hull.Era>=6&&a.Tempo>=4&&a.Job!=Duty.Carrier)
            {
                int side=(a.Ship.Number%2==0?1:-1)*Math.Min(3,stride);
                a.Sail(a.X+side*dy/distance,a.Y-side*dx/distance,"横切机动");
            }
            else a.Ship.Task="保持战位";
        }
        internal static long Cell(int x,int y){return ((long)x<<32)^(uint)y;}
        internal static bool Sees(Contact a,Contact b,int distance,int fog)
        {
            int sight=a.Plan.Vision+(a.Job==Duty.Scout?(a.Has(Art.Pilot)?16:10):0)+(a.Job==Duty.Carrier?16:0)-(a.Has(Art.Listen)?0:fog);
            if(b.Job!=Duty.Sub&&b.Has(Art.Veil))sight=Math.Max(3,sight-4);
            if(b.Job==Duty.Sub&&b.Ship.Cooldown==0)sight=a.Job==Duty.Escort?16:6;
            return distance<=sight*sight;
        }
        internal static int Roll(long a,long b,int tick,int salt)
        {
            unchecked
            {
                uint n=(uint)(a*337+b*997+tick*173+salt*4787);
                n=(n^(n>>16))*0x7feb352dU;n=(n^(n>>15))*0x846ca68bU;
                return (int)((n^(n>>16))%100);
            }
        }
        // All health deltas are applied by the host after this pass.
        public static void Step(List<Contact> ships,Func<long,long,bool> hostile,int tick,int fog,BattleCommand command=null)
        {
            if(command!=null)
            {
                command.SurveyPorts(ships,hostile,tick);
                foreach(var a in ships)if(a.AtDock&&command.Closed(a.Ship.Home))a.AtDock=false;
            }
            var buckets=new Dictionary<long,List<Contact>>();
            // The order of city enumeration must not change who reserves the first salvo.
            if(command!=null)ships.Sort((a,b)=>a.Ship.Id.CompareTo(b.Ship.Id));
            foreach(var unit in ships)
            {
                unit.Group=null;
                unit.Battery=Armament.Primary(unit.Plan);unit.Mask=0;unit.Zone=null;
                unit.Evading=unit.InFlight=false;
                unit.Pending=unit.Repair=unit.Impact=unit.Result=unit.Critical=unit.Chance=0;
                unit.CloseAction=unit.Move=unit.Hit=unit.Screened=false;unit.Target=0;
                long key=Cell(unit.X>>6,unit.Y>>6);
                List<Contact> cell;
                if(!buckets.TryGetValue(key,out cell))buckets[key]=cell=new List<Contact>();
                cell.Add(unit);
            }
            foreach(var a in ships)
            {
                var v=a.Ship;var p=a.Plan;
                a.VX=v.Tracked?a.X-v.LastX:0;a.VY=v.Tracked?a.Y-v.LastY:0;
                if(a.VX!=0||a.VY!=0){v.BowX=a.VX;v.BowY=a.VY;}
                v.LastX=a.X;v.LastY=a.Y;v.Tracked=true;
                if(v.Defence>0)v.Defence--;
                if(v.Jammed>0)v.Jammed--;
                if(v.Cooldown>0)v.Cooldown--;
                if(v.Fire>0)
                {
                    bool cooled=a.Has(Art.Reactor);
                    v.Fire=Math.Max(0,v.Fire-(cooled?2:1));a.Pending+=cooled?1:2;
                }
                if(v.Leak>0)
                {
                    v.Leak=Math.Max(0,v.Leak-(a.Has(Art.Seal)?2:1));
                    if(!a.Has(Art.Rivet)||tick%2==0)a.Pending++;
                }
                if(!a.AtDock&&tick%8==0&&a.Life<100&&a.Pending==0&&a.Has(Art.Aurora))a.Repair++;
                if(v.Engine>0)v.Engine--;
                if(a.AtDock)
                {
                    if(a.Stores!=null)a.Stores.Service(a);
                    else if(command==null||!command.LocalStores){
                        v.Fire=v.Engine=v.Leak=v.Jammed=0;v.Ammo=p.Ammo;v.Sorties=3;a.Repair+=5;
                    }
                    if(a.Life>=80)v.Retreat=false;
                }
                else if(p.Stores>0&&tick%Math.Max(2,7-p.Stores)==0)
                {
                    if(v.Fire>0)v.Fire--;else if(v.Leak>0)v.Leak--;else if(v.Jammed>0)v.Jammed--;
                }
                if(a.Job!=Duty.Transport&&(a.Life<=25||v.Ammo<=0||(a.Job==Duty.Carrier&&v.Sorties==0)))v.Retreat=true;
            }
            if(command!=null)
            {
                command.Plan(ships,hostile,tick,fog,buckets);
                command.Fire.Advance(ships,hostile,tick);
            }
            var reservations=new Dictionary<long,Dictionary<long,int>>();
            var nearby=new List<Contact>();
            foreach(var a in ships)
            {
                var v=a.Ship;var p=a.Plan;
                if(a.Job==Duty.Transport){v.Task=a.Passengers?"运兵 · 保留原航线":"运输 · 保留原航线";continue;}
                if(v.Retreat){v.Task=a.AtDock&&a.Stores!=null?(v.Ammo==0||a.Job==Duty.Carrier&&v.Sorties==0?"在港待弹":"在港维修"):"撤退补给";continue;}
                var group=a.Group;
                nearby.Clear();
                Contact cargo=null,aid=null;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                {
                    List<Contact> cell;
                    if(!buckets.TryGetValue(Cell((a.X>>6)+dx,(a.Y>>6)+dy),out cell))continue;
                    foreach(var b in cell)
                    {
                        if(b==a||b.Life<=0||a.Sea!=b.Sea)continue;
                        int distance=a.Distance(b);
                        if(b.Nation==a.Nation)
                        {
                            if((b.Job==Duty.Transport||a.Doctrine==3&&(b.Job==Duty.Carrier||b.Job==Duty.Support))&&distance<=1600 &&
                                (cargo==null||distance<a.Distance(cargo)))cargo=b;
                            if(distance<=625 && b.Job!=Duty.Support && (b.Life<85||b.Ship.Ammo<=2||b.Ship.Retreat)
                              && (aid==null||b.Life<aid.Life))aid=b;
                            continue;
                        }
                        if(Sees(a,b,distance,fog)&&hostile(a.Nation,b.Nation))nearby.Add(b);
                    }
                }
                if(a.Job==Duty.Support)
                {
                    if(group==null)v.Task="补给待命";
                    if(group!=null&&group.Engaged&&aid!=null&&a.Distance(aid)>81&&
                        (aid.X-group.GoalX)*(aid.X-group.GoalX)+(aid.Y-group.GoalY)*(aid.Y-group.GoalY)<100)continue;
                    if(aid!=null)
                    {
                        a.Sail(aid.X,aid.Y,"接济 #"+aid.Ship.Number);
                        if(a.Distance(aid)<=(a.Has(Art.Tender)?81:25) && v.Ammo>0)
                        {
                            v.Ammo--;aid.Repair+=5;
                            aid.Ship.Ammo=Math.Min(aid.Plan.Ammo,aid.Ship.Ammo+2);
                            aid.Ship.Sorties=Math.Min(3,aid.Ship.Sorties+1);
                            if(aid.Life>65)aid.Ship.Retreat=false;
                        }
                    }
                    continue;
                }
                bool guard=group==null&&cargo!=null&&(a.Job==Duty.Escort||a.Doctrine==3&&a.Job==Duty.Line);
                Dictionary<long,int> allocated;
                if(!reservations.TryGetValue(a.Nation,out allocated))reservations[a.Nation]=allocated=new Dictionary<long,int>();
                bool local=p.Hull.Era<=6&&a.Range>0&&(group==null||group.Engaged);
                Contact target=null;int best=int.MaxValue;
                foreach(var b in nearby)
                {
                    int d=a.Distance(b);
                    if(!local&&group!=null&&a.Job!=Duty.Scout&&d>a.Range*a.Range)continue;
                    if(guard&&cargo.Distance(b)>(a.Has(Art.Convoy)?676:400))continue;
                    int assigned;allocated.TryGetValue(b.Ship.Id,out assigned);
                    int score=(guard?cargo.Distance(b)*2+d/4:d)+assigned*110+b.Life;
                    if(group!=null)
                    {
                        // Focus the enemy centre, but reserve damage rather than wasting
                        // every broadside on the first almost-sunk ship.
                        score=d/2+b.Life+assigned*30;
                        if(b.Ship.Id==group.Focus)score-=420;
                        if(b.Job==Duty.Line||b.Job==Duty.Carrier)score-=190;
                        if(b.Job==Duty.Transport||b.Job==Duty.Scout)score+=320;
                        if(group.Covered(b))score+=1200;
                    }
                    if((a.Job==Duty.Raider||a.Job==Duty.Sub)&&b.Job==Duty.Transport)score-=260;
                    if(a.Job==Duty.Sub&&b.Job==Duty.Carrier)score-=220;
                    if(a.Job==Duty.Carrier&&b.Job==Duty.Escort&&b.Plan.Hull.Era>=8)score+=120;
                    if(a.Job==Duty.Escort&&b.Job==Duty.Sub)score-=Armament.Screen(p)&&d<=100?850:170;
                    if(local)score=d*10+assigned*80+(b.Range==0?120:0)+b.Life/5;
                    if(b.Invasion&&!b.Ship.Retreat&&assigned<2)
                        score-=a.Job==Duty.Escort||a.Job==Duty.Raider||a.Job==Duty.Sub?1500:620;
                    if(d>a.Range*a.Range&&a.Range>0)score+=2500;
                    if(score<best){target=b;best=score;}
                }
                if(group==null)v.Task="巡逻";
                if(guard&&(target==null||a.Distance(cargo)>144))
                {
                    int side=(v.Number%2==0?1:-1);
                    a.Sail(cargo.X+side*4,cargo.Y+2,"护航 #"+cargo.Ship.Number);
                    if(target==null||a.Distance(cargo)>144)continue;
                }
                if(target==null)continue;
                int range=a.Range;
                if(a.Job==Duty.Scout)
                {
                    if(group==null||a.Distance(target)<144)a.Sail(a.X+(a.X-target.X),a.Y+(a.Y-target.Y),"侦察脱离");
                    continue;
                }
                if(local)CloseIn(a,target);
                else if(guard)a.Sail((cargo.X*2+target.X)/3,(cargo.Y*2+target.Y)/3,"拦截");
                else if(group==null)Maneuver(a,target,range);
                int distance2=a.Distance(target);
                if(Armament.Screen(p)&&target.Job==Duty.Sub&&distance2<=100)a.Battery=Battery.Depth;
                a.Mask=Armament.Arc(a,target);
                // A short lateral leg exposes both turret banks on the NEXT salvo.
                if(a.Battery==Battery.Guns&&!guard&&p.Guns>=2&&v.Jammed==0&&Armament.Count(a.Mask)<p.Guns&&
                    a.Tempo>=3&&distance2>16&&distance2+16<=range*range&&(group==null||group.Engaged))
                {
                    double step=(v.Number%2==0?1:-1)*Math.Min(4,a.Tempo)/Math.Sqrt(distance2);
                    a.Sail(a.X+(int)Math.Round((target.Y-a.Y)*step),a.Y-(int)Math.Round((target.X-a.X)*step),"转舷齐射");
                }
                if(v.Cooldown>0||a.Distance(target)>range*range)continue;
                int count;allocated.TryGetValue(target.Ship.Id,out count);allocated[target.Ship.Id]=count+1;
                a.StrikeX=target.X;a.StrikeY=target.Y;
                v.Task=(target.Invasion?"拦截登陆舰":v.Task)+" · "+a.Weapon;
                a.Target=target.Ship.Id;v.Ammo--;
                if(group!=null){group.Shots++;group.Reserve(a,target);}
                if(a.Arts!=null)a.Arts.Inspire(2);
                if(a.Job==Duty.Carrier)v.Sorties--;
                if(a.Battery==Battery.Ram)a.Pending+=2;
                v.Cooldown=(a.Job==Duty.Carrier?5:a.Job==Duty.Sub?4:a.Battery==Battery.Depth?2:a.Battery==Battery.Ballista?5:a.Battery==Battery.Ram?4:p.Hull.Era==10?2:3)+(v.Engine>0?2:0);
                if(guard&&a.Has(Art.Swarm)||a.Life<50&&a.Has(Art.Tide))v.Cooldown--;
                int chance=85+Math.Max(0,p.Hull.Era-6)*3+Math.Min(10,(p.Hull.Era-target.Plan.Hull.Era)*4)-25*a.Distance(target)/(range*range)-fog*2+Math.Min(5,p.Drive);
                chance-=Math.Max(0,target.Tempo-4)*3;
                if(v.Jammed>0)chance-=18;
                if(a.Battery==Battery.Depth)chance+=8;
                if(count>0&&a.Has(Art.Salvo))chance+=10;
                if(a.Job==Duty.Sub&&a.Distance(target)<=64&&a.Has(Art.Ambush))chance+=15;
                a.Chance=Math.Max(8,Math.Min(97,chance));
                int power=Armament.Force(a);
                if(p.Plate>=2&&a.Has(Art.Siege))power+=3;
                if(a.Distance(target)<=16&&a.Has(Art.Hook))power+=3;
                if(count>0&&a.Has(Art.Pack))power+=3;
                if(command!=null&&Armament.Delayed(a.Battery))
                {
                    command.Fire.Launch(a,target,power,tick);continue;
                }
                if(Roll(v.Id,target.Ship.Id,tick,1)>=a.Chance)continue;
                a.Hit=true;
                if(group!=null)group.Hits++;
                if(a.Job==Duty.Raider&&target.Job==Duty.Transport&&a.Has(Art.Raid))v.Ammo=Math.Min(p.Ammo,v.Ammo+1);
                a.Impact=Armament.Strike(a.Battery,target,a.X,a.Y,power,Roll(v.Id,target.Ship.Id,tick,2),out a.Result,out a.Zone);
            }
            if(command!=null)command.Fire.Warn();
            // Resolve new module damage after all shots, so ship iteration order cannot cancel return fire.
            foreach(var a in ships)
            {
                if((a.Critical&2)!=0)a.Ship.Fire=3;
                if((a.Critical&4)!=0)a.Ship.Engine=5;
                if((a.Critical&8)!=0)a.Ship.Leak=4;
                if((a.Critical&16)!=0)a.Ship.Jammed=6;
                if((a.Critical&32)!=0){a.Ship.Ammo/=2;a.Ship.Fire=5;}
            }
        }
    }
}
