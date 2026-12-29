using System;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static int Vacancies(City city){
            int cap=city.getPopulationMaximum();
            if(WorldLawLibrary.world_law_civ_limit_population_100.isEnabled())cap=Math.Min(cap,100);
            return Math.Max(0,Math.Min(cap-city.getPopulationPeople(),city.status.housing_free));
        }
        static WorldTile ArrivalGate(City city){
            var center=city?.getTile();
            if(center==null)return null;
            for(int r=0;r<=7;r++)for(int x=-r;x<=r;x++)for(int y=-r;y<=r;y++){
                if(Math.Max(Math.Abs(x),Math.Abs(y))!=r)continue;
                var p=Tile(center.x+x,center.y+y);
                if(Land(p)&&!p.hasBuilding()&&p.zone_city==city&&center.isSameIsland(p))return p;
            }
            return null;
        }
        static bool CanTravel(Actor person,City city,Entry e,TradeNode a){
            return city!=null&&ResidentReady(person,city,e,a.Town,a.Shop)&&
                !person.is_profession_king&&!person.is_profession_leader&&!a.Town.Residents.Busy(person.getID());
        }
        void Depart(TradeNode a){
            var m=a.Town.Migration;var why=m.Pressure(a);
            if(m.Trip!=null||m.Rest>0||a.Incoming>0||why==Motive.Stable)return;
            var b=Movement.Choose(a,tradeNodes.Values,why,Connection);
            m.Rest=2; // throttle retries, including cities isolated by water
            if(b==null)return;
            var gate=ArrivalGate(CouncilCity(states[b.Realm.Owner],b.Town.City));
            if(gate==null)return;
            var e=states[a.Realm.Owner];var city=CouncilCity(e,a.Town.City);
            Actor chosen=null;int best=int.MaxValue;
            foreach(var person in e.Local(city.id)){
                if(!Free(person,city)||!CanTravel(person,city,e,a)||person.current_tile.zone_city!=city||
                    a.Town.Residents.NeedsBreak(person.getID(),a.Realm.Tick)||!person.current_tile.isSameIsland(gate))continue;
                if(why==Motive.Poverty&&LivingBand(person)!=Census.Poor)continue;
                int d=D(person.current_tile,gate);
                if(d<best){chosen=person;best=d;}
            }
            if(chosen==null)return;
            m.Start(chosen.getID(),b,why);
            chosen.goTo(gate);
        }
        void Travel(TradeNode a){
            var m=a.Town.Migration;var j=m.Trip;
            if(j==null||!m.Advance())return;
            if(!tradeNodes.TryGetValue(j.Target,out var b)||b.Realm.Owner!=j.Owner||
                !Movement.Eligible(a,b,j.Reason)||Connection(a,b)!=TradePath.Road){
                m.Stop("目的地不再安全或缺少床粮");return;
            }
            var e=states[a.Realm.Owner];var city=CouncilCity(e,a.Town.City);
            var host=states[j.Owner];var dest=CouncilCity(host,j.Target);
            var person=World.world.units.get(j.Actor);
            if(a.Population<=6||!CanTravel(person,city,e,a)){m.Stop("居民状态改变");return;}
            var gate=ArrivalGate(dest);
            if(gate==null||!gate.isSameIsland(person.current_tile)){m.Stop("陆路中断");return;}
            if(person.current_tile.zone_city==dest&&D(person.current_tile,gate)<=36){
                string name=person.getName();
                person.joinCity(dest);
                if(person.city!=dest||person.kingdom!=host.K){m.Stop("落户未完成");return;}
                m.Complete(a,b,name);return;
            }
            b.Incoming++;
            if(!person.is_moving||j.Age%3==0)person.goTo(gate);
        }
        void RunMigration(){
            // All in-flight claims precede new departures, even after reloading a world.
            foreach(var a in tradeNodes.Values)a.Town.Migration.Observe(a);
            foreach(var a in tradeNodes.Values)Travel(a);
            foreach(var a in tradeNodes.Values)Depart(a);
        }
    }
}
