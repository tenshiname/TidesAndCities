using System.Collections.Generic;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly Dictionary<long,TradeNode> tradeNodes=new Dictionary<long,TradeNode>();
        readonly Dictionary<long,WorldTile> tradingSites=new Dictionary<long,WorldTile>();
        readonly Dictionary<long,List<BattleCommand.Anchorage>> commercialPorts=new Dictionary<long,List<BattleCommand.Anchorage>>();
        // All civilian users share the same interdiction sample for this update.
        readonly Dictionary<(long,long),TradePath> landAccess=new Dictionary<(long,long),TradePath>();
        int tradePulse;
        void ResetTrade(){
            tradePulse=0;landAccess.Clear();tradeNodes.Clear();tradingSites.Clear();commercialPorts.Clear();
        }
        TradePath Connection(TradeNode a,TradeNode b){
            if(Hostile(a.Realm.Owner,b.Realm.Owner))return TradePath.War;
            var start=tradingSites[a.Town.City];var end=tradingSites[b.Town.City];
            if(start.isSameIsland(end)){
                var left=states[a.Realm.Owner];var right=states[b.Realm.Owner];
                if(!left.War&&!right.War)return TradePath.Road;
                var key=a.Town.City<b.Town.City?(a.Town.City,b.Town.City):(b.Town.City,a.Town.City);
                if(landAccess.TryGetValue(key,out var known))return known;
                // Canonical direction keeps the sample grid independent of the first caller.
                if(a.Town.City>b.Town.City){var tmp=start;start=end;end=tmp;}
                int distance=(int)System.Math.Sqrt(D(start,end));
                bool cut=left.War&&CutRoad(left,start,end,distance)||
                    left!=right&&right.War&&CutRoad(right,start,end,distance);
                return landAccess[key]=cut?TradePath.Blocked:TradePath.Road;
            }
            if(!commercialPorts.TryGetValue(a.Town.City,out var ours)||!commercialPorts.TryGetValue(b.Town.City,out var theirs))
                return TradePath.Lost;
            bool closed=false;
            foreach(var x in ours)foreach(var y in theirs){
                if(x.Sea!=y.Sea)continue;
                if(!admiral.Closed(x.Id)&&!admiral.Closed(y.Id))return TradePath.Sea;
                closed=true;
            }
            return closed?TradePath.Closed:TradePath.Lost;
        }
        bool RelayOpen(long source,long target){
            if(!tradeNodes.TryGetValue(source,out var a)||!tradeNodes.TryGetValue(target,out var b)||
               !a.Open||!b.Open||a.PartFloor>4&&a.Shop.Parts<=a.PartFloor||a.Post.Outgoing!=null||b.Post.Outgoing!=null)return false;
            var path=Connection(a,b);
            return path==TradePath.Road||path==TradePath.Sea;
        }
        void RunTrade(){
            bool pulse=tradePulse==0;
            tradePulse=(tradePulse+1)%4;
            bool relay=false;
            foreach(var e in current)if(e.Error==null&&e.R.Tick%15==0&&e.R.Has(Art.Relay)){relay=true;break;}
            if(!pulse&&!relay)return;
            landAccess.Clear();
            tradeNodes.Clear();tradingSites.Clear();commercialPorts.Clear();
            foreach(var e in current)if(e.Error==null)foreach(var c in e.K.cities){
                var t=e.R.DistrictLife(c.id);var tile=c.getTile();
                if(t==null||tile==null)continue;
                tradingSites[c.id]=tile;
                tradeNodes[c.id]=new TradeNode{Realm=e.R,Town=t,Name=c.name,X=tile.x,Y=tile.y,
                    Alarm=c.isInDanger()||e.R.Forts.Exists(f=>f.City==c.id&&f.Rest>0),
                    Beds=Vacancies(c),Culture=e.Culture,Population=c.getPopulationPeople(),Food=c.getTotalFood(),Shop=e.R.Shops.Find(s=>s.City==c.id)};
            }
            foreach(var p in admiral.Ports){
                if(!harbours.TryGetValue(p.Id,out var b)||b.city==null)continue;
                long id=b.city.id;
                if(!commercialPorts.TryGetValue(id,out var list))commercialPorts[id]=list=new List<BattleCommand.Anchorage>();
                list.Add(p);
            }
            if(relay)foreach(var e in current)if(e.Error==null)e.R.TransferParts(RelayOpen);
            if(pulse){AnnualCouncil();TradeRound.Step(tradeNodes,Connection);RunMigration();}
            else foreach(var node in tradeNodes.Values){
                var trip=node.Town.Migration.Trip;
                if(trip!=null&&tradeNodes.TryGetValue(trip.Target,out var host))host.Incoming++;
            }
        }
    }
}
