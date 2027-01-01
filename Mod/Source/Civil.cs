using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly string[] Leisure={"围火分食","赶集换货","领取粮食","驿站歇脚","行会学艺","茶社交流","轮班就诊","夜市交易","远程学习","社区维修"};
        static bool Land(WorldTile t){return t!=null&&t.Type.ground&&!t.Type.mountains&&!t.is_liquid;}
        // WorldBox also uses Building for vegetation. A whole forest is not a city plot.
        readonly HashSet<Building> lots=new HashSet<Building>();
        bool BuiltPlot(WorldTile t){return t.building!=null&&lots.Contains(t.building);}
        static readonly System.Reflection.FieldInfo AssetField=AccessTools.Field(typeof(Building),"asset");
        static readonly System.Reflection.FieldInfo TilesField=AccessTools.Field(typeof(Building),"tiles");
        int TerrainOf(int x,int y,City city)
        {
            var t=Tile(x,y);
            if(t!=null&&t.Type.ocean)return 6;
            if(!Land(t))return 0;
            if(t.zone_city!=null&&t.zone_city!=city)return 4;
            if(WoodTree(t.building))return t.building.isUsable()&&t.building.hasResourcesToCollect()?5:3;
            if(t.building!=null&&!Stone(t.building))return 3;
            return t.road_island==null?1:2;
        }
        static List<Site> Buildings(City city)
        {
            var sites=new List<Site>();
            foreach(var b in city.buildings)
            {
                if(b==null||b.current_tile==null||!b.isUsable()||Stone(b))continue;
                var model=AssetField.GetValue(b) as BuildingAsset;
                if(model==null)continue;
                var a=new Site(b.current_tile.x,b.current_tile.y){
                    Home=model.housing_slots>0,
                    Storage=model.storage||model.storage_only_food,Port=model.docks};
                var tiles=TilesField.GetValue(b) as IEnumerable<WorldTile>;
                if(tiles!=null)foreach(var t in tiles)if(Land(t))a.Add(t.x,t.y);
                if(a.Ground.Count==0&&Land(b.current_tile))a.Add(a.X,a.Y);
                if(a.Port&&a.Ground.Count==0)
                {
                    for(int ring=1;ring<=5&&a.Ground.Count==0;ring++)
                    for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++)
                    {
                        var t=Tile(a.X+i,a.Y+j);
                        if(Land(t)&&t.zone_city==city)a.Add(t.x,t.y);
                    }
                }
                sites.Add(a);
            }
            return sites;
        }
        void Survey(City city,WorldTile center,Fort f,Realm r,Fort inner)
        {
            var sites=Buildings(city);
            f.SurveyAt=r.Tick+57+(int)(city.id%17);
            if(sites.Count==0)return;
            var taken=OtherSites(r,f);
            Func<int,int,int> terrain=(x,y)=>taken.Contains(Site.Key(x,y))?3:TerrainOf(x,y,city);
            if(f.Route!=null){
                f.Prepare(terrain);
                var audit=new District(f.X,f.Y,sites,terrain,0,f.Route);
                f.Measure(audit);
                if(f.Rest>0||f.RebuildDelay>0||city.isInDanger())return;
                if(District.Tangled(f.Route)&&inner!=null&&inner.Report!=null&&inner.CompleteLine()){
                    var replacement=District.NextRing(inner,f,sites,terrain);
                    if(replacement!=null&&!District.Tangled(replacement.Edge())&&f.Plan(replacement,terrain))return;
                }
                var straight=District.Straighten(f,sites,terrain,inner);
                if(straight!=null&&f.Plan(straight,terrain))return;
                bool obstacle=Array.Exists(f.Route,k=>{
                    int g=terrain(k>>16,k&65535);return g!=1&&g!=2&&g!=5;
                });
                if(obstacle){
                    var local=District.Detour(f,sites,terrain,inner);
                    if(local!=null){f.Plan(local,terrain);return;}
                }
                // Don't run a district search on every change in wood or HP.
                if(!obstacle&&inner!=null&&!f.CompleteLine()&&f.Route.Length<=256)return;
            }
            var d=inner==null?District.ForTown(center.x,center.y,sites,terrain):District.NextRing(inner,f,sites,terrain);
            if(d==null||!d.Available())return;
            if(District.Tangled(d.Edge())){
                if(inner!=null)return;
                d=District.FirstRing(center.x,center.y,sites,terrain,f);
                if(d==null||District.Tangled(d.Edge()))return;
            }
            if(f.Route!=null)
            {
                f.Prepare(terrain);f.Measure(d);
                if(f.Rest>0)return;
                bool blocked=Array.Exists(f.Stations,n=>n<0)||Array.Exists(f.Route,key=>{
                    int ground=terrain(key>>16,key&65535);return ground==3||ground==4||ground==6||ground==0;});
                if(blocked){
                    var locked=new District(f.X,f.Y,sites,terrain,0,f.Route);
                    var repaired=locked.Edge();
                    if(inner==null&&!District.Tangled(repaired)&&repaired.Count>=4&&repaired.Count<=f.Route.Length*5/4&&
                       (d.Edge().Count*2>=repaired.Count||f.Closed().Count*2>=f.Route.Length)&&
                       locked.Audit(new HashSet<int>(repaired)).Safe>0){
                        f.Plan(locked,terrain);return;
                    }
                    f.Plan(d,terrain);return;
                }
                // Change course only when a fresh core costs less than finishing the
                // existing works. Never discard a live protection gain for speed.
                if(f.Route.Length>240&&f.Report.Safe==0&&f.Potential.Safe>0&&
                   f.Route.Length-f.Closed().Count>d.Edge().Count){f.Plan(d,terrain);return;}
                var edge=d.Edge();
                if(f.Route.Length==edge.Count&&new HashSet<int>(f.Route).SetEquals(edge)){
                    var doors=d.Gates(new List<int>(f.Route));
                    for(int i=0;i<doors.Length;i++)if(doors[i]!=f.Doors[i]){
                        f.Doors=doors;f.Cells=null;f.Prepare(terrain);break;
                    }
                    return;
                }
                // Do not abandon a sound perimeter every time one plot or dock changes.
                if(f.Report.Safe==sites.Count||f.Potential.Safe<=f.Report.Safe)return;
                if(f.Report.Safe>0&&(sites.Count-f.Report.Safe<Math.Max(2,sites.Count/5)||
                   f.Potential.Housed-f.Report.Housed<Math.Max(2,f.Report.Home/4)))return;
                if(!f.CompleteLine()||f.Superseded!=null)return;
                // A breach is repaired by workers, not by instant relocation of the wall.
                if(Array.Exists(f.Hp,hp=>hp==0))return;
            }
            f.Plan(d,terrain);
        }
        sealed class Barrier
        {
            public Fort Fort;
            public WallCell Cell;
            public long Owner,BuildingId;
            public bool Standing(WorldTile tile)
            {
                var structure=tile?.building;
                return Fort.Hp[Cell.Part]>0&&structure!=null&&structure.getID()==BuildingId&&
                    !structure.isOnRemove()&&structure.getHealth()>0;
            }
            public HashSet<Kingdom> Enemies;
        }
        static TidesRuntime live;
        volatile Dictionary<WorldTile,Barrier> blocking;
        readonly Dictionary<Actor,Barrier> impacts=new Dictionary<Actor,Barrier>();
        int assaultCount,breachCount;
        internal void EnableWalls()
        {
            live=this;
            RegisterStonework();
            RegisterCivic();
            EnableShips();
            EnableCombat();
            EnableForestry();
            EnableHousing();
            Camera.onPreCull+=RenderWorld;
            var movement=AccessTools.Method(typeof(Actor),"moveTo",new[]{typeof(WorldTile)});
            if(movement==null)
                throw new MissingMethodException("WorldBox movement API mismatch");
            const string patch="tides.cities.wall-step";
            var hooks=Harmony.GetPatchInfo(movement);
            if(hooks==null||!System.Linq.Enumerable.Contains(hooks.Owners,patch))
                new Harmony(patch).Patch(movement,prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(AllowStep)));
            new Harmony(patch).Patch(AccessTools.Method(typeof(Actor),"findCurrentTile"),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(BeforeReconcile)),
                postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(AfterReconcile)));
            var capture=AccessTools.Method(typeof(City),"addCapturePoints",new[]{typeof(Actor),typeof(int)});
            if(capture==null)return;
            hooks=Harmony.GetPatchInfo(capture);
            if(hooks==null||!System.Linq.Enumerable.Contains(hooks.Owners,patch))
                new Harmony(patch).Patch(capture,prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(CaptureInside)));
        }
        // Outside troops must reach a gap before scoring occupation from behind a wall.
        static bool CaptureInside(City __instance,Actor __0,ref int __1)
        {
            var map=live?.blocking;
            if(map==null||__instance?.data==null||__1<=0||__0==null||__0.asset==null||__0.asset.flying||
               __0.asset.ignore_blocks||__0.asset.is_boat||__0.kingdom==null)return true;
            var from=__0.current_tile;var center=__instance.getTile();
            if(from==null||center==null)return true;
            __1=live.Occupation(__instance,__0,__1);
            return __1>0;
        }
        int Occupation(City city,Actor soldier,int points){
            var map=blocking;var from=soldier.current_tile;var center=city.getTile();
            var enemy=soldier.kingdom;
            if(map==null||from==null||center==null||city?.data==null||enemy?.data==null||points<=0)return points;
            // A capital can change hands and dispose its old kingdom during the same
            // native zone pass. Never consult that kingdom or its obsolete wall index.
            if(!wallOwners.TryGetValue(city.id,out var e)||e.Error!=null||e.K?.data==null||
                e.K==enemy||!e.K.cities.Contains(city))return points;
            int dx=center.x-from.x,dy=center.y-from.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            for(int i=1;i<n;i++){
                var t=Tile(Fort.Sample(from.x,dx,i,n),Fort.Sample(from.y,dy,i,n));
                if(t==null||!map.TryGetValue(t,out var b)||b.Fort.City!=city.id||!b.Fort.Primary||
                    !b.Enemies.Contains(enemy)||!b.Standing(t))continue;
                b.Fort.Denied+=points;return 0;
            }
            // Even a short guarded stretch covers a flank, but never award
            // this benefit to a drawing, an empty tower or a distant fort.
            int dist=D(from,center);
            if(dist<=25)return points;
            foreach(var f in e.R.Forts){
                if(f.City!=city.id||!f.Primary)continue;
                if(f.RequiresAdvance(clock,dist)&&Hostile(e.K.id,enemy.id)){
                    f.Denied+=points;return 0;
                }
                if(f.Posted==0)continue;
                foreach(var order in f.Posts){
                    int i=order.Key;if(i<0||i>=f.Route.Length||!f.Intact(i))continue;
                    var post=Point(f.Route[i]);
                    if(post==null||!Fort.Flank(dist,D(post,center),D(post,from))||
                        !map.TryGetValue(post,out var b)||b.Fort!=f||!b.Enemies.Contains(enemy)||!b.Standing(post))continue;
                    var guard=World.world.units.get(order.Value);
                    if(Soldier(guard,e.K)&&D(guard.current_tile,post)<=16)return f.Contest(enemy.id,points);
                }
            }
            return points;
        }
        void OnDestroy()
        {
            Camera.onPreCull-=RenderWorld;
            ReleaseArchive();
            ReleaseScene();
            if(ReferenceEquals(live,this)){ResetWalls();live=null;}
            ClearPaint();
        }
        void ResetWalls()
        {
            lots.Clear();managedSites.Clear();mounted.Clear();dispatched.Clear();
            ResetForestry();
            frontline.Clear();correctedSteps=0;trenches=null;lock(crossings)crossings.Clear();blocking=null;assaultCount=breachCount=0;
            lock(impacts)impacts.Clear();
        }
        partial void TraceStep(Actor actor,WorldTile next);
        // Pass through ordinary movement without allocating or asking the pathfinder.
        static bool AllowStep(Actor __instance,WorldTile __0)
        {
            var sim=live;
            if(ReferenceEquals(sim,null))return true;
            var map=sim.blocking;
            sim.TraceStep(__instance,__0);
            if(__0==null)return true;
            var a=__instance;var start=a.current_tile;
            if(start==null||start==__0||map==null)return sim.CrossDitch(a,__0);
            if(sim.BlockPath(a,start,__0))return false;
            return sim.CrossDitch(a,__0);
        }
        readonly Dictionary<int,int> meleePressure=new Dictionary<int,int>();
        void ResolveAssaults()
        {
            if(blocking==null){lock(impacts)impacts.Clear();return;}
            lock(impacts)
            {
                meleePressure.Clear();
                foreach(var pair in impacts)
                {
                    var a=pair.Key;var b=pair.Value;var f=b.Fort;var cell=b.Cell;
                    Entry owner;
                    if(!Live(a)||Driving(a)||a.kingdom==null||!states.TryGetValue(b.Owner,out owner)||!owner.R.Forts.Contains(f)||
                       !b.Enemies.Contains(a.kingdom)||cell.Part>=f.Hp.Length||f.Hp[cell.Part]==0)continue;
                    var site=Tile(cell.X,cell.Y);
                    if(!b.Standing(site)||D(a.current_tile,site)>8||(site.zone_city!=null&&site.zone_city.id!=f.City))continue;
                    if(a.is_profession_warrior&&(EnemyInReach(a,3)!=null||f.Primary&&Divert(a,b)))continue;
                    f.Stops++;f.Contact(clock,cell);
                    int key=f.Route[f.First(cell.Part)],count;
                    meleePressure.TryGetValue(key,out count);
                    // A packed column cannot put every soldier on the same face.
                    // Other soldiers still block; siege crews can attack independently.
                    if(count>=3)continue;
                    meleePressure[key]=count+1;
                    bool engineer=false;int force=a.is_profession_warrior?6:2;
                    Entry side;
                    if(a.is_profession_warrior&&states.TryGetValue(a.kingdom.id,out side)){
                        var arm=FieldDoctrine.Branch(a.getID(),side.Army.Age);
                        if(arm==Arm.Sapper){engineer=true;force+=cell.Gate?3:1;}
                        if(arm==Arm.Missile||arm==Arm.Wing)force=3;
                    }
                    int defenders=0;
                    Actor relief=null;int nearest=24*24;
                    if(owner.GuardTick!=clock){owner.GuardTick=clock;owner.Defenders.Clear();foreach(var u in owner.Troops)if(Live(u)&&u.is_profession_warrior)owner.Defenders.Add(u);}
                    foreach(var guard in owner.Defenders)
                    {
                        if(!Soldier(guard,owner.K)||Driving(guard)||Assigned(owner,guard)||!guard.current_tile.isSameIsland(site))continue;
                        int distance=D(guard.current_tile,site);
                        if(distance<=36){if(FieldLane(guard.current_tile,site)&&++defenders==3)break;continue;}
                        if(distance<nearest&&!guard.is_moving&&!Driving(guard)&&!Assigned(owner,guard)&&
                           guard.city!=null&&guard.city.id==f.City&&guard.current_tile.isSameIsland(site)){
                            relief=guard;nearest=distance;
                        }
                    }
                    if(count==0&&defenders==0&&relief!=null)relief.goTo(site);
                    force=Fort.FootBlow(force,f.Tier[cell.Part],defenders,engineer);
                    var attacker=states.TryGetValue(a.kingdom.id,out var attacking)?attacking.R:null;
                    if(a.is_profession_warrior&&attacker!=null&&attacker.Has(cell.Gate?Art.Ram:Art.Breaker))force+=2;
                    int before=f.Hp[cell.Part];
                    int impact=owner.R.Impact(cell.Gate,force);
                    if(f.Tier[cell.Part]<=3&&a.is_profession_warrior)
                        f.Assault(cell.Part,false,Math.Max(2,impact)+(cell.Gate?2:0));
                    else f.Press(cell.Part,clock,impact);
                    assaultCount++;
                    WallImpact(f,cell,before-f.Hp[cell.Part],false,a.kingdom.id);
                    owner.R.Lineage.Inspire(1);
                    if(owner.R.Has(Art.Resolve)&&f.Hp[cell.Part]>0)f.Rest=6;
                    if(f.Hp[cell.Part]==0)
                    {
                        breachCount++;owner.R.Note="城 "+f.City+" 被攻破一段";
                        if(attacker!=null){
                            attacker.BreachReward();attacker.Lineage.Inspire(1,24);
                            if(Hostile(attacker.Owner,owner.R.Owner)){
                                attacker.Contact.Learn(attacker,owner.R,ContactKind.Breach,owner.Name,2);
                                owner.R.Contact.Learn(owner.R,attacker,ContactKind.Breach,attacking.Name,2);
                            }
                        }
                    }
                    else if(!a.is_invincible&&defenders>0&&(f.Tier[cell.Part]>3||(clock+a.getID())%3==0)){
                        HurtTroop(a,Fort.Sally(defenders,f.Tier[cell.Part],owner.R.Has(Art.Thorn)),false,owner.K.id,"守军反击");
                        f.ReturnFire(clock,f.Tier[cell.Part]);
                    }
                }
                impacts.Clear();
            }
        }
        readonly Dictionary<long,Entry> wallOwners=new Dictionary<long,Entry>();
        void IndexWalls()
        {
            wallBlocks.Clear();wallOwners.Clear();
            raiders.Clear();
            var wild=new List<Kingdom>();
            foreach(var k in World.world.kingdoms_wild)
                if(k!=null)wild.Add(k);
            TrimCrossings();
            Dictionary<WorldTile,Barrier> map=null,ditches=null;
            foreach(var e in current)
            {
                e.UnderRaid=false;
                if(e.Error!=null||e.R.Forts.Count==0)continue;
                var enemies=new HashSet<Kingdom>();
                foreach(var other in current)if(Hostile(e.K.id,other.K.id))enemies.Add(other.K);
                foreach(var k in wild)if(k!=e.K&&(e.K.isEnemy(k)||k.isEnemy(e.K))){
                    enemies.Add(k);
                    if(k.countUnits()>0){raiders.Add(k);e.UnderRaid=true;}
                }
                if(enemies.Count==0)continue;
                if(e.EnemyCache!=null&&e.EnemyCache.SetEquals(enemies))enemies=e.EnemyCache;
                else e.EnemyCache=enemies;
                foreach(var f in e.R.Forts)
                {
                    if(f.Cells==null)continue;
                    if(f.Primary)wallOwners[f.City]=e;
                    for(int i=0;i<f.Cells.Length;i++)
                    {
                        if(!f.Intact(i))continue;
                        var cell=f.Cells[i];var tile=Tile(cell.X,cell.Y);
                        if(!WallGround(tile,f)||!Stone(tile.building)||f.Stones==null||tile.building.getID()!=f.Stones[i])continue;
                        if(f.Earthwork){
                            if(ditches==null)ditches=new Dictionary<WorldTile,Barrier>();
                            ditches[tile]=new Barrier{Fort=f,Cell=cell,Owner=e.K.id,BuildingId=f.Stones[i],Enemies=enemies};
                            continue;
                        }
                        if(map==null)map=new Dictionary<WorldTile,Barrier>(blocking?.Count??256);
                        for(int x=(cell.X-2)>>3;x<=(cell.X+2)>>3;x++)
                        for(int y=(cell.Y-2)>>3;y<=(cell.Y+2)>>3;y++)wallBlocks.Add(Site.Key(x,y));
                        // Never mutate a snapshot still visible to movement workers.
                        if(blocking!=null&&blocking.TryGetValue(tile,out var prior)&&prior.Fort==f&&prior.BuildingId==f.Stones[i]&&
                           prior.Owner==e.K.id&&prior.Enemies==enemies&&prior.Cell.Part==cell.Part&&
                           prior.Cell.Gate==cell.Gate&&prior.Cell.Corner==cell.Corner)map[tile]=prior;
                        else map[tile]=new Barrier{Fort=f,Cell=cell,Owner=e.K.id,BuildingId=f.Stones[i],Enemies=enemies};
                    }
                }
            }
            trenches=ditches;blocking=map;
        }

        static bool Free(Actor a,City town)
        {
            return Live(a)&&a.city==town&&a.is_profession_citizen&&a.isAdult()&&!a.isInsideSomething()
              && !a.is_moving&&!a.is_unconscious&&!a.asset.is_boat&&!a.isTask("chop_trees")&&!a.isCarryingResources();
        }
        static Actor Volunteer(Entry e,City town,WorldTile site,long except=0)
        {
            Actor best=null;int dist=int.MaxValue;
            var home=e.R.DistrictLife(town.id);var daily=home?.Residents;
            foreach(var a in e.Local(town.id))
            {
                if(!Free(a,town)||a.getID()==except)continue;
                long id=a.getID();
                if(home?.Migration.Trip?.Actor==id)continue;
                if(daily!=null&&(daily.Busy(id)||daily.NeedsBreak(id,e.R.Tick)))continue;
                if(e.R.Forts.Exists(line=>line.Employs(id))||e.R.Shops.Exists(shop=>shop.Worker==id)||e.R.Towns.Exists(t=>t.Worker==id||t.Plan.Worker==id))continue;
                int d=D(a.current_tile,site);
                if(d<dist&&site.isSameIsland(a.current_tile)){dist=d;best=a;if(d<=4)break;}
            }
            return best;
        }
        void Construct(Entry e,City city,Fort f,int offset,Works shop)
        {
            var r=e.R;
            if(f.Cells==null||f.Recheck||f.TreeCount!=0||(r.Tick+offset)%7==0)f.Prepare((x,y)=>TerrainOf(x,y,city));
            f.AdvanceWork();
            // Disengage builders before pathing. A governor may not replace a breach under enemy feet.
            if(f.RebuildDelay>0||f.Rest>0||f.ContactUntil>clock||city.isInDanger()){
                if(f.Worker!=0||f.Helpers.Count!=0)f.StandDown();
                return;
            }
            if(f.Coast==null){
                f.Coast=new bool[f.Tier.Length];
                foreach(var c in f.Cells)if(!f.Coast[c.Part]&&Shore(c.X,c.Y))f.Coast[c.Part]=true;
            }
            if(r.Tech[4]<2||!city.hasAnyFood()){f.Worker=0;f.Helpers.Clear();return;}
            WorkShift(e,city,f,offset,shop,ref f.Job,ref f.Worker,ref f.Lease,ref f.Work,true);
            if(!f.Primary)return;
            int max=f.Builders(city.getPopulationPeople())-1;
            if(f.Helpers.Count>max)f.Helpers.RemoveRange(max,f.Helpers.Count-max);
            if(max==0||f.CompleteLine()){f.Helpers.Clear();return;}
            while(f.Helpers.Count<max)f.Helpers.Add(new Fort.Crew());
            for(int i=0;i<max;i++){
                var helper=f.Helpers[i];
                WorkShift(e,city,f,offset+i+1,shop,ref helper.Part,ref helper.Worker,ref helper.Lease,ref helper.Progress,false);
            }
        }
        void WorkShift(Entry e,City city,Fort f,int offset,Works shop,ref int part,ref long id,ref int lease,ref int progress,bool lead){
            var r=e.R;bool dry=city.amount_wood<1;
            if(part>=0&&(part>=f.Tier.Length||f.Stations[part]<0||id>0&&lease<=0||
                dry&&f.Trees[part]<0||f.Suppressed!=null&&f.Suppressed[part]>0)){
                if(id>0&&lease<=0)f.Postpone(part,16);
                part=-1;id=0;lease=progress=0;
            }
            if(part<0){
                if((r.Tick+offset)%3!=0)return;
                part=f.ChooseWork(r.Tech[4],!lead,dry);id=0;lease=progress=0;
                if(part<0)return;
            }
            if(f.Trees[part]>=0){
                id=0;
                if(!ClearFrontage(e,city,f,part,shop,offset)){f.Postpone(part,10);part=-1;progress=0;}
                return;
            }
            if(!f.Gap(part)&&f.Hp[part]==f.Strength(part)&&f.Tier[part]>=r.Tech[4]){
                part=-1;id=0;progress=0;return;
            }
            var pos=f.Cells[f.Stations[part]];
            var site=Tile(pos.X,pos.Y);
            var a=id==0?null:World.world.units.get(id);
            if(!Live(a)||a.city!=city||!a.is_profession_citizen||a.isInsideSomething()||a.is_unconscious||
               a.isCarryingResources()||a.isTask("chop_trees")||!a.current_tile.isSameIsland(site)){
                id=0;
                if((r.Tick+offset)%3!=0)return;
                a=Volunteer(e,city,site,shop==null?0:shop.Worker);
                if(a==null){f.Postpone(part,6);part=-1;progress=0;return;}
                id=a.getID();lease=24+(int)Math.Sqrt(D(a.current_tile,site));
                if(D(a.current_tile,site)>9)a.goTo(site);
            }
            lease--;
            marks.Add(new Mark(a.current_tile,f.Tier[part]==0?"筑墙":"修缮",Color.yellow));
            if(D(a.current_tile,site)>9){
                if(!a.is_moving||lease%6==0)a.goTo(site);
                return;
            }
            // Only the lead uses the workshop's single reserved tool.
            if(lead&&progress==0&&shop!=null&&shop.X>=0&&!shop.Relocating){
                progress=shop.Tool(r);
                if(progress>0){shop.Tools++;shop.ToolJob=part;}
                else shop.ToolJob=-1;
            }
            if(progress==0&&(r.Has(Art.Watch)||(r.Tick*17+offset)%60<r.Steps(4)))progress=1;
            if(!f.BuildPart(part,r.Tech[4],ref progress))return;
            if(!lead||shop==null||shop.ToolJob!=part||shop.Tools%2!=0||!r.Special(1))city.takeResource("wood",1);
            if(lead&&shop!=null)shop.ToolJob=-1;
            r.DistrictLife(city.id)?.Residents.Labour(id,r.Tick);
            r.Repairs++;part=-1;id=0;lease=0;r.Lineage.Inspire(1,12);
            r.Note="城 "+city.id+" · "+f.LineName()+" "+f.CountBuilt()+"/"+f.Tier.Length+" 段";
        }
        void SurveyInner(City city,WorldTile center,Fort f,Realm r){
            f.SurveyAt=r.Tick+47+(int)(city.id%13);
            var plots=Buildings(city);
            var taken=OtherSites(r,f);
            var cached=new Dictionary<int,int>();
            Func<int,int,int> terrain=(x,y)=>{
                int key=Site.Key(x,y),value;
                if(cached.TryGetValue(key,out value))return value;
                var t=Tile(x,y);
                return cached[key]=taken.Contains(key)?3:!Land(t)||!center.isSameIsland(t)?6:TerrainOf(x,y,city);
            };
            if(f.Route!=null){
                // Freeze the footprint even when the town centre or industry moves.
                var locked=new District(f.X,f.Y,plots,terrain,0,f.Route);
                f.Prepare(terrain);f.Measure(locked);
                if(f.Rest>0||f.RebuildDelay>0||city.isInDanger())return;
                var straight=District.Straighten(f,plots,terrain,null);
                if(straight!=null&&f.Plan(straight,terrain))return;
                if(!Array.Exists(f.Route,k=>{
                    int g=terrain(k>>16,k&65535);return g!=1&&g!=2&&g!=5;
                }))return;
                var repair=District.Detour(f,plots,terrain);
                if(repair!=null){f.Plan(repair,terrain);return;}
            }
            var plan=District.FirstRing(center.x,center.y,plots,terrain,f);
            if(plan!=null&&f.Route!=null&&f.Report.Safe>0&&
                plan.Audit(new HashSet<int>(plan.Edge())).Safe<f.Report.Safe)return;
            if(plan!=null)f.Plan(plan,terrain);
        }
        void WorkRing(Entry e,City city,Fort f,int offset,Works shop){
            var r=e.R;
            int pulse=r.Tick+offset;
            if(f.RebuildDelay>0||f.Rest>0||f.ContactUntil>clock||city.isInDanger()){
                Construct(e,city,f,offset,shop);return;
            }
            bool core=r.Has(Art.Core)&&pulse%12==0;
            if(core||r.Has(Art.Briar)&&f.Rest==0&&pulse%(r.Has(Art.Grove)?5:15)==0)
                for(int i=0;i<f.Hp.Length;i++)if(f.Hp[i]>0&&f.Hp[i]<f.Strength(i))
                {f.Hp[i]=Math.Min(f.Strength(i),f.Hp[i]+(core?3:r.Has(Art.Grove)?2:1));break;}
            if(r.Tech[4]==10&&f.Rest==0&&(r.Tick+offset)%6==0)
                for(int i=0;i<f.Hp.Length;i++)if(f.Tier[i]==10&&f.Hp[i]>0&&f.Hp[i]<f.Strength(i))
                {f.Hp[i]++;break;}
            Construct(e,city,f,offset,shop);
        }
        // A legacy flood-fill perimeter may be a disconnected maze with no
        // shelter at all. Release it only after auditing its *actual* paid tiles.
        // Do not touch a defended outer ring or a ruin without an active city.
        bool RetireMaze(Realm r,City town,Fort old,Fort core){
            if(core?.Route==null||core.Stones==null||core.Rest>0||core.RebuildDelay>0||
                old?.Route==null||old.Stones==null||old.Rest>0||old.RebuildDelay>0||
                old.ContactUntil>clock||core.ContactUntil>clock||town.isInDanger()||
                (r.Tick+town.id)%23!=0||!District.Tangled(old.Route))return false;
            var plots=Buildings(town);
            if(plots.Count==0)return false;
            var survey=new District(old.X,old.Y,plots,(x,y)=>TerrainOf(x,y,town),0,old.Route);
            old.Measure(survey);
            if(old.Report.Safe>old.NoWalls.Safe||old.Report.Housed>old.NoWalls.Housed||
                old.Report.Stock>old.NoWalls.Stock)return false;
            if(core.Superseded==null)core.Superseded=new Dictionary<int,long>();
            if(old.Superseded!=null)foreach(var entry in old.Superseded)core.Superseded[entry.Key]=entry.Value;
            for(int i=0;i<old.Route.Length;i++)if(old.Stones[i]>0)core.Superseded[old.Route[i]]=old.Stones[i];
            old.StandDown();r.Forts.Remove(old);return true;
        }
        Fort BuildRings(Entry e,City city,WorldTile center,int offset,out Works shop){
            var r=e.R;
            var inner=r.Forts.Find(x=>x.City==city.id&&x.Layer==DefenceLine.Inner);
            var outer=r.Forts.Find(x=>x.City==city.id&&x.Layer==DefenceLine.Curtain&&x.Belt==0);
            if(outer?.Route!=null&&outer.Cells==null)outer.Prepare((x,y)=>TerrainOf(x,y,city));
            int people=city.getPopulationPeople();
            bool start=r.Tech[4]>=2&&people>=(r.Lineage.Family==3?60:24)&&!city.isInDanger();
            // Preserve existing curtains. A long unfinished project with no
            // protection yet may get a separate core, never financed by salvage.
            if(inner==null&&start&&(r.Tick+offset)%17==0&&
               (outer==null||outer.Route==null||outer.Route.Length>120&&!outer.CompleteLine()&&
                outer.Report!=null&&outer.Report.Safe==0&&outer.Closed().Count*2<outer.Route.Length)&&
               !r.Forts.Exists(x=>x.City==city.id&&x.Layer==DefenceLine.Keep)){
                var candidate=new Fort{City=city.id,Layer=DefenceLine.Inner};
                SurveyInner(city,center,candidate,r);
                if(candidate.Route!=null){inner=candidate;r.Forts.Add(inner);}
                else if(outer==null){outer=new Fort{City=city.id};r.Forts.Add(outer);}
            }
            if(inner!=null&&(inner.Cells==null||inner.SurveyAt<=r.Tick||inner.Report==null||
                inner.Recheck&&inner.Rest==0&&inner.RebuildDelay==0&&(r.Tick+offset)%11==0&&inner.CompleteLine()))SurveyInner(city,center,inner,r);
            if(RetireMaze(r,city,outer,inner))outer=null;
            bool sealedRing=inner!=null&&inner.Stones!=null&&inner.CompleteLine();
            bool expand=r.Lineage.Family!=3&&inner!=null&&inner.ExpansionReady(people,start&&city.hasAnyFood()&&city.amount_wood>=4,city.isInDanger());
            if(outer==null&&expand&&(r.Tick+offset)%31==0){
                var next=new Fort{City=city.id};
                Survey(city,center,next,r,inner);
                if(next.Route!=null){outer=next;r.Forts.Add(outer);}
            }
            bool priority=inner!=null&&(!sealedRing||inner.Rest>0||inner.Quiet<12&&inner.Report.Safe>inner.NoWalls.Safe);
            var focus=priority?inner:outer??inner;
            shop=RunWorkshop(e,city,center,focus,offset);
            if(inner!=null){
                if(priority||outer==null||outer.CompleteLine()&&outer.Rest==0)
                    WorkRing(e,city,inner,offset,shop);
                else inner.StandDown();
            }
            if(outer!=null){
                if(!priority&&(outer.SurveyAt<=r.Tick||outer.Recheck&&outer.Route!=null&&
                    (outer.CountBuilt()==outer.Tier.Length||outer.Rest>0)))
                    Survey(city,center,outer,r,inner);
                if(outer.Route!=null){
                    if(priority&&outer.Rest==0)outer.StandDown();
                    else WorkRing(e,city,outer,offset,priority?null:shop);
                    if(!priority&&r.Lineage.Family!=3){ExpandCity(e,city,center,outer,offset,people);MaintainWorks(e,city,center,outer,offset);}
                }
            }
            return focus;
        }
        void Civil(Entry e)
        {
            var r=e.R;
            r.Forts.RemoveAll(f=>!e.K.cities.Exists(c=>c.id==f.City));
            if(r.Tick%16==0)r.Shops.RemoveAll(s=>!e.K.cities.Exists(c=>c.id==s.City));
            int offset=0;
            foreach(var city in e.K.cities)
            {
                offset++;
                var center=city.getTile();
                if(center==null)continue;
                if(r.Tech[4]>=1&&city.isInDanger())marks.Add(new Mark(center,"警戒",Gold));
                Works shop;
                var f=BuildRings(e,city,center,offset,out shop);
                var life=AdvanceTown(e,city,center,shop,f);
                BuildDistrict(e,city,center,shop,life,f);
                RunProduction(e,city,life,shop,f);
                RunResidents(e,city,life,shop,f);
            }
        }
    }
}
