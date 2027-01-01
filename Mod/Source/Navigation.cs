using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        static int Span=>Math.Max(MapBox.width,MapBox.height);
        readonly HashSet<(long,long)> envoyRoutes=new HashSet<(long,long)>();
        readonly Dictionary<long,List<BattleCommand.Anchorage>> supplyPorts=new Dictionary<long,List<BattleCommand.Anchorage>>();
        int refreshRoutes=-1;
        static (long,long) Treaty(long a,long b)=>a<b?(a,b):(b,a);
        static int RangeOf(Contact c)=>Reach.Sea(c.Plan.Hull.Era,c.Plan.Stores,c.Plan.Drive,Span);
        bool ReachPort(long owner,int sea,int x,int y,int limit){
            if(!supplyPorts.TryGetValue(owner,out var ports))return false;
            foreach(var port in ports)if(port.Sea==sea&&Reach.Within(port.X-x,port.Y-y,limit))return true;
            return false;
        }
        bool PortTarget(long owner,BattleCommand.Anchorage target){
            if(!states.TryGetValue(owner,out var e)||e.Error!=null)return false;
            return ReachPort(owner,target.Sea,target.X,target.Y,Reach.Sea(e.R.Tech[5],2,1,Span));
        }
        bool InsideReach(Contact a,int x,int y){
            if(!supplyPorts.ContainsKey(a.Nation))return true;
            return ReachPort(a.Nation,a.Sea,x,y,RangeOf(a));
        }
        bool TurnBack(Contact c,Actor a){
            if(!supplyPorts.TryGetValue(c.Nation,out var ports)||c.Ship.Retreat)return false;
            int nearest=int.MaxValue;
            BattleCommand.Anchorage port=default;
            foreach(var p in ports){
                if(c.Sea!=p.Sea)continue;
                int dx=p.X-c.X,dy=p.Y-c.Y,d=dx*dx+dy*dy;
                if(d>=nearest)continue;
                nearest=d;port=p;
            }
            int radius=RangeOf(c);
            if(nearest==int.MaxValue||nearest<=radius*radius&&(!c.Move||c.CloseAction||InsideReach(c,c.TargetX,c.TargetY)))return false;
            if(nearest<=radius*radius&&nearest<(radius-5)*(radius-5)){
                int dx=c.TargetX-c.X,dy=c.TargetY-c.Y;
                if(dx*dx+dy*dy>0){
                    float u=.68f;
                    for(int i=0;i<8;i++,u*=.64f){
                        var t=Tile(c.X+(int)(dx*u),c.Y+(int)(dy*u));
                        if(t==null||!t.Type.ocean||!a.current_tile.isSameIsland(t)||!InsideReach(c,t.x,t.y))continue;
                        c.TargetX=t.x;c.TargetY=t.y;return false;
                    }
                }
            }
            c.Ship.Task="航程极限 · 回港补给";
            var dest=Tile(port.X,port.Y);
            if(dest!=null&&(!a.is_moving||clock-c.Ship.RouteTick>9||c.Ship.RouteX!=port.X||c.Ship.RouteY!=port.Y)){
                a.goTo(dest);c.Ship.RouteTick=clock;c.Ship.RouteX=port.X;c.Ship.RouteY=port.Y;
            }
            return true;
        }
        readonly EnvoyPath envoyPath=new EnvoyPath();
        readonly Dictionary<City,Kingdom> jurisdiction=new Dictionary<City,Kingdom>();
        readonly Dictionary<(long,long),string> itineraries=new Dictionary<(long,long),string>();
        Kingdom OwnerAt(WorldTile tile){
            var city=tile?.zone_city;
            return city!=null&&jurisdiction.TryGetValue(city,out var k)?k:null;
        }
        WorldTile FrontierPoint(WorldTile a,WorldTile b,Kingdom k){
            int dx=b.x-a.x,dy=b.y-a.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            var p=a;
            for(int i=1;i<n;i++){
                var t=Tile(Fort.Sample(a.x,dx,i,n),Fort.Sample(a.y,dy,i,n));
                if(!Land(t)||OwnerAt(t)!=k)break;
                p=t;
            }
            return p;
        }
        string LandOrSea(Entry a,Entry b){
            if(a.Error!=null||b.Error!=null)return null;
            var allyA=a.K.getAlliance();var allyB=b.K.getAlliance();
            int Road(int x,int y){
                var t=Tile(x,y);if(!Land(t))return -1;
                var k=OwnerAt(t);
                if(k==null||k==a.K||k==b.K)return 0;
                if(k.isEnemy(a.K)||k.isEnemy(b.K))return -1;
                var ally=k.getAlliance();
                return ally!=null&&(ally==allyA||ally==allyB)?4:-1;
            }
            // Either country may dispatch an envoy. Do not require both to own the technology.
            int reach=Math.Max(RoadRange(a),RoadRange(b));
            foreach(var c in a.K.cities){
                var x=c.getTile();if(x==null)continue;
                foreach(var d in b.K.cities){
                    var y=d.getTile();if(y==null||!x.isSameIsland(y))continue;
                    var p=FrontierPoint(x,y,a.K);var q=FrontierPoint(y,x,b.K);
                    if(D(p,q)>reach*reach)continue;
                    int len=envoyPath.Cost(p.x,p.y,q.x,q.y,reach,Road);
                    if(len>=0)return "陆路 "+len+" 格";
                }
            }
            int sailing=Math.Max(SailRange(a),SailRange(b));
            if(sailing<=0||!supplyPorts.TryGetValue(a.K.id,out var left)||!supplyPorts.TryGetValue(b.K.id,out var right))return null;
            foreach(var p in left)foreach(var q in right){
                if(p.Sea!=q.Sea||!Reach.Within(p.X-q.X,p.Y-q.Y,sailing))continue;
                int len=envoyPath.Cost(p.X,p.Y,q.X,q.Y,sailing,(x,y)=>Tile(x,y)?.Type.ocean==true?0:-1);
                if(len>=0)return "航路 "+len+" 格";
            }
            return null;
        }
        void ChartRoutes(){
            foreach(var list in supplyPorts.Values)list.Clear();
            foreach(var port in admiral.Ports){
                if(admiral.Closed(port.Id))continue;
                if(!supplyPorts.TryGetValue(port.Nation,out var v))supplyPorts.Add(port.Nation,v=new List<BattleCommand.Anchorage>());
                v.Add(port);
            }
            admiral.WithinReach=PortTarget;
            if(clock<refreshRoutes)return;
            refreshRoutes=clock+8;
            envoyRoutes.Clear();itineraries.Clear();jurisdiction.Clear();
            foreach(var e in current)foreach(var town in e.K.cities)jurisdiction[town]=e.K;
            for(int i=0;i<current.Count;i++)for(int j=0;j<i;j++){
                var a=current[i];var b=current[j];
                var route=LandOrSea(a,b);
                if(route!=null){var key=Treaty(a.K.id,b.K.id);envoyRoutes.Add(key);itineraries[key]=route;}
            }
        }
        static bool OutOfContact(Kingdom a,Kingdom b){
            var sim=live;
            return sim!=null&&sim.refreshRoutes>=0&&!Config.worldLoading&&a!=null&&b!=null&&a.isCiv()&&b.isCiv()
                &&!sim.envoyRoutes.Contains(Treaty(a.id,b.id));
        }
        // Restrict AI proposals, not the relation object or manually declared wars.
        static void KnownRealms(Kingdom __0,ListPool<Kingdom> __result){
            if(__result==null||__0==null)return;
            for(int i=__result.Count-1;i>=0;i--)if(OutOfContact(__0,__result[i]))__result.RemoveAt(i);
        }
        static void CheckProposal(Kingdom __0,ref Kingdom __result){
            if(OutOfContact(__0,__result))__result=null;
        }
        static void Neighbours(Kingdom __0,Kingdom __1,ref bool __result){
            var s=live;
            if(s==null||s.refreshRoutes<0||Config.worldLoading||__0==null||__1==null||__0==__1||
               !s.states.ContainsKey(__0.id)||!s.states.ContainsKey(__1.id))return;
            __result=s.envoyRoutes.Contains(Treaty(__0.id,__1.id));
        }
        internal static void DiplomacyHooks(){
            var h=new Harmony("tides.cities.contact");
            SuccessionHooks(h);
            h.Patch(AccessTools.Method(typeof(Kingdom),"save",Type.EmptyTypes),prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(FlushKingdom)));
            h.Patch(AccessTools.Method(typeof(WarManager),"getNeutralKingdoms"),postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(KnownRealms)));
            h.Patch(AccessTools.Method(typeof(DiplomacyHelpers),"areKingdomsClose"),postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(Neighbours)));
            foreach(string method in new[]{"getAllianceTarget","getWarTarget"})
                h.Patch(AccessTools.Method(typeof(DiplomacyHelpers),method),postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(CheckProposal)));
        }
    }
}