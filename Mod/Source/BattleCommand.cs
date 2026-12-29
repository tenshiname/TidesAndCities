using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    // Reconstructed from live ships on load. Only last reports, never enemy Actor references,
    // survive a tick. No plan can borrow scouts or escorts from a different sea.
    public sealed partial class BattleCommand
    {
        public struct Anchorage
        {
            public long Nation,Id;
            public int Sea,X,Y;
            public Anchorage(long owner,int sea,int x,int y,long id=0){Id=id;Nation=owner;Sea=sea;X=x;Y=y;}
        }
        // Strategic reports give a coarse search area, never a fire-control lock.
        public Func<long,Anchorage,bool> WithinReach;
        public bool LocalStores;
        public Func<long,int,int,bool> SectorContact;
        public readonly List<Anchorage> Ports=new List<Anchorage>();
        public readonly List<Division> Groups=new List<Division>();
        Dictionary<long,Division> previous=new Dictionary<long,Division>();
        public readonly FireControl Fire=new FireControl();
        public void Reset(){Watches.Clear();FocusPort.Clear();Ports.Clear();Groups.Clear();previous.Clear();Fire.Reset();}
        public Division Largest(long nation)
        {
            Division best=null;
            foreach(var g in Groups)if(g.Nation==nation&&(best==null||g.Strength>best.Strength))best=g;
            return best;
        }
        internal void Plan(List<Contact> ships,Func<long,long,bool> hostile,int tick,int fog,
            Dictionary<long,List<Contact>> grid)
        {
            Groups.Clear();
            var next=new Dictionary<long,Division>();
            foreach(var a in ships)
            {
                if(!a.War||a.Doctrine!=0||a.Job==Duty.Transport||a.Ship.Retreat||a.Life<=0)continue;
                Division group=null;
                foreach(var g in Groups)if(g.Nation==a.Nation&&g.Sea==a.Sea){group=g;break;}
                if(group==null){group=new Division(a.Nation,a.Sea);Groups.Add(group);}
                group.Add(a);
            }
            for(int i=Groups.Count-1;i>=0;i--)
            {
                var g=Groups[i];
                if(g.Strength<3){Groups.RemoveAt(i);continue;}
                Division memory=null;
                foreach(var a in g.Members)
                {
                    Division old;
                    if(previous.TryGetValue(a.Ship.Id,out old)&&old.Nation==g.Nation&&
                        (memory==null||old.Flag==a.Ship.Id))memory=old;
                    a.Group=g;next[a.Ship.Id]=g;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    {
                        List<Contact> cell;
                        if(!grid.TryGetValue(Fleet.Cell((a.X>>6)+dx,(a.Y>>6)+dy),out cell))continue;
                        foreach(var b in cell)
                            if(b.Nation!=a.Nation&&b.Sea==a.Sea&&b.Life>0&&Fleet.Sees(a,b,a.Distance(b),fog)&&
                               hostile(a.Nation,b.Nation))g.Observe(b);
                    }
                }
                g.Issue(memory,Ports,hostile,tick,WithinReach);
                g.Campaign(this,ships,memory,hostile);
            }
            previous=next;
        }
    }
    public sealed partial class Division
    {
        public readonly long Nation;
        public readonly int Sea;
        public long Flag,Focus,Opponent;
        public int Strength,Ready,EnemyCount,GoalX,GoalY,LastReport,Since,Shots,Hits;
        public bool Rally,Tracking,Engaged;
        public int Stale,BestDistance=int.MaxValue,Departed;
        public bool Sweeping;
        public int Bypass;
        public string Strategy="搜索";
        void Progress(Division old,int range,bool same)
        {
            BestDistance=range;Stale=Bypass=0;
            if(!same||old==null||old.Flag!=Flag||Engaged||Holding||range<=5)return;
            // Measure against the best range, not just the immediately preceding
            // sample: bobbing two squares back and forth is not progress.
            BestDistance=Math.Min(range,old.BestDistance);
            Stale=range<old.BestDistance?0:old.Stale+1;
            Bypass=Math.Max(0,old.Bypass-1);
            if(Stale>=10&&Bypass==0){Bypass=12;Stale=0;BestDistance=range;}
        }
        public string Phase;
        public readonly List<Contact> Members=new List<Contact>();
        readonly HashSet<Contact> reports=new HashSet<Contact>();
        readonly Dictionary<long,int> committed=new Dictionary<long,int>();
        public bool Covered(Contact target)
        {
            int reserved;
            return committed.TryGetValue(target.Ship.Id,out reserved)&&reserved>=target.Life;
        }
        public void Reserve(Contact a,Contact target)
        {
            ReserveStrike(a.Battery,target,Armament.Force(a),a.X,a.Y,100);
        }
        public void ReserveStrike(Battery kind,Contact target,int power,int x,int y,int chance)
        {
            int old;committed.TryGetValue(target.Ship.Id,out old);
            string zone;
            int pen=Armament.Penetration(kind,target,x,y,out zone);
            committed[target.Ship.Id]=old+Fleet.Damage(target.Plan,power-(target.Has(Art.Belt)?1:0),pen)*chance/100;
        }
        Contact leader;
        int rallyX,rallyY;
        public Division(long nation,int sea){Nation=nation;Sea=sea;}
        static int Power(Contact a)
        {
            switch(a.Job){
                case Duty.Line:return 6;
                case Duty.Carrier:return 5;
                case Duty.Escort:return 3;
                case Duty.Raider:case Duty.Sub:return 2;
                default:return 0;
            }
        }
        public void Add(Contact a)
        {
            Members.Add(a);
            if(Power(a)>0)Strength++;
        }
        public void Observe(Contact b){reports.Add(b);}
        public string Summary()
        {
            return Phase+"  ·  旗舰 #"+leader.Ship.Number+"    战舰 "+Strength+"    在阵 "+Ready+
                "    发现敌舰 "+EnemyCount+"    本轮发射 "+Shots+"    本轮命中 "+Hits;
        }
        // A distant cluster of large warships outranks a nearby decoy. Near ties stick
        // to the previous objective. Distinct observers cannot inflate the threat count.
        Contact Priority(long prior)
        {
            Contact best=null;int score=int.MinValue;
            foreach(var b in reports)
            {
                if(Power(b)==0&&!b.Invasion)continue;
                int concentration=0;
                foreach(var other in reports)
                    if(other.Nation==b.Nation&&b.Distance(other)<=225)concentration+=Power(other);
                int value=concentration*15+Power(b)*7-Math.Min(125,(int)Math.Sqrt(leader.Distance(b)))+
                    (b.Ship.Id==prior?28:0);
                if(b.Invasion)value+=160;
                if(value>score||value==score&&b.Ship.Id<best.Ship.Id){score=value;best=b;}
            }
            return best;
        }
        static int Rank(Contact a){return Power(a)*1000+a.Plan.Hp+a.Life;}
        public void Issue(Division old,List<BattleCommand.Anchorage> ports,Func<long,long,bool> hostile,int tick,Func<long,BattleCommand.Anchorage,bool> within=null)
        {
            Members.Sort((a,b)=>a.Ship.Id.CompareTo(b.Ship.Id));
            int bestRank=-1;
            foreach(var a in Members)
            {
                if(Power(a)==0)continue;
                int rank=Rank(a)+(old!=null&&a.Ship.Id==old.Flag?350:0);
                if(rank>bestRank){leader=a;bestRank=rank;}
            }
            Flag=leader.Ship.Id;
            foreach(var a in Members)if(Power(a)>0&&leader.Distance(a)<=18*18)Ready++;
            var target=Priority(old==null?0:old.Focus);
            if(target!=null)
            {
                Tracking=true;Focus=target.Ship.Id;Opponent=target.Nation;
                GoalX=target.X;GoalY=target.Y;LastReport=tick;
                foreach(var b in reports)if(b.Nation==Opponent&&target.Distance(b)<=225&&Power(b)>0)EnemyCount++;
                Engaged=leader.Distance(target)<=24*24;
            }
            else if(old!=null&&old.Tracking&&tick-old.LastReport<=10&&hostile(Nation,old.Opponent))
            {
                // Sail to the last sighting only. A lost contact never grants fire control.
                Tracking=true;Opponent=old.Opponent;GoalX=old.GoalX;GoalY=old.GoalY;LastReport=old.LastReport;
            }
            else
            {
                int closest=int.MaxValue;
                foreach(var p in ports)
                {
                    if(p.Sea!=Sea||p.Nation==Nation||!hostile(Nation,p.Nation)||within!=null&&!within(Nation,p))continue;
                    int x=p.X-leader.X,y=p.Y-leader.Y;
                    int d=x*x+y*y;
                    if(old!=null&&!old.Tracking&&old.GoalX==p.X&&old.GoalY==p.Y)d=d*3/4;
                    if(d>=closest)continue;
                    closest=d;Opponent=p.Nation;GoalX=p.X;GoalY=p.Y;
                }
                if(closest==int.MaxValue){GoalX=leader.X;GoalY=leader.Y;}
            }
            int range=(int)Math.Sqrt((GoalX-leader.X)*(GoalX-leader.X)+(GoalY-leader.Y)*(GoalY-leader.Y));
            if(old!=null)Departed=old.Departed;
            Progress(old,range,old!=null&&old.Opponent==Opponent&&old.Tracking==Tracking&&
                (Tracking||old.GoalX==GoalX&&old.GoalY==GoalY));
            Strategy=Engaged?(EnemyCount>Strength?"集中防御":leader.Job==Duty.Carrier?"航空压制":"战列集火"):Tracking?"截击":"远征";
            // Quorum hysteresis: assemble at 2/3, reform below 1/2. Do not wait
            // forever on an unreachable straggler or freeze under a direct attack.
            bool assembling=old==null||old.Rally;
            bool scattered=Ready*2<Strength&&(old==null||tick-old.Since>=12);
            Since=old==null?tick:old.Since;
            Rally=Departed==0&&Bypass==0&&!Engaged&&((assembling&&Ready*3<Strength*2&&tick-Since<20)||(!assembling&&scattered));
            if(!Rally)Departed=1;
            if(old==null||old.Rally!=Rally)Since=tick;
            rallyX=old!=null&&old.Rally?old.rallyX:leader.X;
            rallyY=old!=null&&old.Rally?old.rallyY:leader.Y;
            Phase=Rally?"战前集结":Engaged?"舰队决战":Tracking?(target==null?"搜索失联海域":"截击主力"):
                Opponent!=0?"向敌港推进":"海域待机";
            if(target!=null&&target.Invasion&&!Rally)Phase=Strategy="拦截登陆舰";
            int[] slots=new int[8];
            foreach(var a in Members)
            {
                int k=slots[(int)(a.Job==Duty.Sub?Duty.Raider:a.Job)]++;
                Station(a,k);
            }
        }
        void Station(Contact a,int index)
        {
            bool flag=a==leader;
            int side=index%2==0?1:-1;
            int rank=index/2;
            int offset=flag?0:side*(3+rank%4*3);
            int advance=0,standOff=0;
            string task;
            switch(a.Job)
            {
                case Duty.Escort:advance=5;standOff=8;task="前卫屏护";break;
                case Duty.Raider:case Duty.Sub:
                    advance=3;offset+=side*6;standOff=6;task="侧翼包抄";break;
                case Duty.Carrier:advance=-7;standOff=22;task="后列航空";break;
                case Duty.Support:advance=-10;standOff=25;task="后列补给";break;
                case Duty.Scout:advance=11;standOff=20;task="前出索敌";break;
                default:standOff=12;task="战列齐进";break;
            }
            if(flag){offset=0;advance=0;}
            int dx=GoalX-leader.X,dy=GoalY-leader.Y;
            double distance=Math.Sqrt(dx*dx+dy*dy);
            double ux=distance<1?1:dx/distance,uy=distance<1?0:dy/distance;
            int x=leader.X,y=leader.Y;
            if(Rally){x=rallyX;y=rallyY;task="集结";}
            else if(Engaged)
            {
                if(a.Range>0)standOff=Math.Min(standOff,Math.Max(2,a.Range-2));
                if(a.Range>0&&a.Range<=8)offset=Math.Sign(offset)*Math.Min(Math.Abs(offset),a.Range/2);
                x=GoalX;y=GoalY;advance=-standOff;
                if(flag)task="旗舰决战";
            }
            else if(Tracking||Opponent!=0)
            {
                int stride=Math.Min(8,Math.Max(0,(int)distance-(Tracking?0:10)));
                advance+=stride;
                if(flag)task=Tracking?"引导截击":"领航进军";
            }
            else task="海域集结";
            advance-=rank/4*4;
            if(Engaged&&Strategy=="集中防御")offset=offset*2/3;
            int tx=x+(int)Math.Round(ux*advance-uy*offset);
            int ty=y+(int)Math.Round(uy*advance+ux*offset);
            if(a.Distance(leader)>26*26&&!flag)
            {
                tx=leader.X-(int)Math.Round(uy*offset);
                ty=leader.Y+(int)Math.Round(ux*offset);
                task="追赶旗舰";
            }
            if(!Rally&&!Engaged&&Opponent!=0&&Bypass>0)
            {tx=GoalX;ty=GoalY;task="绕障远征";}
            a.Sail(tx,ty,task);
            a.Move=Math.Abs(tx-a.X)+Math.Abs(ty-a.Y)>1;
        }
    }
}
