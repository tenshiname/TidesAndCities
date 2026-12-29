using System;
using life.taxi;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        // Use free transports only. Troops walk to an actual beach, embark and sail.
        bool Recall(Entry e,City danger,Landing old){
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
                if(a.current_tile.isSameIsland(capital))local++;else abroad++;
            }
            if(abroad<2||local>abroad*2&&local>=24&&old==null)return false;
            foreach(var c in fleet){
                if(c.Nation!=r.Owner||c.Job!=Duty.Transport||c.Passengers||c.Life<35||c.Ship.Retreat||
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
                        if(!Soldier(a,e.K)||a.current_tile.isSameIsland(capital)||a.current_tile.zone_city==null)continue;
                        if(++attempts>5)break;
                        if(!FindBeach(a.current_tile.zone_city,a.current_tile,ship.current_tile,24,true,false,out var ground,out var water,out _)||
                            !InsideReach(c,water.x,water.y))continue;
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
                r.Expedition=lift;Signal(e,"征调运输舰 · 接回 "+lift.Soldiers.Count+" 人");
                return true;
            }
            return false;
        }
        void Evacuate(Entry e,Landing op,Contact c,Actor ship,Boat boat,int aboard){
            int now=e.R.Tick;
            var ground=Point(op.Beach);var water=Point(op.SeaGate);
            if(aboard==0&&(now-op.Start>160||!Land(ground)||ground.hasBuilding()||water==null||!water.Type.ocean||
                    !water.isSameIsland(ship.current_tile)||c.Life<25)){
                FinishInvasion(e,op,"接应受阻 · 改派航线");return;
            }
            int distance=water==null?0:D(ship.current_tile,water);
            c.Ship.Task="接应海外部队";
            if(aboard==0&&distance>4&&(!ship.is_moving||now%10==0))ship.goTo(water);
            readyToBoard.Clear();
            if(aboard==0)foreach(long id in op.Soldiers){
                var a=World.world.units.get(id);
                if(!Soldier(a,e.K)||TaxiManager.getRequestForActor(a)!=null)continue;
                if(D(a.current_tile,ground)>6){if(!a.is_moving||now%6==0)a.goTo(ground);}
                else if(distance<=4&&D(ship.current_tile,a.current_tile)<=12)readyToBoard.Add(a);
            }
            if(aboard==0&&readyToBoard.Count<Math.Min(op.Soldiers.Count,5)&&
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