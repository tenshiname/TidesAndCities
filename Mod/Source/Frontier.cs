using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void EnableCombat()
        {
            var h=new Harmony("tides.cities.batteries");
            h.Patch(AccessTools.Method(typeof(Actor),"updateStats",Type.EmptyTypes),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(BeforeHullStats)),
                postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(AfterHullStats)));
            h.Patch(AccessTools.Method(typeof(Boat),"Dispose",Type.EmptyTypes),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(ReleaseManifest)));
            h.Patch(AccessTools.Method(typeof(Actor),"u1_checkInside"),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(CheckCarrier)));
            h.Patch(AccessTools.Method(typeof(Boat),"isHomeDockOverfilled"),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(SeparateBerth)));
            h.Patch(AccessTools.Method(typeof(Actor),"tryToAttack"),prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(ShipAttack)));
            foreach(var t in new[]{typeof(Actor),typeof(Building)})
                h.Patch(AccessTools.Method(t,"getHit"),prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(InterceptWall)),
                    postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(AfterWeapon)));
        }
        static readonly System.Reflection.FieldInfo BoatOwner=AccessTools.Field(typeof(Boat),"actor");
        static readonly Action<Actor> LeaveCarrier=(Action<Actor>)Delegate.CreateDelegate(typeof(Action<Actor>),AccessTools.Method(typeof(Actor),"exitBoat"));
        static readonly System.Reflection.FieldInfo Carrier=AccessTools.Field(typeof(Actor),"inside_boat");
        static readonly System.Reflection.FieldInfo Aboard=AccessTools.Field(typeof(Actor),"is_inside_boat");
        static void Detach(Actor rider,ActorData data)
        {
            // Keep the last valid tile. No respawn, second landing or teleport to port.
            LeaveCarrier(rider);
            if(data!=null)data.transportID=-1;
        }
        static void ReleaseManifest(Boat __instance)
        {
            // Dispose clears the manifest even on removal paths that skipped deathAction.
            var riders=__instance.getPassengers();
            if(riders==null)return;
            foreach(var rider in riders)
                if(rider!=null&&ReferenceEquals(Carrier.GetValue(rider),__instance))
                    Detach(rider,ShipData.GetValue(rider) as ActorData);
        }
        static void CheckCarrier(Actor __instance,bool ___is_inside_boat,Boat ___inside_boat)
        {
            if(!___is_inside_boat)return;
            var hull=___inside_boat==null?null:BoatOwner.GetValue(___inside_boat) as Actor;
            var data=ShipData.GetValue(__instance) as ActorData;
            if(hull!=null&&hull.current_tile!=null&&data!=null&&ShipData.GetValue(hull)!=null&&
                hull.getID()==data.transportID)return;
            Detach(__instance,data);
        }
        static void RepairTransportIds(MapBox world)
        {
            int repaired=0;
            foreach(var rider in world.units.units_only_alive)
            {
                if(rider==null)continue;
                var data=ShipData.GetValue(rider) as ActorData;
                if(data==null||data.transportID<=0)continue;
                var hull=world.units.get(data.transportID);
                if(hull!=null&&hull.asset!=null&&hull.asset.is_boat)continue;
                Detach(rider,data);repaired++;
            }
            if(repaired>0)Debug.Log("[Tides] released missing transports: "+repaired);
        }
        static bool SeparateBerth(Boat __instance,ref bool __result)
        {
            // Military hulls use the realm's yard quota rather than the civilian
            // transport quota. Do not change sinking, combat or orphan handling.
            var roster=live?.paint;
            if(roster==null)return true;
            var a=BoatOwner.GetValue(__instance) as Actor;
            PaintState p;
            if(a==null||!roster.TryGetValue(a,out p)||p.Unit==null||p.Unit.Ship.Id!=a.getID()||
                (!p.Unit.Ship.NavalBerth&&!p.Unit.LandingRun)||a.getHomeBuilding()==null)return true;
            __result=false;return false;
        }
        struct SavedHull { public int Health,Max,Design; }
        static void BeforeHullStats(Actor __instance,out SavedHull __state)
        {
            __state=default(SavedHull);
            var sim=live;
            if(ReferenceEquals(sim,null)||__instance.asset==null||!__instance.asset.is_boat)return;
            var roster=sim.paint;PaintState state;
            if(roster==null||!roster.TryGetValue(__instance,out state)||state.Unit==null||state.Unit.Ship.Id!=__instance.getID())return;
            __state=new SavedHull{Health=__instance.getHealth(),Max=__instance.getMaxHealth(),Design=state.Unit.Plan.Hp*3};
        }
        static void AfterHullStats(Actor __instance,SavedHull __state)
        {
            if(__state.Design<=0||__state.Max<=0||__state.Health<=0||__instance.getHealth()<=0)return;
            ScaleHull(__instance,__state.Health,__state.Max,__state.Design);
        }
        static void ScaleHull(Actor a,int life,int max,int hp)
        {
            int value=Math.Max(1,(int)Math.Round((double)life*hp/max));
            ((BaseStats)Stats.GetValue(a))["health"]=hp;
            a.setHealth(Math.Min(hp,value),false);
        }
        static bool ShipAttack(Actor __instance)
        {
            // Vanilla boat archery ignores class, range and ammunition. Fleet.Step owns combat.
            return live==null||__instance.asset==null||!__instance.asset.is_boat&&!live.Driving(__instance);
        }
        static void InterceptWall(BaseSimObject __instance,ref float __0,AttackType __2,BaseSimObject __3,out Impact __state)
        {
            __state=default;
            if(live==null||__3==null||__0<=0||(__2!=AttackType.Weapon&&__2!=AttackType.Explosion))return;
            if(__instance is Actor unit&&__3 is Actor attacker&&attacker.kingdom!=null&&unit.kingdom!=null&&
                unit.is_profession_warrior&&attacker.is_profession_warrior&&unit.kingdom!=attacker.kingdom&&
                live.Hostile(attacker.kingdom.id,unit.kingdom.id))
                __state=live.BeforeImpact(unit,attacker.kingdom.id,attacker.getID(),Issued(attacker)>0?"枪击":"交锋");
            CoverFirst(__instance,ref __0,__2,__3);
            if(__instance is Actor crew&&__0>=1&&live.Driving(crew)){
                Entry side;
                bool pierce=__3 is Actor a&&a.kingdom!=null&&live.states.TryGetValue(a.kingdom.id,out side)&&
                    side.Army.Age>=8&&Soldier(a,side.K)&&FieldDoctrine.Branch(a.getID(),side.Army.Age)==Arm.Pike;
                __0-=live.AbsorbRig(crew,(int)__0,pierce);
            }
        }
        static void CoverFirst(BaseSimObject __instance,ref float __0,AttackType __2,BaseSimObject __3)
        {
            var sim=live;var map=sim.blocking;
            if(__3.kingdom==null||__instance.kingdom==null)return;
            var from=__3.current_tile;var to=__instance.current_tile;
            if(from==null||to==null)return;
            int dx=to.x-from.x,dy=to.y-from.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            if(__2==AttackType.Weapon&&__instance is Actor victim&&__3 is Actor attacker)
                __0=sim.ResolveArms(attacker,victim,__0,n<=2);
            if(n<2)return;
            for(int i=1;i<=n;i++)
            {
                Barrier b;var t=Tile(from.x+Mathf.RoundToInt(dx*i/(float)n),from.y+Mathf.RoundToInt(dy*i/(float)n));
                if(t==null)continue;
                // An unmanned wall is cover for either side, not a garrison.
                if(i<n&&HighWall(t.building)&&!sim.managedSites.Contains(Key(t))){
                    var stone=t.building;
                    int hp=stone.getHealth();
                    if(hp<=0)continue;
                    float absorbed=Math.Min(hp*6f,__0*.55f);
                    int remaining=hp-Math.Max(1,(int)Math.Ceiling(absorbed/6));
                    if(remaining<=0)BreakStone(stone);
                    else stone.setHealth(remaining,false);
                    __0-=absorbed;return;
                }
                if(map==null||!map.TryGetValue(t,out b)||b.Owner!=__instance.kingdom.id||!b.Enemies.Contains(__3.kingdom))continue;
                int part=b.Cell.Part;
                if(!b.Standing(t))continue;
                bool blast=__2==AttackType.Explosion;
                float caught=__0*Fort.Cover(b.Fort.Tier[part],blast,n<=2);
                b.Fort.Contact(sim.clock,b.Cell);
                b.Fort.Screened++;
                int before=b.Fort.Hp[part];
                if(blast)b.Fort.Assault(part,b.Cell.Gate,Math.Max(1,(int)(caught/4)));
                else b.Fort.Press(part,sim.clock,Math.Max(1,(int)(caught/20)));
                sim.WallImpact(b.Fort,b.Cell,before-b.Fort.Hp[part],false,__3.kingdom.id);
                __0-=caught;return;
            }
        }
        readonly Dictionary<long,long> previousCities=new Dictionary<long,long>();
        readonly Dictionary<long,int[]> schools=new Dictionary<long,int[]>();
        void InheritAndTransfer()
        {
            foreach(var e in states.Values)if(e.Error==null&&e.R!=null)
            {
                long school=e.R.SchoolId;
                if(school>=0)
                {
                    int[] levels;if(!schools.TryGetValue(school,out levels))schools[school]=levels=new int[6];
                    for(int j=0;j<6;j++)levels[j]=Math.Max(levels[j],e.R.Tech[j]);
                }
                foreach(var t in e.R.Towns)if(!previousCities.ContainsKey(t.City))previousCities[t.City]=e.R.Owner;
                foreach(var f in e.R.Forts)if(!previousCities.ContainsKey(f.City))previousCities[f.City]=e.R.Owner;
            }
            foreach(var e in current)if(e.Error==null)
            {
                var r=e.R;r.SchoolId=e.Culture;
                bool fresh=r.Tick==0&&r.Research<0&&Array.TrueForAll(r.Tech,l=>l==0);
                int[] levels;
                if(fresh&&e.Culture>=0)
                {
                    if(cultures.TryGetValue(e.Culture,out levels))r.Inherit(levels);
                    if(schools.TryGetValue(e.Culture,out levels))r.Inherit(levels);
                }
                foreach(var city in e.K.cities)
                {
                    long old;Entry source;
                    if(previousCities.TryGetValue(city.id,out old)&&old!=r.Owner&&states.TryGetValue(old,out source)&&source.Error==null)
                    {
                        if(fresh){
                            var office=source.R.DistrictLife(city.id)?.Office;
                            string cause=office==null?"无上期记录":("上期忠诚 "+(office.Native+office.Effect)+" · 治理 "+office.Effect+" · "+office.Reason);
                            var t=city.getTile();
                            bool partition=source.R.PartitionTick>=0&&source.R.Tick-source.R.PartitionTick<=2;
                            if(partition)r.PartitionTick=r.Tick;
                            string change=city.name+" 脱离 "+source.Name+"，归入 "+e.Name+" · "+
                                (partition?source.R.Succession+" · ":"")+cause;
                            Signal(e,change);Signal(source,change);r.Founding=change;
                            if(t!=null)diary.Add(clock,NewsKind.City,r.Owner,city.id,t.x,t.y,change);
                        }
                        r.TakeCity(source.R,city.id,fresh);
                    }
                    previousCities[city.id]=r.Owner;
                }
            }
        }
        readonly List<Actor> dying=new List<Actor>(),unassigned=new List<Actor>();
        static readonly System.Reflection.FieldInfo Stats=AccessTools.Field(typeof(BaseSimObject),"stats");
        int clearedBoats,clearedLand;
        HashSet<long> lastZero=new HashSet<long>(),nowZero=new HashSet<long>();
        void CollectBoats()
        {
            dying.Clear();unassigned.Clear();nowZero.Clear();residentLoad=0;
            foreach(var a in World.world.units.units_only_alive)
            {
                if(a==null||a.asset==null||a.current_tile==null||!a.isAlive())continue;
                int hp=a.getHealth();
                if(hp<=0)
                {
                    if(!a.is_invincible&&!a.isInsideSomething())
                    {
                        long id=a.getID();nowZero.Add(id);
                        if(AssaultRules.NeedsDeathCheck(hp,true,false,false,lastZero.Contains(id)?2:1))dying.Add(a);
                    }
                    continue;
                }
                if(!a.asset.is_boat){
                    if(a.kingdom!=null&&states.TryGetValue(a.kingdom.id,out var group)){
                        residentLoad++;
                        if(a.is_profession_warrior)group.Troops.Add(a);
                        if(a.city!=null){
                            if(!group.ByCity.TryGetValue(a.city.id,out var local))group.ByCity.Add(a.city.id,local=new List<Actor>());
                            local.Add(a);
                        }
                    }
                    continue;
                }
                if(a.kingdom!=null&&present.Contains(a.kingdom.id))actors[a.getID()]=a;
                else unassigned.Add(a);
            }
            var swap=lastZero;lastZero=nowZero;nowZero=swap;
            // Never invalidate the manager iterator or force a 1-HP unit to die.
            foreach(var a in dying)
            {
                if(!a.isAlive()||a.is_invincible||a.isInsideSomething()||a.getHealth()>0)continue;
                bool boat=a.asset.is_boat;
                a.checkDeath();
                if(!a.isAlive()){if(boat)clearedBoats++;else clearedLand++;}
            }
        }
        static readonly System.Reflection.FieldInfo ShipData=AccessTools.Field(typeof(Actor),"data");
        static void Fit(Actor a,Vessel v,Blueprint b,bool launched=false)
        {
            var data=(ActorData)ShipData.GetValue(a);
            if(launched||v.AwaitingName||string.IsNullOrEmpty(data.name)||data.name==v.PreviousName)
                data.name=string.IsNullOrEmpty(v.CallSign)?b.Hull.Type+" "+v.Number:v.CallSign;
            v.PreviousName=null;v.AwaitingName=false;v.CallSign=data.name;
            int hp=b.Hp*3,max=a.getMaxHealth();
            if(max!=hp&&max>0&&a.getHealth()>0)ScaleHull(a,a.getHealth(),max,hp);
        }
        bool ReportedSector(long nation,int x,int y)
        {
            Dictionary<long,int> scores;
            return claims.TryGetValue(Site.Key(x/Sector,y/Sector),out scores)&&scores.ContainsKey(nation);
        }
        void Patrol()
        {
            foreach(var a in fleet)
            {
                if(a.CloseAction||!a.War||a.Range==0||a.Ship.Retreat||a.Target!=0||a.Job==Duty.Transport)continue;
                if(a.Group!=null&&(a.Group.Mission!=null||a.Group.Rally||a.Group.Tracking||a.Group.Opponent!=0))continue;
                if(a.Group==null&&a.Move)continue;
                Contact nearest=null;int best=int.MaxValue;
                foreach(var b in fleet)
                {
                    if(b.Sea!=a.Sea||!InsideReach(a,b.X,b.Y)||!Hostile(a.Nation,b.Nation)||b.Job==Duty.Sub&&b.Ship.Cooldown==0)continue;
                    long area;
                    bool front=zones.TryGetValue(Site.Key(b.X/Sector,b.Y/Sector),out area)&&(area==a.Nation||area==-2);
                    int score=a.Distance(b)/(front?2:1)+(b.Invasion?-1800:b.Range==0?4000:0);
                    if(b.Group!=null)score-=Math.Min(12,b.Group.Strength)*120;
                    if(score<best){best=score;nearest=b;}
                }
                // Only a sector report outside sight; no long-range lock.
                if(nearest!=null)
                {
                    var t=Tile(nearest.X/8*8+4,nearest.Y/8*8+4);
                    if(t==null||!t.Type.ocean||!t.isSameIsland(actors[a.Ship.Id].current_tile))t=Tile(nearest.X,nearest.Y);
                    a.Sail(t.x,t.y,"巡航截击");
                }
                else if(a.Group==null)foreach(var p in admiral.Ports)if(a.Sea==p.Sea&&InsideReach(a,p.X,p.Y)&&Hostile(a.Nation,p.Nation))
                {a.Sail(p.X,p.Y,"巡航截击");break;}
            }
        }
        readonly List<int[]> coastalFire=new List<int[]>();
        readonly HashSet<int> batteries=new HashSet<int>();
        static bool Shore(int x,int y)
        {
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){var t=Tile(x+dx,y+dy);if(t!=null&&t.Type.ocean)return true;}
            return false;
        }
        void ShoreGuns()
        {
            coastalFire.Clear();batteries.Clear();
            foreach(var e in current)if(e.Error==null&&e.R.Tech[4]>=7)
            foreach(var f in e.R.Forts)
            {
                if(f.Cells==null||f.Earthwork)continue;
                int fired=0,last=-20;
                for(int i=0;i<f.Cells.Length;i++)
                {
                    var c=f.Cells[i];int tier=f.Tier[c.Part];
                    if(tier<7||c.Gate||!f.Intact(i)||i-last<12||!Shore(c.X,c.Y))continue;
                    batteries.Add(f.Route[i]);last=i;
                    if(!e.War||fired>=2||(clock+f.City)%4!=0)continue;
                    int range=12+(tier-7)*3,best=range*range;Contact victim=null;
                    foreach(var b in fleet)
                    {
                        int d=(b.X-c.X)*(b.X-c.X)+(b.Y-c.Y)*(b.Y-c.Y);
                        if(d<=best&&Hostile(e.R.Owner,b.Nation)&&!(b.Job==Duty.Sub&&b.Ship.Cooldown==0)&&OnCoast(b,c))
                        {best=d;victim=b;}
                    }
                    if(victim==null)continue;
                    SoundAt(c.X,c.Y,Cue.Gun);
                    fired++;coastalFire.Add(new[]{c.X,c.Y,victim.X,victim.Y});
                    int damage=Fleet.Damage(victim.Plan,14+(tier-7)*5,3);rounds++;hits++;
                    victim.Pending+=damage;
                    Incident(e.R.Owner,victim,null,damage,"岸防炮");
                }
            }
            ReturnFire();
        }
    }
}
