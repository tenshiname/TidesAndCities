using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    // No references to Unity objects survive an update. A chapter belongs to one loaded map.
    internal enum NewsKind { Era, City, Hunger, Exodus, Launch, Fleet, Field, Siege, Breach, Result, People, Trade, Campaign }
    internal sealed class DispatchNote {
        public NewsKind Kind;
        public long Nation,City;
        public int X,Y,Tick,Action,Times=1;
        public string Text;
        public BattleSheet Sheet;
        public bool Sent;
    }
    internal enum Stance { Line, Envelop, Commit, Withdraw, Pursue }
    // Momentum belongs to the local engagement. The order is held for several
    // ticks so that one reinforcement cannot reverse the entire formation.
    internal sealed class Wing {
        internal Stance Order;
        internal int Morale=70,Men,Until,Reserves;
        internal string Label=>Order==Stance.Envelop?"包抄":Order==Stance.Commit?"投入预备队":
            Order==Stance.Withdraw?"撤退":Order==Stance.Pursue?"追击":"列阵";
        internal void Assess(int now,int strength,int enemy,int fit,int race,bool hungry){
            int loss=Men==0?0:Math.Max(0,Men-strength)*100/Men;
            Men=strength;
            int ratio=Math.Min(160,100*strength/Math.Max(1,enemy));
            int aim=fit/2+ratio/4+(race==3?9:race==2?6:0)-(hungry?18:0);
            Morale=Math.Max(0,Math.Min(100,(Morale*2+aim)/3-Math.Min(32,loss/2)));
            if(Morale<=26||ratio<40&&fit<55){Order=Stance.Withdraw;Until=now+10;}
            else if(now>=Until){
                Order=Morale<43||ratio<80?Stance.Commit:ratio>=(race==3?98:race==2?135:115)?Stance.Envelop:Stance.Line;
                Until=now+6;
            }
            Reserves=Order==Stance.Withdraw||Order==Stance.Commit?0:strength/(race==3?8:race==2?4:5);
        }
        internal void Chase(Wing foe,int now){
            if(foe.Order==Stance.Withdraw&&Order!=Stance.Withdraw&&Morale>=50&&Men>=foe.Men){
                Order=Stance.Pursue;Until=now+6;Reserves=0;
            }
        }
    }
    internal sealed class BattleSheet {
        internal string Title,Summary,Left,Right,Detail,Last;
        internal int Start,End,A,B;
    }
    internal sealed class Casualties {
        readonly HashSet<long> hurt=new HashSet<long>(),dead=new HashSet<long>();
        internal int Killed=>dead.Count;
        internal int Wounded=>hurt.Count;
        internal int Total=>Killed+Wounded;
        internal int Damage;
        internal void Accept(long id,int amount,bool killed){
            if(amount<=0||dead.Contains(id))return;
            Damage+=amount;
            if(killed){hurt.Remove(id);dead.Add(id);}else hurt.Add(id);
        }
    }
    internal sealed class Front {
        public readonly Casualties LossA=new Casualties(),LossB=new Casualties();
        public int Fire,Shells;
        public string Recent,NameA,NameB,Town;
        public int FirstGap=-1;
        public void Loss(long nation,long id,int hp,bool killed,string source){
            if(nation!=A&&nation!=B)return;
            (nation==A?LossA:LossB).Accept(id,hp,killed);
            if(source=="枪击")Fire++;
            if(source=="车炮"||source=="舰炮"||source=="塔射")Shells++;
            Recent=source+" · "+(nation==A?"甲":"乙")+"方"+(killed?"阵亡":"受击")+"  −"+hp;
        }
        public readonly Wing Left=new Wing(),Right=new Wing();
        public int NextPlan,Orders,Reserves;
        public string Formation=>Left.Label+" "+Left.Morale+"  /  "+Right.Label+" "+Right.Morale;
        public long A,B,UnitA,UnitB,City;
        public int Id,Last,X,Y,Blows,Damage,Breaches,First,Retreats,Flanks;
        public string Stage=>Siege?(Breaches>0?"防线突破":Damage>100?"强攻城垣":"围攻"):Orders>0?Left.Label+" · "+Right.Label:Retreats>Flanks&&Retreats>2?"撤离重整":Flanks>1?"侧翼包抄":Blows>=25?"混战":"接敌";
        public bool Announced;
        public bool Siege=>City>=0;
    }
    internal sealed class WorldDiary {
        public readonly List<DispatchNote> Lines=new List<DispatchNote>();
        public readonly List<Front> Active=new List<Front>();
        public const int Quiet=12;
        int serial,next;
        public void Clear(){Lines.Clear();Active.Clear();next=serial=0;}
        public Front Hit(int now,long a,long b,long town,int x,int y,long unit,long target,int amount,bool breach){
            Front f=null;int best=25*25;
            foreach(var v in Active){
                if(v.City!=town||now-v.Last>Quiet||!(v.A==a&&v.B==b||v.A==b&&v.B==a))continue;
                int d=(x-v.X)*(x-v.X)+(y-v.Y)*(y-v.Y);
                if(d<best){best=d;f=v;}
            }
            if(f==null){
                if(Active.Count>=48)return null;
                f=new Front{First=now,Id=++serial,A=a,B=b,City=town};Active.Add(f);
            }
            f.X=x;f.Y=y;f.Last=now;f.Blows++;f.Damage+=amount;
            if(breach){f.Breaches++;if(f.FirstGap<0)f.FirstGap=now;}
            if(a==f.A){f.UnitA=unit;f.UnitB=target;}else{f.UnitB=unit;f.UnitA=target;}
            return f;
        }
        public void Add(int now,NewsKind kind,long nation,long city,int x,int y,string label,int action=0){
            if(x<0||y<0)return;
            DispatchNote row=null;
            for(int i=0;i<Lines.Count;i++){
                var n=Lines[i];if(now-n.Tick>24)break;
                if(n.Kind!=kind||n.Nation!=nation||n.City!=city||n.Action!=action)continue;
                row=n;Lines.RemoveAt(i);row.Times++;break;
            }
            if(row==null)row=new DispatchNote{Kind=kind,Nation=nation,City=city,Action=action};
            row.Text=label;row.X=x;row.Y=y;row.Tick=now;
            Lines.Insert(0,row);
            if(Lines.Count>64)Lines.RemoveAt(64);
        }
        public DispatchNote Pop(int now){
            if(now<next)return null;
            DispatchNote pick=null;int best=0;
            foreach(var n in Lines){
                if(now-n.Tick>12)break;
                if(n.Sent)continue;
                int rank=n.Kind==NewsKind.Breach?5:n.Kind==NewsKind.Fleet||n.Kind==NewsKind.Siege?4:
                    n.Kind==NewsKind.Field||n.Kind==NewsKind.Era||n.Kind==NewsKind.Hunger?3:
                    n.Kind==NewsKind.Result||n.Kind==NewsKind.Trade?0:1;
                if(rank>best){best=rank;pick=n;}
            }
            if(pick!=null){pick.Sent=true;next=now+6;}
            return pick;
        }
    }
}
