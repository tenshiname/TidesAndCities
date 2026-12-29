using System;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void StockCities(Entry e,int food,int population){
            var r=e.R;
            if(r.Tick%10==0)r.Depots.RemoveAll(d=>CouncilCity(e,d.City)==null);
            foreach(var town in e.K.cities){
                var stock=r.Store(town.id);
                if(stock==null){
                    stock=new Depot{City=town.id,Food=town.hasAnyFood()?12:0,Ammo=20,Kits=4};
                    r.Depots.Add(stock);
                }
                if((r.Tick+town.id)%10!=0)continue;
                var shop=r.Shops.Find(b=>b.City==town.id);
                var local=r.DistrictLife(town.id);
                if(local!=null&&town.hasAnyFood()&&!town.isInDanger())
                    stock.Food=Math.Min(Depot.FoodMax,stock.Food+local.Level(TownLife.Farm)/3+(local.Plan.Tier(CivicPlan.Granary)+2)/3);
                stock.Produce(town.hasAnyFood(),food>=population,town.isInDanger(),town.getPopulationPeople(),
                    FieldDoctrine.Age(r.Tech),shop);
            }
        }
        static bool Provisioned(Realm r,long city){
            var d=r.Store(city);return d!=null&&d.Food>=2&&d.Ammo>=2;
        }
        // The route is a sampled corridor, not a second pathfinder. Do not
        // count the enemy garrison at the front itself as a cut supply line.
        bool CutRoad(Entry e,WorldTile start,WorldTile end,int distance){
            for(int i=8;i<distance-10;i+=7){
                var t=Tile(start.x+(end.x-start.x)*i/distance,start.y+(end.y-start.y)*i/distance);
                if(!Land(t)||!t.isSameIsland(start))continue;
                int foes=Around(e,t,6,true);
                if(foes>=2&&foes>Around(e,t,6,false))return true;
            }
            return false;
        }
        void FeedColumns(){
            foreach(var e in current)if(e.Error==null){
                var r=e.R;var p=r.Council;var train=r.Train;
                if(p.Aim!=WarAim.March||train.Source!=p.Base||train.Target!=p.Target){
                    if(train.Source>=0){
                        if(train.Path==SupplyPath.Open||train.Path==SupplyPath.Long)train.Return(r.Store(train.Source));
                        r.Train=train=new SupplyTrain();
                    }
                    if(p.Aim!=WarAim.March)continue;
                    train.Source=p.Base;train.Target=p.Target;
                }
                if(e.CouncilTick!=r.Tick&&train.Need>0)continue;
                var origin=CouncilCity(e,p.Base)?.getTile();
                WorldTile end=origin;int count=0,far=0;
                foreach(long id in p.Column){
                    var a=World.world.units.get(id);
                    if(!Soldier(a,e.K)||origin==null||!a.current_tile.isSameIsland(origin))continue;
                    count++;int d=D(origin,a.current_tile);
                    if(d>far){far=d;end=a.current_tile;}
                }
                int distance=(int)Math.Sqrt(far);
                bool cut=p.Advancing&&distance>18&&CutRoad(e,origin,end,distance);
                var path=SupplyTrain.Route(origin!=null,false,false,true,cut,distance);
                var old=train.Path;
                int roads=r.DistrictLife(p.Base)?.Level(TownLife.Road)??0;
                train.Pulse(r.Store(p.Base),path,distance,count,r.Tech[3]+roads/3,p.Advancing);
                if(old!=train.Path&&(cut||old==SupplyPath.Raided))
                    Signal(e,cut?"陆路补给遭截断":"陆路补给恢复");
            }
        }
        void FeedLanding(Entry e,Landing op){
            var r=e.R;var cargo=op.Cargo;
            if(op.Stage==BeachStage.Return||cargo.Need>0&&(r.Tick-op.Start)%5!=0)return;
            var pier=Point(op.Quay);var beach=Point(op.SeaGate);
            var source=Point(op.Shore)?.zone_city;
            if(cargo.Source<0&&source!=null){cargo.Source=source.id;cargo.Target=op.Target;}
            var port=e.Ports.Find(b=>b.city!=null&&b.city.id==cargo.Source&&(op.OriginPort<=0||b.getID()==op.OriginPort));
            bool ok=port!=null&&pier!=null&&beach!=null&&pier.Type.ocean&&beach.Type.ocean&&pier.isSameIsland(beach);
            int distance=ok?(int)Math.Sqrt(D(pier,beach)):0;
            int guards=0,raiders=0;
            bool loading=op.Stage==BeachStage.Muster;
            if(ok&&!loading){
                int sea=SeaAt(pier);
                foreach(var v in fleet){
                    if(v.Sea!=sea||v.Job==Duty.Transport||v.Range<=0||v.Life<=35||v.Ship.Retreat||v.Ship.Ammo<=0)continue;
                    var t=Tile(v.X,v.Y);
                    if(t==null)continue;
                    // Count each vessel only once in a 12-tile shipping lane.
                    int dx=beach.x-pier.x,dy=beach.y-pier.y;
                    double u=Math.Min(1,Math.Max(0,((t.x-pier.x)*dx+(t.y-pier.y)*dy)/(double)Math.Max(1,D(pier,beach))));
                    double x=t.x-pier.x-u*dx,y=t.y-pier.y-u*dy;
                    if(x*x+y*y>144)continue;
                    if(v.Nation==r.Owner)guards++;
                    else if(Hostile(r.Owner,v.Nation))raiders++;
                }
            }
            var route=SupplyTrain.Route(ok,true,port!=null&&admiral.Closed(port.getID()),
                loading||guards>0,raiders>guards,distance);
            cargo.Pulse(r.Store(cargo.Source),route,distance,op.Soldiers.Count,r.Tech[3],!loading);
            if(cargo.Starved()&&op.Stage==BeachStage.Crossing){
                op.Change(BeachStage.Return,r.Tick);Bulletin(e,op,"航线断粮 · 远征返航");
            }
        }
        static SupplyTrain Carried(Entry e,Actor a){
            var r=e.R;long id=a.getID();
            if(r.Expedition!=null&&r.Expedition.Soldiers.Contains(id))return r.Expedition.Cargo;
            return r.Council.Aim==WarAim.March&&r.Council.Column.Contains(id)?r.Train:null;
        }
        static bool DrawRounds(Entry e,Actor a,int cost){
            var train=Carried(e,a);
            if(train!=null)return train.SpendAmmo(cost);
            // Local defenders draw from their own city's stores, not a remote front.
            var city=a.current_tile.zone_city;
            if(city==null||!e.K.cities.Contains(city))city=a.city;
            if(city==null||city.getTile()==null||!city.getTile().isSameIsland(a.current_tile))return false;
            var depot=e.R.Store(city.id);
            return depot!=null&&depot.SpendAmmo(cost);
        }
    }
}
