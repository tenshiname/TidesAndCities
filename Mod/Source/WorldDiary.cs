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
        public bool Sent;
    }
    internal sealed class Front {
        public long A,B,UnitA,UnitB,City;
        public int Id,Last,X,Y,Blows,Damage,Breaches,First,Retreats,Flanks;
        public string Stage=>Siege?(Breaches>0?"防线突破":Damage>100?"强攻城垣":"围攻"):Retreats>Flanks&&Retreats>2?"撤离重整":Flanks>1?"侧翼包抄":Blows>=25?"混战":"接敌";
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
            if(breach)f.Breaches++;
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
