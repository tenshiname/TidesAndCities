using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum Motive { Stable, Siege, Hunger, Crowding, Poverty }
    public sealed class Journey
    {
        public long Actor,Target,Owner;
        public Motive Reason;
        public int Age;
    }

    // One real traveller per origin. Reservations are rebuilt, never serialized twice.
    public sealed class Movement
    {
        public static readonly string[] Labels={"居住稳定","战乱避难","缺粮求生","住房紧张","外出谋生"};
        public const int Timeout=48;
        public Journey Trip;
        public int Scarcity,Crowded,Rest,Arrived,Left,Refugees,Cancelled;
        public string News="尚无迁徙记录";
        public bool Valid(long city){
            var j=Trip;
            return Scarcity>=0&&Scarcity<=4&&Crowded>=0&&Crowded<=6&&Rest>=0&&Rest<=12&&
                Arrived>=0&&Left>=0&&Refugees>=0&&Refugees<=Arrived&&Cancelled>=0&&
                (j==null||j.Actor>0&&j.Target>=0&&j.Target!=city&&j.Owner>=0&&
                j.Reason>=Motive.Siege&&j.Reason<=Motive.Poverty&&j.Age>=0&&j.Age<Timeout);
        }
        public void Observe(TradeNode a){
            if(Rest>0)Rest--;
            Scarcity=a.Food+a.Town.Output.Grain<Production.EmergencyFloor(a.Population,a.Town)?Math.Min(4,Scarcity+1):0;
            Crowded=a.Beds==0?Math.Min(6,Crowded+1):0;
        }
        public Motive Pressure(TradeNode a){
            if(a.Population<=6)return Motive.Stable;
            if(a.Alarm||a.Town.Shock>=65)return Motive.Siege;
            if(Scarcity==4)return Motive.Hunger;
            if(Crowded==6&&a.Population>=16)return Motive.Crowding;
            return a.Town.Living.Hardship>=4&&a.Population>=12?Motive.Poverty:Motive.Stable;
        }
        public static int Space(TradeNode b,Motive why){
            if(b.Alarm||b.Town.Shock>=35||b.Population<4||b.Town.Migration.Trip!=null)return 0;
            // Preserve a cushion for births in peacetime. Test food after all arrivals.
            int beds=b.Beds-(why==Motive.Crowding||why==Motive.Poverty?3:0);
            int fed=(why==Motive.Siege?2*b.Food:3*b.Food/2)-b.Goal;
            return Math.Max(0,Math.Min(beds,fed)-b.Incoming);
        }
        public static bool Eligible(TradeNode a,TradeNode b,Motive why){
            if(why==Motive.Poverty&&(b.Town.Living.Surveys==0||b.Town.Living.Score<a.Town.Living.Score+15))return false;
            return a.Town.City!=b.Town.City&&Space(b,why)>0&&
                (a.Realm.Owner==b.Realm.Owner||why==Motive.Siege&&a.Culture>=0&&b.Culture>=0&&
                 (a.Culture==b.Culture||b.Realm.Contact.Familiar(a.Realm.Owner,b.Realm.Tick)));
        }
        public static TradeNode Choose(TradeNode a,IEnumerable<TradeNode> nodes,Motive why,Func<TradeNode,TradeNode,TradePath> route){
            TradeNode best=null;int score=int.MinValue;
            foreach(var b in nodes){
                if(!Eligible(a,b,why)||route(a,b)!=TradePath.Road)continue;
                int d=Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
                int value=(a.Realm.Owner==b.Realm.Owner?500:0)+Math.Min(25,Space(b,why))*3+
                    b.Town.Level(TownLife.Health)*3+b.Town.Level(TownLife.Urban)*4-
                    d*(why==Motive.Siege?2:1)-b.Town.Shock;
                if(why!=Motive.Siege&&b.Town.Living.Surveys>0)value+=b.Town.Living.Score-50;
                if(value>score||value==score&&best!=null&&b.Town.City<best.Town.City){score=value;best=b;}
            }
            return best;
        }
        public void Start(long id,TradeNode b,Motive why){
            Trip=new Journey{Actor=id,Target=b.Town.City,Owner=b.Realm.Owner,Reason=why};
            b.Incoming++;
        }
        public void Stop(string why){
            if(Trip==null)return;
            Trip=null;Cancelled++;News="中止 · "+why;Rest=3;
        }
        public bool Advance(){
            if(++Trip.Age<Timeout)return true;
            Stop("路途超时");return false;
        }
        public void Transfer(){
            Stop("城市易主");Scarcity=Crowded=0;Rest=6;
        }
        // Called only after native joinCity succeeds. Rebase fatigue on the new kingdom's clock.
        public void Complete(TradeNode a,TradeNode b,string name){
            var j=Trip;var m=b.Town.Migration;
            var old=a.Town.Residents.Find(j.Actor);var p=b.Town.Residents.Touch(j.Actor);
            if(old!=null){
                p.Tired=old.Fatigue(a.Realm.Tick);p.Learned=old.Learned;p.Jobs=old.Jobs;
                a.Town.Residents.Recent.Remove(old);
            }
            b.Realm.Contact.Learn(b.Realm,a.Realm,ContactKind.Migrant,a.Name,4+Math.Min(4,p.Learned));
            p.Last=b.Realm.Tick;p.Off=p.Last+10;
            p.LastMeal=p.LastClass=p.LastShop=0;
            Left++;m.Arrived++;if(j.Reason==Motive.Siege)m.Refugees++;
            News=name+" → "+b.Name+" · "+Labels[(int)j.Reason];
            m.News=name+" 来自 "+a.Name+" · "+Labels[(int)j.Reason];
            Trip=null;Rest=j.Reason==Motive.Siege?2:8;m.Rest=12;
            a.Population--;b.Population++;b.Beds=Math.Max(0,b.Beds-1);
        }
    }
}
