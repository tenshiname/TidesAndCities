using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    // Ephemeral, per-world. Keep IDs only: Contact objects are replaced each tick.
    public sealed class Engagement
    {
        public int Start,LostA,LostB;
        public string Latest,NameA,NameB;
        public int Id,Sea,X,Y,AnchorX,AnchorY,Last,Shots,Hits,Sunk;
        public long War,SideA,SideB;
        public bool Shore;
        readonly Dictionary<long,int> seen=new Dictionary<long,int>();
        readonly List<long> expired=new List<long>();
        public int Count {get{return seen.Count;}}
        public int Distance(int x,int y){return (x-X)*(x-X)+(y-Y)*(y-Y);}
        public bool Saw(long id)=>seen.ContainsKey(id);
        public void Mark(long id,int tick){if(id>0)seen[id]=tick;}
        public bool Includes(Contact a){
            return a!=null&&a.Life>0&&a.Sea==Sea&&seen.ContainsKey(a.Ship.Id)&&Distance(a.X,a.Y)<=56*56;
        }
        public void Trim(int tick){
            expired.Clear();
            foreach(var stamp in seen)if(tick-stamp.Value>Engagements.Window)expired.Add(stamp.Key);
            foreach(long id in expired)seen.Remove(id);
        }
        // Start at the action, not a distant missile launcher. Cycle in stable ID order.
        public Contact Pick(List<Contact> ships,Func<Contact,bool> live,long after=-1){
            Contact first=null,next=null;
            int best=int.MaxValue;
            foreach(var c in ships){
                if(!Includes(c)||!live(c))continue;
                int score=after>=0?0:Distance(c.X,c.Y)+(c.Range==0?400:0);
                if(first==null||score<best||score==best&&c.Ship.Id<first.Ship.Id){first=c;best=score;}
                if(after>=0&&c.Ship.Id>after&&(next==null||c.Ship.Id<next.Ship.Id))next=c;
            }
            return next??first;
        }
    }
    public sealed class Engagements
    {
        public const int Window=12;
        int serial;
        public readonly List<Engagement> Active=new List<Engagement>();
        public void Clear(){Active.Clear();serial=0;}
        public void Begin(int tick){
            for(int i=Active.Count-1;i>=0;i--){
                var e=Active[i];
                if(tick-e.Last>Window)Active.RemoveAt(i);else e.Trim(tick);
            }
        }
        public Engagement Record(int tick,long war,long from,long to,Contact a,Contact b,bool hit,bool arrival=false,bool shore=false){
            var anchor=b??a;
            int x=a==null||b==null?anchor.X:(a.X+b.X)/2;
            int y=a==null||b==null?anchor.Y:(a.Y+b.Y)/2;
            Engagement match=null;
            int best=32*32+1;
            foreach(var e in Active){
                if(e.War!=war||e.Shore!=shore||e.Sea!=anchor.Sea)continue;
                if(war<0&&!(e.SideA==from&&e.SideB==to||e.SideA==to&&e.SideB==from))continue;
                int d=e.Distance(x,y);
                if(d<best){best=d;match=e;}
            }
            if(match==null){
                match=new Engagement{Start=tick,Id=++serial,War=war,SideA=from,SideB=to,Sea=anchor.Sea,X=x,Y=y,Shore=shore};
                Active.Add(match);
            }else if(match.Last!=tick){
                match.X=(match.X*2+x)/3;match.Y=(match.Y*2+y)/3;
            }
            match.AnchorX=anchor.X;match.AnchorY=anchor.Y;match.Last=tick;
            if(!arrival)match.Shots++;
            if(hit)match.Hits++;
            if(a!=null)match.Mark(a.Ship.Id,tick);
            if(b!=null)match.Mark(b.Ship.Id,tick);
            return match;
        }
        public void Ranked(long war,List<Engagement> result){
            result.Clear();
            foreach(var e in Active)if(war<0||e.War==war)result.Add(e);
            result.Sort((a,b)=>{
                int order=a.Count.CompareTo(b.Count);
                if(order!=0)return -order;
                order=b.Last.CompareTo(a.Last);
                if(order!=0)return order;
                order=b.Shots.CompareTo(a.Shots);
                return order!=0?order:a.Id.CompareTo(b.Id);
            });
        }
    }
}
