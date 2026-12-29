using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // Earthworks are traversable, not another curtain: one bounded delay
        // per crossing, with a grace period for retries by the native pathfinder.
        volatile Dictionary<WorldTile,Barrier> trenches;
        readonly Dictionary<long,int> crossings=new Dictionary<long,int>();
        readonly List<long> leftDitch=new List<long>();
        bool CrossDitch(Actor a,WorldTile next){
            var map=trenches;Barrier b;
            if(map==null||!map.TryGetValue(next,out b)||!b.Standing(next)||
                a.current_tile==next||a.kingdom==null||!b.Enemies.Contains(a.kingdom)||a.asset==null||
                a.asset.is_boat||a.asset.flying||a.asset.ignore_blocks||a.isInsideSomething())return true;
            long id=a.getID();int until;
            lock(crossings){
                if(!crossings.TryGetValue(id,out until)||clock>until+5)
                    crossings[id]=until=clock+Fort.Crossing(b.Fort.Tier[b.Cell.Part]);
            }
            return !Fort.DelayCrossing(clock,until);
        }
        void TrimCrossings(){
            if(clock%24!=0)return;
            lock(crossings){
                leftDitch.Clear();
                foreach(var pair in crossings)if(clock>pair.Value+5)leftDitch.Add(pair.Key);
                foreach(var id in leftDitch)crossings.Remove(id);
            }
        }
        static readonly DefenceLine[] lines={DefenceLine.Keep,DefenceLine.Ditch,DefenceLine.Redoubt};
        static HashSet<int> OtherSites(Realm r,Fort skip){
            var taken=new HashSet<int>();
            foreach(var f in r.Forts)if(f!=skip&&f.Route!=null)taken.UnionWith(f.Route);
            return taken;
        }
        Fort SurveyWorks(Entry e,City town,WorldTile center,Fort outer,DefenceLine kind){
            var r=e.R;
            if(kind==DefenceLine.Keep&&r.Forts.Exists(f=>f.City==town.id&&f.Layer==DefenceLine.Inner))return null;
            if(r.Tech[4]<Fort.Required(kind)||r.Forts.Exists(f=>f.City==town.id&&f.Layer==kind))return null;
            var taken=OtherSites(r,outer);
            var shops=new HashSet<int>();
            foreach(var shop in r.Shops)if(shop.X>=0)
                for(int i=0;i<4;i++)shops.Add(Site.Key(shop.X+i%2,shop.Y+i/2));
            var cache=new Dictionary<int,int>();
            Func<int,int,int> terrain=(x,y)=>{
                int value,key=Site.Key(x,y);if(cache.TryGetValue(key,out value))return value;
                var t=Tile(x,y);
                return cache[key]=!Land(t)||!center.isSameIsland(t)||Stone(t.building)?0:
                    shops.Contains(key)?3:TerrainOf(x,y,town);
            };
            var work=outer.PlanLayer(kind,center.x,center.y,r.Tech[4],terrain,taken);
            if(work!=null)r.Forts.Add(work);
            return work;
        }
        // Only draw idle local warriors. No teleport, extra recruitment or
        // re-tasking an army on the march. A manned fort uses ordinary tower fire.
        void Reinforce(Entry e,Fort f){
            if(!e.War||f.Layer!=DefenceLine.Redoubt||(clock+f.City)%9!=0||f.CountBuilt()<2)return;
            WorldTile anchor=null;
            for(int i=-1;i<=1&&anchor==null;i++)for(int j=-1;j<=1;j++){
                var t=Tile(f.X+i,f.Y+j);
                if(Land(t)&&!t.hasBuilding()){anchor=t;break;}
            }
            if(anchor==null)return;
            Actor pick=null;int best=26*26,inside=0;
            foreach(var a in e.K.getUnits()){
                if(!Soldier(a,e.K)||dispatched.Contains(a.getID())||a.city==null||a.city.id!=f.City)continue;
                int d=D(a.current_tile,anchor);
                if(d<=16){if(++inside>=2)return;continue;}
                if(a.is_moving||d>=best||!a.current_tile.isSameIsland(anchor))continue;
                pick=a;best=d;
            }
            if(pick!=null)pick.goTo(anchor);
        }
        // Once a town expands, retire displaced ditches only after the new
        // curtain closes. No orphan clean-up by proximity; match exact IDs.
        static void ReviewDitch(Realm r,Fort outer){
            var old=r.Forts.Find(f=>f.City==outer.City&&f.Earthwork);
            if(old==null||old.Rest>0||old.Stones==null)return;
            if(old.BacksWall(outer))return;
            if(outer.Superseded==null)outer.Superseded=new Dictionary<int,long>();
            for(int i=0;i<old.Route.Length;i++)if(old.Stones[i]>0)outer.Superseded[old.Route[i]]=old.Stones[i];
            r.Forts.Remove(old);
        }
        void MaintainWorks(Entry e,City town,WorldTile center,Fort outer,int offset){
            var r=e.R;
            // Never postpone a breach repair in favour of starting a new work.
            if((r.Tick+offset)%37==0&&r.Tech[4]>=4&&outer.Rest==0&&town.getPopulationPeople()>=18&&
                town.hasAnyFood()&&town.amount_wood>=4&&outer.CompleteLine()){
                if(!e.War&&outer.CountBuilt()==outer.Tier.Length)ReviewDitch(r,outer);
                foreach(var kind in lines)
                    if(SurveyWorks(e,town,center,outer,kind)!=null)break;
            }
            foreach(var f in r.Forts){
                if(f.City!=town.id||f.Primary)continue;
                if(f.Cells==null)f.Prepare((x,y)=>TerrainOf(x,y,town));
                // Captured works keep their physical identity even if the new
                // owner cannot build replacements at this technology level.
                if(r.Tech[4]<Fort.Required(f.Layer)||!outer.CompleteLine()&&f.Rest==0||outer.Rest>0&&f.Rest==0){
                    f.Worker=0;f.AdvanceWork();continue;
                }
                Construct(e,town,f,offset+(int)f.Layer,null);
                Reinforce(e,f);
            }
        }
    }
}
