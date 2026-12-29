using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public sealed partial class BattleCommand
    {
        public readonly Dictionary<long,long> FocusPort=new Dictionary<long,long>();
        public sealed class Watch
        {
            public long Owner,Enemy;
            public int Pressure,Threat,Defence,Seen;
            public bool Closed {get{return Pressure>=6;}}
        }
        public readonly Dictionary<long,Watch> Watches=new Dictionary<long,Watch>();
        public bool Closed(long id)
        {
            Watch w;return id>0&&Watches.TryGetValue(id,out w)&&w.Closed;
        }
        public int SiegeCount(long nation)
        {
            int n=0;foreach(var w in Watches.Values)if(w.Owner==nation&&w.Closed)n++;
            return n;
        }
        static int Weight(Contact a)
        {
            if(a.Job==Duty.Transport||a.Range<=0||a.Life<=0||a.Ship.Ammo<=0||a.Ship.Retreat)return 0;
            if(a.Job==Duty.Sub&&a.Ship.Cooldown==0)return 0;
            return 1+a.Plan.Attack/10+(a.Job==Duty.Line?2:0);
        }
        // Count observed rounds, not elapsed world years. Fast-forward must not invent a siege.
        public void SurveyPorts(List<Contact> ships,Func<long,long,bool> hostile,int tick)
        {
            var power=new Dictionary<long,int>();var count=new Dictionary<long,int>();
            foreach(var p in Ports)
            {
                if(p.Id<=0)continue;
                Watch w;
                if(!Watches.TryGetValue(p.Id,out w)||w.Owner!=p.Nation)
                    Watches[p.Id]=w=new Watch{Owner=p.Nation,Seen=-1};
                if(w.Seen==tick)continue;
                w.Seen=tick;w.Defence=w.Threat=0;
                power.Clear();count.Clear();
                foreach(var a in ships)
                {
                    if(a.Sea!=p.Sea||!a.War)continue;
                    int merit=Weight(a);if(merit==0)continue;
                    int dx=p.X-a.X,dy=p.Y-a.Y,d=dx*dx+dy*dy;
                    if(a.Nation==p.Nation){if(d<=324)w.Defence+=merit;continue;}
                    if(d>256||!hostile(p.Nation,a.Nation))continue;
                    int prior;power.TryGetValue(a.Nation,out prior);power[a.Nation]=prior+merit;
                    count.TryGetValue(a.Nation,out prior);count[a.Nation]=prior+1;
                }
                long enemy=0;
                foreach(var pair in power)
                    if(count[pair.Key]>=2&&(pair.Value>w.Threat||pair.Value==w.Threat&&pair.Key<enemy))
                    {enemy=pair.Key;w.Threat=pair.Value;}
                if(w.Enemy!=enemy)w.Pressure=0;
                w.Enemy=enemy;
                if(w.Threat>w.Defence)w.Pressure=Math.Min(9,w.Pressure+1);
                else w.Pressure=Math.Max(0,w.Pressure-4);
            }
            if(Watches.Count>0)
            {
                var expired=new List<long>();
                foreach(var kv in Watches)if(kv.Value.Seen!=tick)expired.Add(kv.Key);
                foreach(var id in expired)Watches.Remove(id);
            }
        }
    }

    public sealed partial class Division
    {
        public string Mission;
        public long Objective;
        public bool Holding;
        public int OnStation;
        bool EligibleReport(Contact b,BattleCommand command,Func<long,long,bool> hostile)
        {
            return b.Nation!=Nation&&b.Sea==Sea&&b.Life>0&&!b.Ship.Retreat&&b.Ship.Ammo>0&&Power(b)>0&&
                (b.Job!=Duty.Sub||b.Ship.Cooldown>0)&&hostile(Nation,b.Nation)&&command.SectorContact(Nation,b.X,b.Y);
        }
        public void Campaign(BattleCommand command,List<Contact> fleet,Division old,Func<long,long,bool> hostile)
        {
            if(Tracking||Engaged)return; // A positive sighting always wins over an itinerary.
            int best=int.MinValue;
            foreach(var p in command.Ports)
            {
                if(p.Sea!=Sea)continue;
                int dx=p.X-leader.X,dy=p.Y-leader.Y,d=(int)Math.Sqrt(dx*dx+dy*dy);
                BattleCommand.Watch w;
                if(!command.Watches.TryGetValue(p.Id,out w))continue;
                bool own=p.Nation==Nation;
                if(own?w.Threat<=0:!hostile(Nation,p.Nation))continue;
                int score=own?(w.Closed?1200:800)+w.Threat*4:300;
                if(!own&&command.FocusPort.TryGetValue(Nation,out var port)&&port==p.Id)score+=150;
                score-=Math.Min(d,260);
                if(!own&&w.Closed&&w.Enemy!=Nation)score-=260;
                if(old!=null&&old.Objective==p.Id)score+=65;
                if(score<=best)continue;
                best=score;Objective=p.Id;Opponent=own?w.Enemy:p.Nation;GoalX=p.X;GoalY=p.Y;
                Mission=own?"驰援母港":"封锁敌港";
            }
            foreach(var a in fleet)
            {
                if((!a.Passengers&&!a.LandingRun)||a.Nation!=Nation||a.Sea!=Sea||a.Life<=0)continue;
                bool underway=a.LandingRun||a.VX!=0||a.VY!=0;
                if(!underway&&(old==null||old.Objective!=-a.Ship.Id||old.OnStation>=8))continue;
                int distance=leader.Distance(a);if(!a.LandingRun&&distance>64*64)continue;
                int score=a.LandingRun?625:475-distance/32;if(score<=best)continue;
                best=score;Mission="掩护登陆";Objective=-a.Ship.Id;
                GoalX=a.X+Math.Max(-6,Math.Min(6,a.VX*2));
                GoalY=a.Y+Math.Max(-6,Math.Min(6,a.VY*2));
            }
            // Use only sectors where we have a presence. A reported task force
            // beats a static blockade, never a home relief or a landing convoy.
            if(command.SectorContact!=null&&best<475)
            {
                var sightings=new List<Contact>();
                foreach(var unit in fleet)if(EligibleReport(unit,command,hostile))sightings.Add(unit);
                foreach(var b in sightings)
                {
                    int strength=0;
                    foreach(var z in sightings)
                        if(z.Nation==b.Nation&&b.Distance(z)<=20*20&&++strength>=9)break;
                    if(strength<3)continue;
                    int px=b.X/8*8+4,py=b.Y/8*8+4;
                    int score=365+Math.Min(9,strength)*10-Math.Min(55,(int)Math.Sqrt(leader.Distance(b))/3);
                    if(old!=null&&old.Sweeping&&old.Opponent==b.Nation&&old.GoalX==px&&old.GoalY==py)score+=28;
                    if(score<=best)continue;
                    best=score;Objective=0;Sweeping=true;Mission="战区截击";
                    Opponent=b.Nation;GoalX=px;GoalY=py;
                }
            }
            if(Mission==null)return;
            int x=GoalX-leader.X,y=GoalY-leader.Y;
            Holding=!Sweeping&&x*x+y*y<=14*14;
            OnStation=Holding?(old!=null&&old.Objective==Objective?old.OnStation+1:1):0;
            Progress(old,(int)Math.Sqrt(x*x+y*y),old!=null&&old.Objective==Objective&&old.Mission==Mission&&
                (!Sweeping||old.Opponent==Opponent));
            Strategy=Mission;
            if(Rally&&Bypass==0)return;
            Rally=false;Departed=1;
            Phase=Mission=="封锁敌港"&&Holding?(command.Closed(Objective)?"封锁维持":"争夺港口"):Mission;
            int slot=0;
            foreach(var a in Members)
            {
                if(Holding)
                {
                    // Rotate through a screen instead of stacking every vessel on the dock tile.
                    double angle=(slot++*2*Math.PI/Members.Count)+(OnStation/8)*.5;
                    int radius=a.Job==Duty.Carrier||a.Job==Duty.Support?15:a.Job==Duty.Escort?7:10;
                    a.Sail(GoalX+(int)Math.Round(Math.Cos(angle)*radius),GoalY+(int)Math.Round(Math.Sin(angle)*radius),Phase);
                }
                else
                {
                    int stride=Math.Min(10,Math.Max(4,a.Tempo+2));
                    double f=Math.Min(1,stride/Math.Max(1,Math.Sqrt(x*x+y*y)));
                    int offset=slot==0?0:((slot%2==1?1:-1)*(2+slot%5));slot++;
                    int tx=leader.X+(int)Math.Round(x*f),ty=leader.Y+(int)Math.Round(y*f);
                    if(Math.Abs(x)>Math.Abs(y))ty+=offset;else tx+=offset;
                    if(Bypass>0){tx=GoalX;ty=GoalY;Phase="绕障远征";}
                    a.Sail(tx,ty,Phase);
                }
            }
        }
    }

    public static class CoastalCombat
    {
        public static int Bombard(Contact a,Fort fort,int index)
        {
            var v=a.Ship;
            if(!a.War||a.Target!=0||a.Evading||v.Retreat||v.Ammo<2||v.Cooldown>0||v.Jammed>0||
                a.Life<=25||a.Plan.Hull.Era<7||a.Plan.Guns<1||a.Passengers||
                a.Job!=Duty.Line&&a.Job!=Duty.Escort||fort.Cells==null||!fort.Intact(index))return 0;
            var cell=fort.Cells[index];
            int dx=cell.X-a.X,dy=cell.Y-a.Y;
            if(dx*dx+dy*dy>a.Range*a.Range)return 0;
            int hp=fort.Hp[cell.Part];
            int power=Math.Max(3,a.Plan.Attack*(a.Job==Duty.Line?2:1)/3-fort.Tier[cell.Part]/2);
            fort.Assault(cell.Part,false,power);
            v.Ammo-=2;v.Cooldown=5;v.Task="压制岸防";
            return hp-fort.Hp[cell.Part];
        }
    }
}
