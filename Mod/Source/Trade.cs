using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum TradePath { Lost, Road, Sea, Closed, War, Blocked }
    // A forward order, not inventory. Both accounts settle once, on delivery.
    public sealed class Consignment
    {
        public long Buyer,Country;
        public bool Sea,Parts;
        public int Units,Price,Left,Duration,Wait;
        public bool Valid(long seller){
            return Buyer>=0&&Buyer!=seller&&Country>=0&&Units>=1&&Units<=10&&Price>=0&&Price<=8&&
                Left>0&&Left<=Duration&&Duration>=1&&Duration<=8&&Wait>=0&&Wait<4;
        }
        public string Label(){return (Sea?"海运":"陆运")+" · "+(Parts?"器件":"谷物")+" × "+Units;}
    }
    public sealed class TradePost
    {
        public int Cash=24,Revenue,Spent,Tax,Sales,Purchases,Failed;
        public Consignment Outgoing;
        public List<string> History=new List<string>();
        public bool Valid(long city){
            return Cash>=0&&Cash<=9999&&Revenue>=0&&Spent>=0&&Tax>=0&&Sales>=0&&Purchases>=0&&Failed>=0&&
                24L+Tax+Revenue-Spent==Cash&&History!=null&&History.Count<=4&&
                (Outgoing==null||Outgoing.Valid(city));
        }
        public void Collect(){
            if(Cash>=240)return;
            Cash++;Tax++;
        }
        public void Record(string entry){
            if(History.Count>=4)History.RemoveAt(0);
            History.Insert(0,entry);
        }
        public void Cancel(string reason){
            if(Outgoing==null)return;
            Record(Outgoing.Label()+"   取消 · "+reason);Failed++;Outgoing=null;
        }
    }
    public sealed class TradeNode
    {
        public Realm Realm;
        public TownLife Town;
        public Works Shop;
        public string Name;
        public int Population,Food,X,Y,Beds,Incoming;
        public long Culture=-1;
        public bool Alarm,Busy;
        public TradePost Post=>Town.Market;
        public int Goal=>Production.Target(Population,Town);
        public int Level=>Town.Level(TownLife.Trade)+Town.Plan.Tier(CivicPlan.Market);
        public bool Open=>Population>=4&&!Alarm;
        public bool Plant=>Shop!=null&&Shop.X>=0&&Shop.Tier>0&&!Shop.Relocating;
        public int PartFloor=>Treasury.ServiceReady(Realm,Town,Shop)?5:4;
        public int Supply(bool parts){
            if(parts)return Plant&&Food>0?Math.Max(0,Shop.Parts-PartFloor):0;
            return Food>=Goal?Math.Max(0,Town.Output.Grain-Math.Max(Production.Reserve(Town),2+Population/32)):0;
        }
        public int Need(bool parts){
            if(parts)return Plant&&Food>0?Math.Max(0,PartFloor-Shop.Parts):0;
            int restock=Food>=Goal?Production.Reserve(Town):Goal-Food;
            return Math.Max(0,Math.Min(64-Town.Output.Grain,restock-Town.Output.Grain));
        }
        public int Price(bool parts,bool sea,bool foreign){
            // The destination's shortage sets the price; lock it for this order.
            int basis=parts?3+(Shop==null||Shop.Parts==0?1:0):1+(Food*2<Goal?1:0);
            if(!foreign&&!parts&&Food*4<Goal)return 0;
            return basis+(sea?1:0)+(foreign?1:0);
        }
    }

    public static class TradeRound
    {
        static int Available(TradeNode a,TradeNode b,bool parts,int price){
            int n=Math.Min(a.Supply(parts),b.Need(parts));
            if(price>0)n=Math.Min(n,Math.Min(b.Post.Cash,9999-a.Post.Cash)/price);
            return n;
        }
        static void Arrive(TradeNode a,TradeNode b,Consignment order){
            int n=Math.Min(order.Units,Available(a,b,order.Parts,order.Price));
            if(n==0){a.Post.Cancel("供需或预算变化");return;}
            if(order.Parts){
                a.Shop.Parts-=n;a.Shop.Sent+=n;b.Shop.Parts+=n;b.Shop.Received+=n;
            }else{
                a.Town.Output.Grain-=n;a.Town.Output.GrainOut+=n;
                b.Town.Output.Grain+=n;b.Town.Output.GrainIn+=n;
            }
            int paid=n*order.Price;
            a.Post.Cash+=paid;a.Post.Revenue+=paid;a.Post.Sales++;
            b.Post.Cash-=paid;b.Post.Spent+=paid;b.Post.Purchases++;
            a.Post.Outgoing=null;a.Realm.Goods++;
            Diffusion.Delivered(a,b,order.Sea,order.Parts);
            string item=(order.Sea?"海运":"陆运")+"   "+(order.Parts?"器件":"谷物")+" × "+n;
            a.Post.Record(item+"   → "+b.Name+"   "+(paid==0?"赈济":"收入 "+paid));
            b.Post.Record(item+"   ← "+a.Name+"   "+(paid==0?"受援":"支出 "+paid));
        }
        static void Advance(TradeNode a,Dictionary<long,TradeNode> towns,Func<TradeNode,TradeNode,TradePath> path){
            var job=a.Post.Outgoing;
            a.Busy=true;
            if(!towns.TryGetValue(job.Buyer,out var b)||b.Realm.Owner!=job.Country||b.Busy||a==b){
                a.Post.Cancel("对方易主或撤单");return;
            }
            b.Busy=true;
            var road=path(a,b);
            if(road==TradePath.War){a.Post.Cancel("交战");return;}
            if(!a.Open||!b.Open||road==TradePath.Closed||road==TradePath.Blocked){
                if(++job.Wait>=4)a.Post.Cancel(road==TradePath.Closed?"港口封锁":road==TradePath.Blocked?"陆路遇阻":"城镇停市");
                return;
            }
            if(road!=(job.Sea?TradePath.Sea:TradePath.Road)){a.Post.Cancel("路线中断");return;}
            job.Wait=0;
            if(--job.Left==0)Arrive(a,b,job);
        }
        static void Match(TradeNode a,Dictionary<long,TradeNode> towns,Func<TradeNode,TradeNode,TradePath> path){
            if(!a.Open||a.Busy||a.Supply(false)+a.Supply(true)==0)return;
            TradeNode buyer=null;Consignment best=null;int score=int.MinValue;
            foreach(var b in towns.Values){
                if(a==b||b.Busy||!b.Open)continue;
                bool foreign=a.Realm.Owner!=b.Realm.Owner;
                if(foreign&&(a.Town.Plan.Tier(CivicPlan.Market)==0||b.Town.Plan.Tier(CivicPlan.Market)==0))continue;
                if(a.Supply(false)*b.Need(false)+a.Supply(true)*b.Need(true)==0)continue;
                var kind=path(a,b);bool sea=kind==TradePath.Sea;
                if(!sea&&kind!=TradePath.Road)continue;
                int x=a.X-b.X,y=a.Y-b.Y,distance=(int)Math.Sqrt(x*x+y*y);
                int speed=(sea?48:30)+a.Town.Level(TownLife.Road)*3+b.Town.Level(TownLife.Road)*3;
                int network=Math.Min(a.Town.Office.Service,b.Town.Office.Service);
                if(network>0&&!sea)speed+=24;
                if(network>=2)speed+=12;
                int duration=Math.Min(8,2+distance/speed);
                int cap=Math.Min(10,2+Math.Min(a.Level,b.Level)/4+(sea?2:0)+(network==3?2:0));
                for(int i=0;i<2;i++){
                    bool parts=i==1;int unit=b.Price(parts,sea,foreign);
                    int qty=Math.Min(cap,Available(a,b,parts,unit));if(qty<1)continue;
                    int rank=(parts?30:20+80*Math.Max(0,b.Goal-b.Food)/b.Goal)+
                        (foreign?0:16)+qty*3-duration*4;
                    // Filling a prosperous town's stores must not outbid hunger.
                    if(!parts&&b.Food>=b.Goal)rank-=100;
                    if(rank<=score)continue;
                    score=rank;buyer=b;
                    best=new Consignment{Buyer=b.Town.City,Country=b.Realm.Owner,Sea=sea,Parts=parts,Units=qty,
                        Price=unit,Duration=duration,Left=duration};
                }
            }
            if(best==null)return;
            a.Post.Outgoing=best;buyer.Busy=a.Busy=true;
        }
        public static void Step(Dictionary<long,TradeNode> towns,Func<TradeNode,TradeNode,TradePath> path){
            foreach(var t in towns.Values)t.Busy=false;
            foreach(var t in towns.Values)if(t.Post.Outgoing!=null)Advance(t,towns,path);
            foreach(var t in towns.Values)Match(t,towns,path);
        }
    }
}
