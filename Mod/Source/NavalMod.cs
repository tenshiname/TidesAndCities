using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.api;
using UnityEngine;

namespace Tides.Naval
{
    public sealed class NavalMod : BasicMod<NavalMod>
    {
        protected override void OnModLoad()
        {
            gameObject.AddComponent<TidesRuntime>().EnableWalls();
            TidesRuntime.RegisterGovernment();TidesRuntime.RegisterArsenal();
            TidesRuntime.AddWorldSizes();
            TidesRuntime.RegisterHost();TidesRuntime.DiplomacyHooks();
            new HarmonyLib.Harmony("tides.cities.ledger").Patch(
                HarmonyLib.AccessTools.Method(typeof(NameGenerator),"generateName"),
                postfix:new HarmonyLib.HarmonyMethod(typeof(TidesRuntime),"NewName"));
            Debug.Log("[Tides] 0.38.0");
        }
    }

    public sealed partial class TidesRuntime : MonoBehaviour
    {
        internal sealed class Entry
        {
            public Realm R;
            public Kingdom K;
            public string Name,Error;
            public object Data;
            public bool War;
            public bool UnderRaid;
            public ulong Opponents;
            public HashSet<Kingdom> EnemyCache;
            public long Culture,Hub;
            public int Development;
            public readonly List<Actor> Defenders=new List<Actor>();
            public readonly List<Actor> Troops=new List<Actor>();
            public readonly Dictionary<long,List<Actor>> ByCity=new Dictionary<long,List<Actor>>();
            public readonly List<KeyValuePair<long,Actor>> Hulls=new List<KeyValuePair<long,Actor>>();
            public readonly Dictionary<long,Vessel> ByHull=new Dictionary<long,Vessel>();
            static readonly List<Actor> emptyRoster=new List<Actor>();
            public List<Actor> Local(long town)=>ByCity.TryGetValue(town,out var v)?v:emptyRoster;
            public int GuardTick=-1,CouncilTick=-1;
            public readonly FieldReport Army=new FieldReport();
            public List<Building> Ports=new List<Building>();
        }
        static readonly FieldInfo DockField=typeof(Building).GetField("component_docks",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        static readonly FieldInfo BoatsField=typeof(City).GetField("_boats",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        readonly Dictionary<long,Entry> states=new Dictionary<long,Entry>();
        readonly Dictionary<long,Actor> actors=new Dictionary<long,Actor>();
        readonly Dictionary<long,Building> harbours=new Dictionary<long,Building>();
        readonly List<Contact> fleet=new List<Contact>();
        readonly BattleCommand admiral=new BattleCommand{LocalStores=true};
        readonly HashSet<WorldTile> stations=new HashSet<WorldTile>();
        readonly HashSet<long> wake=new HashSet<long>();
        bool Berth(WorldTile tile,Contact c,bool compact)
        {
            if(tile==null||!tile.Type.ocean||!actors[c.Ship.Id].current_tile.isSameIsland(tile))return false;
            if(!compact&&wake.Contains(Fleet.Cell(tile.x,tile.y)))return false;
            if(!stations.Add(tile))return false;
            bool capital=c.Job==Duty.Line||c.Job==Duty.Carrier;
            int span=capital?7:c.Job==Duty.Sub?4:5,height=capital?3:2;
            if(c.Plan.Hull.Era<=5){span=2;height=2;}
            for(int x=-span;x<=span;x++)for(int y=-height;y<=height;y++)
                wake.Add(Fleet.Cell(tile.x+x,tile.y+y));
            return true;
        }
        readonly List<WorldTile> waters=new List<WorldTile>();
        readonly List<Entry> current=new List<Entry>();
        readonly List<long> expired=new List<long>();
        readonly Dictionary<long,int[]> cultures=new Dictionary<long,int[]>();
        readonly HashSet<long> present=new HashSet<long>();
        object lastMap;
        int lastSeed;
        double lastTime=-1;
        string fault;
        int clock;
        const double Interval=1.0;
        static Docks Dock(Building b){return b==null?null:DockField.GetValue(b) as Docks;}
        static int D(WorldTile a,WorldTile b)
        { if(a==null||b==null)return int.MaxValue;int x=a.x-b.x,y=a.y-b.y;return x*x+y*y; }
        static WorldTile Tile(int x,int y)
        {return x<0||y<0||x>=MapBox.width||y>=MapBox.height?null:World.world.GetTile(x,y);}
        static bool Live(Actor a){return a!=null&&a.isAlive()&&a.current_tile!=null&&a.hasHealth()&&a.getHealth()>0&&a.asset!=null;}
        bool Hostile(long a,long b)
        {
            Entry k,l;
            return a!=b&&states.TryGetValue(a,out k)&&states.TryGetValue(b,out l)&&k.K?.data!=null&&l.K?.data!=null&&k.K.isInWarWith(l.K);
        }
        void Update()
        {
            AdvanceOars();AdvanceCues();
            try{NativeUI();SeaInput();}catch(Exception ex){uiFault=true;Debug.LogError("[Tides] UI: "+ex);}
            try
            {
                var w=World.world;
                if(w==null||Config.worldLoading||w.kingdoms==null||w.units==null){ResetWalls();paint=null;HideScene();lastMap=null;return;}
                double time=w.getCurWorldTime();
                if(!ReferenceEquals(lastMap,w.kingdoms)||lastSeed!=MapBox.current_world_seed_id||time<lastTime)
                {
                    lastMap=w.kingdoms;lastSeed=MapBox.current_world_seed_id;
                    ResetWalls();ClearPaint();HideScene();admiral.Reset();waters.Clear();ResetArchive();
                    admiral.Fire.Water=(x,y)=>{var t=Tile(x,y);return t!=null&&t.Type.ocean;};
                    states.Clear();ResetTrade();density.Clear();current.Clear();actors.Clear();fleet.Clear();harbours.Clear();marks.Clear();
                    refreshRoutes=-1;portValues.Clear();envoyRoutes.Clear();itineraries.Clear();jurisdiction.Clear();pressure.Clear();supplyPorts.Clear();RepairTransportIds(w);ReadNames(w);
                    lastTime=time;fault=null;
                }
                if(fault!=null||Math.Floor(time/Interval)<=Math.Floor(lastTime/Interval))return;
                // Do not overwrite a newly moved soldier's last legal step on tick frames.
                if(blocking!=null&&frontline.Count!=0)CheckFrontline();
                lastTime=time;clock=(int)(time/Interval);
                CostSample(0);Tick(w);CostSample(7);
            }
            catch(Exception ex)
            {
                if(fault==null)Debug.LogError("[Tides] simulation paused: "+ex);
                ResetWalls();paint=null;HideScene();
                fault=ex.GetType().Name+" "+ex.Message;
            }
        }
        partial void CostSample(int phase);
        void Tick(MapBox w)
        {
            if(DockField==null||BoatsField==null)throw new MissingFieldException("WorldBox 0.51.2 dock/boat API");
            density.Clear();current.Clear();present.Clear();harbours.Clear();actors.Clear();fleet.Clear();cultures.Clear();marks.Clear();lots.Clear();
            foreach(var k in w.kingdoms)
            {
                if(k==null||!k.hasCities()||k.data==null)continue;
                Entry e;
                present.Add(k.id);
                if(!states.TryGetValue(k.id,out e)||!ReferenceEquals(e.Data,k.data))
                {
                    e=new Entry{K=k,Data=k.data};
                    states[k.id]=e;ReadHost(k);
                    try
                    {
                        string raw;k.data.get(Realm.DataKey,out raw,"");
                        e.R=Realm.Load(k.id,raw);
                    }
                    catch(Exception ex){e.Error="保留异常数据："+ex.Message;Debug.LogWarning("[Tides] "+k.id+" "+e.Error);}
                }
                e.Name=k.name;current.Add(e);
                if(e.Error!=null)continue;
                e.Culture=k.culture?.data==null?-1:k.culture.id;
                if(e.Culture>=0)
                {
                    int[] levels;
                    if(!cultures.TryGetValue(e.Culture,out levels))cultures[e.Culture]=levels=new int[6];
                    for(int i=0;i<6;i++)levels[i]=Math.Max(levels[i],e.R.Tech[i]);
                }
                e.Ports.Clear();
                // Bind once, including legacy saves. Subsequent annexation cannot reroll the tree.
                int largest=-1;long earliest=long.MaxValue;string founder=null;
                foreach(var city in k.cities)
                {
                    if(e.R.Lineage.Family<0)
                    {
                        int size=city.getPopulationPeople();
                        if(size>largest||size==largest&&city.id<earliest)
                        {
                            var model=city.getActorAsset();
                            if(model!=null&&!string.IsNullOrEmpty(model.id))
                            {largest=size;earliest=city.id;founder=model.id;}
                        }
                    }
                    foreach(var b in city.buildings)
                    {
                        if(b==null)continue;
                        lots.Add(b);
                        var dock=Dock(b);
                        if(dock==null||!b.isUsable()||b.current_tile==null||!dock.isDockGood())continue;
                        e.Ports.Add(b);harbours[b.getID()]=b;
                    }
                    var boats=BoatsField.GetValue(city) as IEnumerable<Actor>;
                    if(boats!=null)foreach(var a in boats)if(Live(a)&&a.kingdom==k&&a.asset.is_boat)actors[a.getID()]=a;
                }
                if(founder!=null)e.R.Lineage.Found(founder);
            }
            InheritAndTransfer();
            foreach(var e in current){
                e.Troops.Clear();e.Hulls.Clear();
                foreach(var local in e.ByCity.Values)local.Clear();
            }
            CollectBoats();
            expired.Clear();foreach(long id in states.Keys)if(!present.Contains(id))expired.Add(id);
            foreach(long id in expired)states.Remove(id);
            CostSample(1);ReadStonework();
            openings.Clear();spear.Clear();
            if(clock%120==0)lastRush.Clear();
            ResolveAssaults();
            CheckFelling();CostSample(2);
            foreach(var e in current)
            {
                if(e.Error!=null)continue;
                e.Opponents=0;
                foreach(var other in current)if(Hostile(e.K.id,other.K.id))e.Opponents|=1UL<<(int)(other.K.id&63);
                e.War=e.Opponents!=0;
                var r=e.R;
                if(!r.Manual)r.Doctrine=0;
                if(e.Culture>=0)r.Exchange(cultures[e.Culture]);
                int food=e.K.countTotalFood(),pop=e.K.getPopulationPeople();
                r.Scholarship=Scholarship(e,pop);
                r.Develop(e.Ports.Count>0,e.War,food==0,pop);
                r.Govern(food==0,e.War,e.Ports.Count>0,e.Ports.Count,food,pop);
                PrepareTowns(e);
                Civil(e);
                SurveyResidents(e);
                StockCities(e,food,pop);Outfit(e);
                Shipyard(e);
            }
            CostSample(3);IndexWalls();
            waters.Clear();admiral.Ports.Clear();
            foreach(var kv in actors)if(kv.Value?.kingdom!=null&&states.TryGetValue(kv.Value.kingdom.id,out var country))country.Hulls.Add(kv);
            foreach(var e in current)if(e.Error==null)Muster(e);
            foreach(var e in current)if(e.Error==null)foreach(var b in e.Ports)
            {
                var dock=Dock(b);
                if(dock==null||!dock.hasOceanTiles())continue;
                foreach(var t in dock.tiles_ocean)if(t!=null&&t.Type.ocean)
                {
                    admiral.Ports.Add(new BattleCommand.Anchorage(e.R.Owner,SeaAt(t),t.x,t.y,b.getID()));
                    break;
                }
            }
            ChartRoutes();RunTrade();
            admiral.SectorContact=ReportedSector;
            CostSample(4);ReadyArmy();
            MountForces();
            GuardCurtains();
            Confer();
            OrganizeLandings();
            Fleet.Step(fleet,Hostile,clock,Math.Abs(clock/24%6),admiral);
            DirectLandings();
            BeginActions();
            PunchThrough();BattleLines();InterceptField();
            LandSieges();
            Dispatch();
            FeedColumns();
            Patrol();
            ShoreGuns();
            FireTowers();
            MotorActions();
            FieldOrders();HoldObjectives();Shelter();
            RetireMotors();
            CostSample(5);WriteStonework();
            ReportCombat();
            PublishShips();
            stations.Clear();wake.Clear();
            // Reserve civilian and embarked hulls before assigning combat stations.
            foreach(var a in fleet)if(a.Job==Duty.Transport||a.LandingRun)
                Berth(actors[a.Ship.Id].current_tile,a,true);
            foreach(var a in fleet)Commit(a);
            CleanLedger();
            UpdateSeas();
            RecordNews();AdvanceHost();ColorLand();
            CostSample(6);int cadence=residentLoad>=5000?23:residentLoad>=1800||Span>=1024?9:1;
            foreach(var e in current)if(e.Error==null&&(cadence==1||e.R.Tick<4||(clock+e.R.Owner)%cadence==0))
                e.K.data.set(Realm.DataKey,e.R.Save());
        }
        int residentLoad;
        static void FlushKingdom(Kingdom __instance){
            if(live==null||__instance?.data==null||Config.worldLoading)return;
            if(live.states.TryGetValue(__instance.id,out var e)&&e.K==__instance&&e.Error==null&&e.R!=null)
                __instance.data.set(Realm.DataKey,e.R.Save());
        }
        int SeaAt(WorldTile tile)
        {
            for(int i=0;i<waters.Count;i++)if(tile.isSameIsland(waters[i]))return i;
            waters.Add(tile);return waters.Count-1;
        }
        Country Profile(Entry e)
        {
            int range=2;
            if(e.Ports.Count>1)
                foreach(var b in e.Ports)range=Math.Max(range,Math.Min(10,(int)Math.Sqrt(D(b.current_tile,e.Ports[0].current_tile))/8));
            var r=e.R;
            return new Country(e.K.id,Math.Min(10,Math.Max(1,r.Tech[5])),Math.Min(4,1+r.Tech[1]/3+(e.Ports.Count>=2?1:0)+(r.Special(5)?1:0)),
                25+r.Steps(1)*14/3+Math.Max(0,Math.Min(r.Tech[1],r.Tech[5])-8)*16+(r.Special(5)?12:0)+Math.Min(35,e.K.getPopulationPeople()/10),Math.Min(10,e.Ports.Count*2+e.K.countBoats()),
                e.War?9:2,range);
        }
        void Shipyard(Entry e)
        {
            var r=e.R;
            r.Ships.RemoveAll(v=>!actors.ContainsKey(v.Id)||actors[v.Id].kingdom!=e.K);
            if(r.Order!=null)
            {
                var o=r.Order;
                Building b;
                if(!harbours.TryGetValue(o.Port,out b)||b.kingdom!=e.K){r.Cancel();return;}
                if(admiral.Closed(o.Port)){r.Note="港口被封锁 · 船台停工";return;}
                if(o.Work>0)
                {
                    int done=1+((r.Tick*17)%60<r.Steps(5)?1:0);
                    if(o.Work>done&&r.Tick%3==0&&b.city!=null)
                    {
                        var shop=r.Shops.Find(z=>z.City==b.city.id);
                        if(shop!=null&&shop.X>=0&&!shop.Relocating)done+=shop.Fitting(r);
                    }
                    o.Work=Math.Max(0,o.Work-done);return;
                }
                if(o.Delay>0){o.Delay--;return;}
                var dock=Dock(b);
                // Do not turn a boat currently on the native fishing or merchant AI into a combat ship.
                var plan=r.Plans[o.Class];
                if(plan.Hull.Era>r.Tech[5]||plan.Hull.Dock>Profile(e).Dock){r.Cancel();return;}
                var made=plan.Hull.Duty==Duty.Transport&&!e.War?dock.buildBoatFromHere(b.city):LayKeel(b,dock,plan);
                if(made==null)
                {
                    o.Delay=12;r.Note="船坞等待空位或原料";
                    if(++o.Retries>=12)r.Cancel();
                    return;
                }
                actors[made.getID()]=made;
                var commissioned=r.Launch(made.getID());
                if(commissioned!=null){
                    commissioned.NavalBerth=plan.Hull.Duty!=Duty.Transport||e.War;
                    Fit(made,commissioned,plan,true);
                    if(scanned&&made.current_tile!=null&&hullsSeen.Add(plan.Hull.Type))
                        diary.Add(clock,NewsKind.Launch,r.Owner,-1,made.current_tile.x,made.current_tile.y,e.Name+" · 首艘"+plan.Hull.Type+"下水");
                }
                return;
            }
            if(r.Tech[5]<1||e.Ports.Count==0||r.Tick%5!=0||e.K.countTotalFood()<1||
               e.K.countBoats()>=e.Ports.Count*(2+r.Tech[5]+(e.War&&r.Doctrine==0?r.Tech[5]/2:0)))return;
            var port=StrategicPort(e);
            if(port==null)return;
            bool tender=e.War&&r.Tech[5]>=3&&r.Ships.Count>=2&&!r.Ships.Exists(v=>r.Plans[v.Class].Hull.Duty==Duty.Transport&&actors[v.Id].asset.id.StartsWith("boat_transport"));
            int idx=tender?r.Register(Profile(e),Duty.Transport):r.Choose(Profile(e),e.War);
            if(idx>=0)r.Queue(port.getID(),idx);
        }
        static Actor LayKeel(Building b,Docks dock,Blueprint p)
        {
            // A separate military order uses the local civilisation's native naval sprite.
            // Military berths are capped by the national port budget above, separately from civilian trade.
            City town=b.city;
            int timber=4+p.Hull.Dock*2;
            if(town==null||town.amount_wood<timber+4||!town.hasAnyFood()||!dock.hasOceanTiles())return null;
            var model=town.getActorAsset();
            if(model==null)return null;
            var template=AssetManager.actor_library.get("boat_transport_"+model.id);
            if(template==null||!template.is_boat)return null;
            WorldTile start=null;
            foreach(var t in dock.tiles_ocean)if(t!=null&&t.Type.ocean){start=t;break;}
            if(start==null)return null;
            var unit=World.world.units.createNewUnit(template.id,start);
            if(unit==null)return null;
            dock.addBoatToDock(unit);
            town.takeResource("wood",timber);
            return unit;
        }
        void Muster(Entry e)
        {
            Realm r=e.R;
            var country=Profile(e);
            e.ByHull.Clear();
            foreach(var hull in r.Ships)e.ByHull[hull.Id]=hull;
            foreach(var kv in e.Hulls)
            {
                var a=kv.Value;
                if(a.kingdom!=e.K||!Live(a))continue;
                e.ByHull.TryGetValue(kv.Key,out var ship);
                if(ship==null)
                {
                    if(r.Tech[5]==0)continue;
                    int index=r.Register(country,r.Tech[5]<2?Duty.Scout:Duty.Transport);
                    if(index<0)index=r.Register(country,Duty.Scout);
                    if(index<0)continue;
                    var home=a.getHomeBuilding();
                    ship=r.Commission(kv.Key,home==null?0:home.getID(),index);
                }
                var boat=a.getSimpleComponent<Boat>();
                bool loaded=false,army=false;
                if(boat!=null&&boat.getPassengers()!=null)foreach(var passenger in boat.getPassengers()){
                    if(passenger==null)continue;
                    loaded=true;
                    if(passenger.is_profession_warrior){army=true;break;}
                }
                Building port;
                if(!harbours.TryGetValue(ship.Home,out port)||port.kingdom!=e.K||admiral.Closed(ship.Home)&&e.Ports.Count>1)
                {
                    port=null;
                    foreach(var b in e.Ports)
                    {
                        if(admiral.Closed(b.getID()))continue;
                        var d=Dock(b);
                        if(d==null||!d.hasOceanTiles())continue;
                        foreach(var t in d.tiles_ocean)if(t!=null&&t.isSameIsland(a.current_tile))
                        {
                            if(port==null||D(a.current_tile,b.current_tile)<D(a.current_tile,port.current_tile))port=b;
                            break;
                        }
                    }
                    ship.Home=port==null?0:port.getID();
                }
                bool berthed=port!=null&&!admiral.Closed(ship.Home)&&D(a.current_tile,port.current_tile)<=49;
                if(berthed&&port.city!=null&&r.Special(8)&&(ship.Engine>0||ship.Leak>0))
                {
                    var shop=r.Shops.Find(z=>z.City==port.city.id);
                    if(shop!=null&&shop.X>=0&&!shop.Relocating&&shop.Spend()){ship.Engine=0;ship.Leak=0;}
                }
                if(berthed&&!loaded&&r.Tick%21==0)
                {
                    int idx=r.Register(country,r.Plans[ship.Class].Hull.Duty);
                    r.Refit(ship,idx);
                }
                if(!berthed&&r.Tick%15==0)r.Lineage.Inspire(2,3);
                Fit(a,ship,r.Plans[ship.Class]);
                fleet.Add(new Contact{War=e.War,Sea=SeaAt(a.current_tile),Doctrine=r.Doctrine,Arts=r.Lineage,Ship=ship,Plan=r.Plans[ship.Class],Nation=e.K.id,X=a.current_tile.x,Y=a.current_tile.y,
                    Life=Math.Max(1,100*a.getHealth()/Math.Max(1,a.getMaxHealth())),Passengers=loaded,MilitaryCargo=army,AtDock=berthed,
                    Stores=berthed&&port.city!=null?r.Store(port.city.id):null});
            }
        }
        void Commit(Contact c)
        {
            Actor actor=actors[c.Ship.Id];if(!Live(actor))return;
            int delta=c.Repair-c.Pending;
            if(delta!=0)
            {
                int amount=Math.Max(1,actor.getMaxHealth()*Math.Abs(delta)/100);
                if(delta<0){if(!actor.is_invincible)actor.changeHealth(-amount);}
                else actor.restoreHealth(Math.Min(amount,actor.getMaxHealth()-actor.getHealth()));
            }
            c.Life=actor.getHealth()<=0?0:Math.Max(1,100*actor.getHealth()/Math.Max(1,actor.getMaxHealth()));
            if(c.Life==0){Lost(c);actor.checkDeath();return;}
            if(!Live(actor)||c.Passengers||c.Job==Duty.Transport||c.LandingRun)return;
            if(TurnBack(c,actor))return;
            if(c.Ship.Engine>0 && clock%2==1)return;
            if(c.Ship.Retreat)
            {
                Building b;
                if(!c.AtDock&&!admiral.Closed(c.Ship.Home)&&harbours.TryGetValue(c.Ship.Home,out b))
                {
                    var tile=Dock(b).getOceanTileInSameOcean(actor.current_tile);
                    if(tile!=null)actor.goTo(tile);
                }
                return;
            }
            if(c.CloseAction&&!c.Evading)
            {
                // A distant formation slot can exceed the whole range of an oared ship.
                // Even a charging or stationary ship needs a free hull footprint.
                // Prefer a free lane on this side of the enemy, within weapon reach.
                WorldTile best=null;int score=int.MaxValue;
                int x=c.FoeX-c.X,y=c.FoeY-c.Y;
                for(int i=-3;i<=3;i++)for(int j=-3;j<=3;j++){
                    int tx=c.TargetX+i,ty=c.TargetY+j;
                    int u=c.FoeX-tx,v=c.FoeY-ty,d=u*u+v*v;
                    if(d<8||u*x+v*y<0||wake.Contains(Fleet.Cell(tx,ty)))continue;
                    int cost=4*(i*i+j*j)+(d>c.Range*c.Range&&c.Ship.Cooldown==0?6:0);
                    if(cost>=score)continue;
                    var t=Tile(tx,ty);
                    if(t==null||!t.Type.ocean||!actor.current_tile.isSameIsland(t))continue;
                    best=t;score=cost;
                }
                if(best!=null&&Berth(best,c,false)&&best!=actor.current_tile)actor.goTo(best);
                else {
                    if(best==null)Berth(actor.current_tile,c,true);
                    if(actor.is_moving)actor.stopMovement();
                }
                return;
            }
            if(clock%2!=0&&!c.Evading)return;
            if(c.Ship.Task=="绕障远征"||c.Ship.Task=="巡航截击")
            {
                var course=Tile(c.TargetX,c.TargetY);
                if(c.Group!=null&&c.Group.Sweeping&&(course==null||!course.Type.ocean||!actor.current_tile.isSameIsland(course))){
                    // Sector centres can be on a beach. Select connected water, not a land lock.
                    int best=int.MaxValue;
                    for(int dx=-4;dx<=3;dx++)for(int dy=-4;dy<=3;dy++){
                        int d=dx*dx+dy*dy;if(d>=best)continue;
                        var point=Tile(c.TargetX+dx,c.TargetY+dy);
                        if(point!=null&&point.Type.ocean&&actor.current_tile.isSameIsland(point)){best=d;course=point;}
                    }
                }
                if(course!=null&&course.Type.ocean&&actor.current_tile.isSameIsland(course)){
                    // Do not restart a long path around a cape every other round.
                    if(!actor.is_moving||c.Ship.RouteX!=course.x||c.Ship.RouteY!=course.y||clock-c.Ship.RouteTick>=12){
                        actor.goTo(course);c.Ship.RouteX=course.x;c.Ship.RouteY=course.y;c.Ship.RouteTick=clock;
                    }
                    return;
                }
            }
            if(c.Group!=null)
            {
                if(!c.Move){
                    if(Berth(actor.current_tile,c,false)){
                        if(actor.is_moving)actor.stopMovement();
                        return;
                    }
                    c.TargetX=c.X;c.TargetY=c.Y;
                }
                // Formation offsets can fall on beaches. Search the nearest water slots
                // before letting the native pathfinder go around an intervening island.
                for(int pass=c.Evading?1:0;pass<=1;pass++)for(int k=0;k<=(pass==0?7:4);k++)for(int dx=-k;dx<=k;dx++)for(int dy=-k;dy<=k;dy++)
                {
                    if(Math.Max(Math.Abs(dx),Math.Abs(dy))!=k)continue;
                    var slot=Tile(c.TargetX+dx,c.TargetY+dy);
                    if(!Berth(slot,c,pass==1))continue;
                    if(slot!=actor.current_tile)actor.goTo(slot);
                    return;
                }
                var goal=Tile(c.Group.GoalX,c.Group.GoalY);
                if(!c.Group.Rally&&goal!=null&&goal.Type.ocean&&actor.current_tile.isSameIsland(goal))
                {actor.goTo(goal);return;}
            }
            if(!c.Move)return;
            for(int part=4;part>0;part--)
            {
                var dest=Tile(c.X+(c.TargetX-c.X)*part/4,c.Y+(c.TargetY-c.Y)*part/4);
                if(dest==null||dest==actor.current_tile||!dest.Type.ocean||!actor.current_tile.isSameIsland(dest))continue;
                actor.goTo(dest);break;
            }
        }
    }
}
