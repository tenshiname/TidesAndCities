using System;
using System.Collections.Generic;
using HarmonyLib;
using life.taxi;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly Action<Actor,Boat> Board=(Action<Actor,Boat>)Delegate.CreateDelegate(typeof(Action<Actor,Boat>),AccessTools.Method(typeof(Actor),"embarkInto"));
        static readonly Action<Boat,WorldTile,bool> LandParty=(Action<Boat,WorldTile,bool>)Delegate.CreateDelegate(typeof(Action<Boat,WorldTile,bool>),AccessTools.Method(typeof(Boat),"unloadPassengers"));
        static readonly System.Reflection.FieldInfo Booking=AccessTools.Field(typeof(Boat),"taxi_request");
        static WorldTile Point(int k){return Tile(k>>16,k&65535);}
        static int Key(WorldTile t){return Site.Key(t.x,t.y);}
        static bool Soldier(Actor a,Kingdom k)
        {
            return Live(a)&&a.kingdom==k&&a.is_profession_warrior&&!a.is_profession_king&&!a.is_profession_leader&&
                !a.asset.is_boat&&!a.asset.flying&&a.isAdult()&&!a.is_unconscious&&!a.isInsideSomething();
        }
        bool Occupied(WorldTile t)
        {
            Barrier b;
            return blocking!=null&&blocking.TryGetValue(t,out b)&&b.Standing(t);
        }
        int SiteCost(WorldTile land,WorldTile water,WorldTile from,WorldTile heart,bool same)
        {
            Barrier b;
            int wall=blocking!=null&&blocking.TryGetValue(land,out b)&&b.Standing(land)?b.Fort.Hp[b.Cell.Part]:0;
            return Landing.BeachValue(D(from,water),D(land,heart),wall,batteries.Contains(Key(land)),same);
        }
        // A beach consists of adjacent walkable ground and navigable water. Never
        // disembark on a roof, through an intact wall or across an unrelated lake.
        bool FindBeach(City town,WorldTile start,WorldTile sea,int radius,bool home,bool same,out WorldTile land,out WorldTile water,out int cost)
        {
            land=water=null;cost=int.MaxValue;
            var heart=town.getTile();if(heart==null)return false;
            for(int x=start.x-radius;x<=start.x+radius;x++)
            for(int y=start.y-radius;y<=start.y+radius;y++)
            {
                var p=Tile(x,y);
                if(!Land(p)||p.zone_city!=town||p.hasBuilding()&&(home||!Stone(p.building)||!Occupied(p))||!p.isSameIsland(heart))continue;
                for(int k=0;k<4;k++)
                {
                    var q=Tile(x+(k==0?1:k==1?-1:0),y+(k==2?1:k==3?-1:0));
                    if(q==null||!q.Type.ocean||!q.isSameIsland(sea))continue;
                    int score=home?D(p,start):SiteCost(p,q,sea,heart,same);
                    if(score>=cost)continue;
                    land=p;water=q;cost=score;
                }
            }
            return land!=null;
        }
        void Bulletin(Entry e,Landing op,string message)
        {
            string row=(1+clock/60)+"年  "+e.Name+" · "+message;
            e.R.Note=message;Remember(liveEvents,row,32);
            var c=Tracked(op.Transport);if(c!=null)Remember(c.Ship.Log,row,7);
            var w=Conflict(e.R.Owner,op.Enemy);
            if(w==null)return;
            var j=ReadLog(w);j.Last=clock;Remember(j.Rows,row,24);changedWars.Add(w);
        }
        void OrganizeLandings()
        {
            foreach(var e in current)if(e.Error==null)
            {
                var r=e.R;
                if(r.Expedition==null&&e.Ports.Count>0&&e.Troops.Count>1&&e.K.capital!=null&&
                    (r.Tick+r.Owner)%37==0&&(!e.War||r.Council.Aim==WarAim.Standby||r.Council.Aim==WarAim.Regroup))
                    Recall(e,e.K.capital,null,true);
                CountScreen(e,r.Expedition==null?null:Tracked(r.Expedition.Transport));
                if(r.Expedition!=null&&r.Expedition.Stage!=BeachStage.Assault)
                {
                    var hull=Tracked(r.Expedition.Transport);
                    if(hull!=null&&hull.Nation==r.Owner)hull.LandingRun=true;
                }
            }
        }
        Landing PlanInvasion(Entry e,int best)
        {
            var r=e.R;Landing choice=null;
            foreach(var c in fleet)
            {
                if(c.Nation!=r.Owner||c.Job!=Duty.Transport||c.Passengers||c.Life<75||c.Ship.Retreat)continue;
                var ship=actors[c.Ship.Id];
                if(!ship.asset.id.StartsWith("boat_transport"))continue;
                var boat=ship.getSimpleComponent<Boat>();
                if(boat==null||Booking.GetValue(boat)!=null)continue;
                Building port;
                if(!harbours.TryGetValue(c.Ship.Home,out port)||port.city==null||admiral.Closed(c.Ship.Home))continue;
                if(!Provisioned(r,port.city.id))continue;
                if(!fleet.Exists(z=>z.Nation==r.Owner&&z.Sea==c.Sea&&z.Job!=Duty.Transport&&z.Range>0&&z.Ship.Ammo>0&&z.Life>45&&!z.Ship.Retreat))continue;
                WorldTile home,pier;int score;
                if(!FindBeach(port.city,port.current_tile,ship.current_tile,10,true,false,out home,out pier,out score))continue;
                var candidates=new List<Actor>();
                foreach(var a in e.Troops)
                    if(Soldier(a,e.K)&&!dispatched.Contains(a.getID())&&a.current_tile.isSameIsland(home)&&D(a.current_tile,home)<=6400&&TaxiManager.getRequestForActor(a)==null)candidates.Add(a);
                int size=Landing.Strength(candidates.Count,r.Tech[5]);if(size<2)continue;
                candidates.Sort((a,b)=>D(a.current_tile,home).CompareTo(D(b.current_tile,home)));
                var op=new Landing{Transport=c.Ship.Id,OriginPort=c.Ship.Home,Shore=Key(home),Quay=Key(pier),Start=r.Tick,Changed=r.Tick};
                bool accepted=false;
                foreach(var foe in current)if(foe.Error==null&&Hostile(r.Owner,foe.K.id))
                foreach(var town in foe.K.cities)
                {
                    var center=town.getTile();if(center==null)continue;
                    bool same=center.isSameIsland(home);
                    if(same&&D(home,center)<24*24)continue;
                    if(!same){
                        bool baseOnShore=false;
                        foreach(var outpost in e.K.cities)if(outpost.getTile()?.isSameIsland(center)==true){baseOnShore=true;break;}
                        if(!Landing.CanLand(size,town.countWarriors(),e.Army.Age-foe.Army.Age,baseOnShore))continue;
                    }
                    WorldTile beach,water;
                    if(!FindBeach(town,center,pier,24,false,same,out beach,out water,out score)||!InsideReach(c,water.x,water.y))continue;
                    if(r.Council.Avoid==town.id&&r.Tick<r.Council.AvoidUntil)continue;
                    int value=Prize(e,foe,town,0)+size*2-score/2+
                        r.Store(port.city.id).Readiness((int)Math.Sqrt(D(pier,water)),105);
                    if(value<=best)continue;
                    best=value;accepted=true;op.Enemy=foe.K.id;op.Target=town.id;op.Beach=Key(beach);op.SeaGate=Key(water);
                }
                if(!accepted)continue;
                for(int i=0;i<size;i++)op.Soldiers.Add(candidates[i].getID());
                choice=op;
            }
            return choice;
        }
        void FinishInvasion(Entry e,Landing op,string message)
        {
            Bulletin(e,op,message);
            int delay=op.Release(e.R.Store(op.Cargo.Source));
            e.R.Expedition=null;e.R.NextExpedition=e.R.Tick+delay;e.R.Council.Next=0;
            if(e.R.Council.Aim==WarAim.Beachhead)Signal(e,message);
        }
        void DirectLandings()
        {
            foreach(var e in current)if(e.Error==null&&e.R.Expedition!=null)
                SailArmy(e,e.R.Expedition);
        }
        static void RecordManifest(Boat boat,Landing op)
        {
            op.Soldiers.Clear();
            foreach(var unit in boat.getPassengers())op.Soldiers.Add(unit.getID());
        }
        readonly List<Actor> readyToBoard=new List<Actor>();
        void SailArmy(Entry e,Landing op)
        {
            var r=e.R;int tick=r.Tick;
            Entry enemy;City target=null;
            if(states.TryGetValue(op.Enemy,out enemy)&&Hostile(r.Owner,op.Enemy))target=enemy.K.cities.Find(z=>z.id==op.Target);
            if(target!=null&&!op.Pickup)FeedLanding(e,op);
            if(op.Stage==BeachStage.Assault)
            {
                if(target==null){FinishInvasion(e,op,e.K.cities.Exists(z=>z.id==op.Target)?"登陆城镇易主":"远征结束");return;}
                AdvanceParty(e,op,target);return;
            }
            var c=Tracked(op.Transport);Actor ship;
            if(c==null||c.Nation!=r.Owner||!actors.TryGetValue(op.Transport,out ship)||!Live(ship))
            {FinishInvasion(e,op,"运输舰失联");return;}
            var boat=ship.getSimpleComponent<Boat>();
            if(boat==null){FinishInvasion(e,op,"失去运力");return;}
            int aboard=0;
            if(boat.getPassengers()!=null)foreach(var unit in boat.getPassengers())
            {
                if(!op.Soldiers.Contains(unit.getID())){FinishInvasion(e,op,"运输舰交还原版航线");return;}
                aboard++;
            }
            if(Booking.GetValue(boat)!=null&&aboard==0){
                FinishInvasion(e,op,op.Stage==BeachStage.Muster?"运输舰另有任务 · 解除军需预留":"运输舰执行其他任务");return;
            }
            if(op.Pickup){Evacuate(e,op,c,ship,boat,aboard);return;}
            var home=Point(op.Shore);var pier=Point(op.Quay);
            var land=Point(op.Beach);var water=Point(op.SeaGate);
            if(op.Stage==BeachStage.Muster&&aboard==0&&target==null){FinishInvasion(e,op,"目标失效 · 解除军需预留");return;}
            if(op.Stage!=BeachStage.Return&&(target==null||c.Life<36||land==null||water==null||
                !Land(land)||land.zone_city!=target||land.hasBuilding()&&!Stone(land.building)||!water.Type.ocean||!water.isSameIsland(ship.current_tile)))
                op.Change(BeachStage.Return,tick);
            if(op.Stage==BeachStage.Muster)
            {
                if(!Land(home)||pier==null||!pier.Type.ocean||admiral.Closed(c.Ship.Home)||tick-op.Start>100)
                {
                    if(aboard==0)FinishInvasion(e,op,"集结取消 · 解除军需预留");
                    else op.Change(BeachStage.Return,tick);
                    return;
                }
                c.Ship.Task="等待登船 "+aboard+"/"+op.Soldiers.Count;
                if(D(ship.current_tile,pier)>4)ship.goTo(pier);
                else if(ship.is_moving)ship.stopMovement();
                readyToBoard.Clear();
                foreach(long id in op.Soldiers)
                {
                    var soldier=World.world.units.get(id);
                    if(!Soldier(soldier,e.K)||TaxiManager.getRequestForActor(soldier)!=null)continue;
                    if(D(soldier.current_tile,home)>6){if(!soldier.is_moving||tick%4==0)soldier.goTo(home);continue;}
                    if(D(soldier.current_tile,ship.current_tile)>12)continue;
                    readyToBoard.Add(soldier);
                }
                // Embark together: an idle transport may resume its civilian route
                // and unload a partial party before the other soldiers arrive.
                if(!op.Depart(aboard+readyToBoard.Count,tick))return;
                CountScreen(e,c);
                if(!op.Cargo.Ready()){c.Ship.Task="等待粮弹";return;}
                if(!Strategy.Launch(r.Council.Escorts,r.Council.Hostiles)){
                    c.Ship.Task="等待护航";
                    if(tick-op.Start>=44){
                        if(aboard==0)FinishInvasion(e,op,"护航不足 · 取消出航");
                        else op.Change(BeachStage.Return,tick);
                    }
                    return;
                }
                foreach(var soldier in readyToBoard)
                {
                    Board(soldier,boat);shoreIndexTick=-1;
                    if(soldier.isInsideSomething())aboard++;
                }
                if(op.Depart(aboard,tick))
                {
                    RecordManifest(boat,op);
                    op.Change(BeachStage.Crossing,tick);
                    c.Ship.Task=op.Label+" · "+op.Soldiers.Count+" 人";
                    Bulletin(e,op,"远征出港 · "+aboard+" 人");
                    ship.goTo(water);
                }
                return;
            }
            if(aboard==0){
                if(op.Stage==BeachStage.Return&&op.Landed==0&&D(ship.current_tile,pier)<=49)
                    op.Cargo.Return(r.Store(op.Cargo.Source));
                FinishInvasion(e,op,"运输任务结束");return;
            }
            if(c.Pending>=c.Life)return;
            bool back=op.Stage==BeachStage.Return;
            var goal=back?pier:water;
            if(back&&(!Land(home)||home.hasBuilding()||home.zone_city==null||!e.K.cities.Contains(home.zone_city)||
                goal==null||!goal.Type.ocean||!goal.isSameIsland(ship.current_tile)||tick-op.Changed>65))
            {
                bool found=false;
                foreach(var p in e.Ports){
                    int cost;
                    if(!FindBeach(p.city,p.current_tile,ship.current_tile,12,true,false,out home,out goal,out cost))continue;
                    op.Shore=Key(home);op.Quay=Key(goal);op.Changed=tick;found=true;break;
                }
                if(!found){FinishInvasion(e,op,"母港失守 · 交还原版航线");return;}
            }
            int distance=D(ship.current_tile,goal);
            c.Ship.Task=op.Label+" · "+aboard+" 人";
            if(distance>4)
            {
                if(op.Stranded(distance,tick)){
                    if(back)FinishInvasion(e,op,"返航受阻 · 交还原版航线");
                    else op.Change(BeachStage.Return,tick);
                    return;
                }
                if(!ship.is_moving||tick%3==0)ship.goTo(goal);
                return;
            }
            if(!back&&Littoral.Denied(c,op.Enemy,fleet)){
                ship.stopMovement();
                c.Ship.Task="滩头遭拦截 · 等待护航";
                if(++op.BlockedRounds==1){denials++;Bulletin(e,op,"敌舰封锁滩头 · 暂缓登陆");}
                if(op.BlockedRounds>=8){
                    Bulletin(e,op,"敌舰拦截成功 · 登陆撤回");
                    op.Change(BeachStage.Return,tick);
                }
                return;
            }
            op.BlockedRounds=0;
            if(!back&&(Occupied(land)||land.hasBuilding()))
            {
                c.Ship.Task="等待舰炮开辟缺口";
                if(op.Stranded(0,tick))op.Change(BeachStage.Return,tick);
                return;
            }
            ship.stopMovement();
            RecordManifest(boat,op);
            LandParty(boat,back?home:land,false);shoreIndexTick=-1;
            if(back){op.Cargo.Return(r.Store(home.zone_city.id));FinishInvasion(e,op,"远征撤回 · "+aboard+" 人");return;}
            op.Soldiers.RemoveAll(id=>{var a=World.world.units.get(id);return !Live(a)||a.isInsideSomething()||D(a.current_tile,land)>16;});
            op.Landed=op.Soldiers.Count;op.Change(BeachStage.Assault,tick);
            Bulletin(e,op,"登陆 "+target.name+" · "+op.Landed+" 人");
        }
    }
}
