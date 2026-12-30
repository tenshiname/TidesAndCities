using System;
using System.Collections.Generic;
using HarmonyLib;
using life.taxi;

namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        static readonly Action<Actor,WorldTile> PlaceBack=AccessTools.MethodDelegate<Action<Actor,WorldTile>>(
            AccessTools.Method(typeof(Actor),"setCurrentTilePosition"));
        static void BeforeReconcile(Actor __instance,out WorldTile __state){
            __state=live?.blocking==null?null:__instance.current_tile;
        }
        // Knockback and terrain corrections use findCurrentTile, not moveTo.
        // Restrict reconciliation to short ground moves; do not intercept spawnOn or transports.
        static void AfterReconcile(Actor __instance,WorldTile __state){
            var t=__instance.current_tile;var sim=live;
            if(t==null||__state==null||__state==t||sim?.blocking==null||D(__state,t)>100)return;
            if(sim.BlockPath(__instance,__state,t))PlaceBack(__instance,__state);
        }
        // Path batches may publish a changed tile between moveTo and reconciliation.
        // Watch only the frontline sampled in the existing siege sweep. This is a
        // one-frame check, never a teleport back to last tick's formation.
        struct StepSample {
            public Actor Unit;
            public long Id;
            public Kingdom Side;
            public WorldTile Tile;
        }
        readonly List<StepSample> frontline=new List<StepSample>();
        int correctedSteps;
        partial void LabFrame();
        void LateUpdate(){
            if(blocking!=null&&frontline.Count>0&&!Config.worldLoading&&fault==null){
                try{CheckFrontline();}
                catch(Exception ex){
                    frontline.Clear();
                    UnityEngine.Debug.LogError("[Tides] movement check: "+ex);
                }
            }
            LabFrame();
        }
        void CheckFrontline(){
            for(int i=0;i<frontline.Count;i++){
                var s=frontline[i];var a=s.Unit;
                if(a==null||s.Tile==a.current_tile)continue;
                if(!Live(a)||a.getID()!=s.Id||a.kingdom!=s.Side||a.isInsideSomething()||
                    !Land(a.current_tile)||!Land(s.Tile)||D(s.Tile,a.current_tile)>16){
                    frontline[i]=default;continue;
                }
                if(!EnemyWall(blocking,s.Side,s.Tile,out _)&&BlockPath(a,s.Tile,a.current_tile,true)){
                    PlaceBack(a,s.Tile);correctedSteps++;
                }else{
                    s.Tile=a.current_tile;frontline[i]=s;
                }
            }
        }
        bool BlockPath(Actor a,WorldTile start,WorldTile end,bool foot=false){
            if(a.asset==null||a.kingdom==null||a.asset.is_boat||a.asset.flying||(!foot&&a.asset.ignore_blocks)||a.isInsideSomething())return false;
            var map=blocking;
            int dx=end.x-start.x,dy=end.y-start.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            int px=start.x,py=start.y;
            for(int i=1;i<=n;i++){
                var t=i==n?end:Tile(Fort.Sample(start.x,dx,i,n),Fort.Sample(start.y,dy,i,n));
                if(t==null)continue;
                if(!EnemyWall(map,a.kingdom,t,out var stop)){
                    // A diagonal can slip between two intact cells sharing only a corner.
                    if(t.x==px||t.y==py||!EnemyWall(map,a.kingdom,Tile(t.x,py),out stop)
                        ||!EnemyWall(map,a.kingdom,Tile(px,t.y),out _)){px=t.x;py=t.y;continue;}
                }
                lock(impacts)impacts[a]=stop;
                a.stopMovement();return true;
            }
            return false;
        }
        static bool EnemyWall(Dictionary<WorldTile,Barrier> map,Kingdom k,WorldTile t,out Barrier b){
            b=null;return t!=null&&map!=null&&map.TryGetValue(t,out b)&&b.Enemies.Contains(k)&&b.Standing(t);
        }
        int shelterOrders;
        readonly List<WorldTile> havens=new List<WorldTile>();
        void Shelter(){
            int budget=Math.Min(144,36+current.Count*4);
            foreach(var e in current)if(e.Error==null&&(e.War||e.UnderRaid)){
                foreach(var town in e.K.cities){
                    if((clock+town.id)%3!=0)continue;
                    Fort line=null;
                    foreach(var f in e.R.Forts)if(f.City==town.id&&f.Primary&&f.Route!=null&&f.Cells!=null&&f.CountBuilt()>=3&&
                        (line==null||f.Layer==DefenceLine.Inner&&line.Layer!=DefenceLine.Inner||f.CompleteLine()&&!line.CompleteLine()))line=f;
                    if(line==null)continue;
                    var center=town.getTile();
                    if(center==null||!town.isInDanger()&&!AlertAt(e,center)&&!e.R.Forts.Exists(f=>f.City==town.id&&f.Rest>0))continue;
                    havens.Clear();
                    for(int k=0;k<121&&havens.Count<9;k++){
                        int i=k*47%121;
                        var p=Tile(line.X+i%11-5,line.Y+i/11-5);
                        if(!Land(p)||p.zone_city!=town||p.hasBuilding()||!p.isSameIsland(center)||!InsideRing(line,p)||AlertAt(e,p)&&Around(e,p,4,true)>0)continue;
                        havens.Add(p);
                    }
                    if(havens.Count==0)continue;
                    int issued=0;
                    var residents=e.Local(town.id);
                    for(int j=0;j<residents.Count;j++){
                        var a=residents[(j+clock/3*17)%residents.Count];
                        if(!Live(a)||a.city!=town||a.kingdom!=e.K||!a.is_profession_citizen||a.isInsideSomething()||
                           a.is_unconscious||a.asset.is_boat||a.asset.flying||a.isCarryingResources()||
                           TaxiManager.getRequestForActor(a)!=null||Assigned(e,a))continue;
                        var place=havens[(int)(a.getID()%havens.Count)];
                        if(!a.current_tile.isSameIsland(place)||InsideRing(line,a.current_tile)&&!AlertAt(e,a.current_tile))continue;
                        if(D(place,a.current_tile)<6||a.is_moving&&(clock/3+a.getID())%5!=0)continue;
                        a.goTo(place);shelterOrders++;
                        if(--budget<=0)return;
                        if(++issued>=16)break;
                    }
                }
            }
        }
        static bool InsideRing(Fort f,WorldTile p){
            bool inside=false;
            var loop=f.Route;
            for(int i=0,j=loop.Length-1;i<loop.Length;j=i++){
                int sy=loop[i]&65535,ey=loop[j]&65535;
                if((sy>p.y)==(ey>p.y))continue;
                int sx=loop[i]>>16,ex=loop[j]>>16;
                if(p.x<sx+(ex-sx)*(p.y-sy)/(float)(ey-sy))inside=!inside;
            }
            return inside;
        }
        void ExpandCity(Entry e,City city,WorldTile center,Fort curtain,int offset,int people){
            var r=e.R;var prior=curtain;
            int max=Reach.Layers(people,r.Tech[4]);
            for(int belt=3;belt<=4;belt++){
                Fort next=null;
                foreach(var f in r.Forts)if(f.City==city.id&&f.Belt==belt){next=f;break;}
                if(next==null){
                    if(belt>max||prior.Route==null||!prior.CompleteLine()||prior.Rest>0||
                        city.isInDanger()||city.amount_wood<9||!city.hasAnyFood()||(r.Tick+offset)%91!=0)return;
                    next=new Fort{City=city.id,Layer=DefenceLine.Curtain,Belt=belt};
                    Survey(city,center,next,r,prior);
                    if(next.Route==null)return;
                    r.Forts.Add(next);
                }
                if(next.Cells==null)next.Prepare((x,y)=>TerrainOf(x,y,city));
                if(next.Recheck&&next.SurveyAt<=r.Tick)Survey(city,center,next,r,prior);
                if(next.Rest>0||prior.Rest==0)WorkRing(e,city,next,offset+belt,null);
                prior=next;
            }
        }
    }
}