using System;
using life.taxi;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        // Use free transports only. Troops walk to an actual beach, embark and sail.
        bool HoldsShore(Entry e,WorldTile t){
            foreach(var city in e.K.cities)if(city.getTile()!=null&&t.isSameIsland(city.getTile()))return true;
            return false;
        }
        // A return convoy may retrieve stranded troops beyond today's frontier.
        // This exception never supplies a target for new attacks or diplomacy.
        bool RescueSite(Entry e,Actor a,WorldTile sea,out WorldTile shore,out WorldTile water){
            shore=water=null;
            var start=a.current_tile;
            for(int r=0;r<=46;r++)for(int u=-r;u<=r;u++)for(int side=0;side<4;side++){
                var t=Tile(start.x+(side<2?u:side==2?-r:r),start.y+(side<2?side==0?-r:r:u));
                if(!Land(t)||t.hasBuilding()||!start.isSameIsland(t)||Occupied(t))continue;
                if(t.zone_city!=null&&previousCities.TryGetValue(t.zone_city.id,out long lord)&&Hostile(e.K.id,lord))continue;
                for(int j=0;j<4;j++){
                    var q=Tile(t.x+(j==0?-1:j==1?1:0),t.y+(j==2?-1:j==3?1:0));
                    if(q==null||!q.Type.ocean||!q.isSameIsland(sea))continue;
                    shore=t;water=q;return true;
                }
            }
            return false;
        }
        bool Recall(Entry e,City danger,Landing old,bool rescue=false){
            var capital=danger?.getTile();if(capital==null)return false;
            var r=e.R;int now=r.Tick;
            if(old!=null&&(old.Stage==BeachStage.Return||old.Pickup))return true;
            if(old!=null&&(old.Stage==BeachStage.Crossing||old.Stage==BeachStage.Muster)){
                if(old.Stage==BeachStage.Muster&&Tracked(old.Transport)?.Passengers!=true){
                    FinishInvasion(e,old,"本土告急 · 解散集结");return true;
                }
                old.Change(BeachStage.Return,now);Bulletin(e,old,"本土告急 · 立即返航");return true;
            }
            int local=0,abroad=0;
            foreach(var a in e.Troops)if(Soldier(a,e.K)){
                if(a.current_tile.isSameIsland(capital)||rescue&&HoldsShore(e,a.current_tile))local++;else abroad++;
            }
            if(abroad<2||!rescue&&local>abroad*2&&local>=24&&old==null)return false;
            // Prefer a real troopship. A healthy naval hull built on the
            // native transport chassis can stand down its guns for a relief run.
            for(int levy=0;levy<2;levy++)foreach(var c in fleet){
                if(c.Nation!=r.Owner||(c.Job==Duty.Transport)!=(levy==0)||c.Passengers||c.Life<(levy==0?35:65)||c.Ship.Retreat||
                    !actors.TryGetValue(c.Ship.Id,out var ship)||!Live(ship)||!ship.asset.id.StartsWith("boat_transport"))continue;
                var boat=ship.getSimpleComponent<Boat>();
                if(boat==null||Booking.GetValue(boat)!=null)continue;
                WorldTile landing=null,pier=null;
                int distance=int.MaxValue;
                foreach(var port in e.Ports){
                    if(port.city==null||admiral.Closed(port.getID())||!port.city.getTile().isSameIsland(capital))continue;
                    int cost=D(port.current_tile,capital);
                    if(cost>=distance||!FindBeach(port.city,port.current_tile,ship.current_tile,10,true,false,out var site,out var q,out _))continue;
                    distance=cost;landing=site;pier=q;
                }
                if(landing==null)continue;
                var shore=old==null?null:Point(old.Beach);var pickup=old==null?null:Point(old.SeaGate);
                bool usable=Land(shore)&&!shore.hasBuilding()&&!shore.isSameIsland(capital)&&pickup!=null&&
                            pickup.Type.ocean&&pickup.isSameIsland(ship.current_tile)&&InsideReach(c,pickup.x,pickup.y);
                if(!usable){
                    shore=pickup=null;int attempts=0;
                    foreach(var a in e.Troops){
                        if(!Soldier(a,e.K)||a.current_tile.isSameIsland(capital)||HoldsShore(e,a.current_tile)||Assigned(e,a))continue;
                        if(++attempts>5)break;
                        if(!RescueSite(e,a,ship.current_tile,out var ground,out var water))continue;
                        shore=ground;pickup=water;break;
                    }
                }
                if(shore==null)continue;
                var lift=new Landing{Transport=c.Ship.Id,OriginPort=c.Ship.Home,Shore=Key(landing),Quay=Key(pier),
                    Beach=Key(shore),SeaGate=Key(pickup),Start=now,Changed=now,Stage=BeachStage.Crossing,
                    Enemy=old?.Enemy??-1,Target=old?.Target??-1,Pickup=true};
                foreach(var soldier in e.Troops){
                    if(!Soldier(soldier,e.K)||Assigned(e,soldier)||TaxiManager.getRequestForActor(soldier)!=null||
                        !soldier.current_tile.isSameIsland(shore)||D(shore,soldier.current_tile)>10000)continue;
                    lift.Soldiers.Add(soldier.getID());if(lift.Soldiers.Count==12)break;
                }
                if(lift.Soldiers.Count<2)continue;
                r.Expedition=lift;c.LandingRun=true;Signal(e,"征调运输舰 · 接回 "+lift.Soldiers.Count+" 人");
                return true;
            }
            return false;
        }
        void Evacuate(Entry e,Landing op,Contact c,Actor ship,Boat boat,int aboard){
            int now=e.R.Tick;
            var ground=Point(op.Beach);var water=Point(op.SeaGate);
            if(aboard==0&&(now-op.Start>Math.Max(160,Span/2)||!Land(ground)||ground.hasBuilding()||water==null||!water.Type.ocean||
                    !water.isSameIsland(ship.current_tile)||c.Life<25)){
                FinishInvasion(e,op,"接应受阻 · 改派航线");return;
            }
            int distance=water==null?0:D(ship.current_tile,water);
            c.Ship.Task="接应海外部队";
            if(aboard==0&&distance>4&&(!ship.is_moving||now%10==0))ship.goTo(water);
            readyToBoard.Clear();int waiting=0;
            if(aboard==0)foreach(long id in op.Soldiers){
                var a=World.world.units.get(id);
                if(!Soldier(a,e.K)||TaxiManager.getRequestForActor(a)!=null||!a.current_tile.isSameIsland(ground))continue;
                waiting++;
                if(D(a.current_tile,ground)>6){if(!a.is_moving||now%6==0)a.goTo(ground);}
                else if(distance<=4&&D(ship.current_tile,a.current_tile)<=12)readyToBoard.Add(a);
            }
            // Native ferries can beat us to a beach. Do not order a soldier
            // already back home to walk overseas or keep sailing to an empty quay.
            if(aboard==0&&waiting==0&&now-op.Start>6){
                ship.stopMovement();FinishInvasion(e,op,"接应地点已无人等待");return;
            }
            if(aboard==0&&readyToBoard.Count<Math.Min(waiting,5)&&
                (now-op.Start<18||readyToBoard.Count==0))return;
            ship.stopMovement();
            foreach(var a in readyToBoard)Board(a,boat);
            RecordManifest(boat,op);shoreIndexTick=-1;
            if(op.Soldiers.Count==0){FinishInvasion(e,op,"撤离中止 · 运输舰未载兵");return;}
            op.Pickup=false;op.Change(BeachStage.Return,now);
            Signal(e,"回援部队登船 · "+op.Soldiers.Count+" 人");
        }
    }
}