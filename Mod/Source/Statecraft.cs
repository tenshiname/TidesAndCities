using System;
using System.Collections.Generic;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        readonly Dictionary<long,(int check,int value)> portValues=new Dictionary<long,(int,int)>();
        // Estimate navigable water on the dock's component only. A sea with foreign ports
        // is strategically useful even if landlocked. A farm pond is not an ocean.
        int SeaValue(Building port){
            if(portValues.TryGetValue(port.getID(),out var cache)&&cache.check>clock)return cache.value;
            var dock=Dock(port);if(dock==null||!dock.hasOceanTiles())return 0;
            WorldTile sea=null;
            foreach(var t in dock.tiles_ocean)if(t!=null&&t.Type.ocean){sea=t;break;}
            if(sea==null)return 0;
            int stride=Math.Max(6,Span/42),samples=0;
            for(int y=stride/2;y<MapBox.height;y+=stride)
            for(int x=stride/2;x<MapBox.width;x+=stride){
                var p=Tile(x,y);
                if(p!=null&&p.Type.ocean&&sea.isSameIsland(p))samples++;
            }
            int score=Math.Min(500,samples);
            foreach(var other in harbours.Values){
                if(other.kingdom==port.kingdom)continue;
                var pier=Dock(other);if(pier==null||!pier.hasOceanTiles())continue;
                foreach(var t in pier.tiles_ocean)if(t!=null&&t.Type.ocean&&sea.isSameIsland(t)){
                    score+=Hostile(port.kingdom.id,other.kingdom.id)?90:18;break;
                }
            }
            portValues[port.getID()]=(clock+117+(int)(port.getID()%30),score);
            return score;
        }
        Building StrategicPort(Entry e){
            int best=int.MinValue;Building answer=null;
            foreach(var port in e.Ports){
                if(admiral.Closed(port.getID())||port.city==null)continue;
                int size=SeaValue(port);if(size<=0)continue;
                int score=size*2+Math.Min(30,port.city.amount_wood);
                foreach(var s in e.R.Ships)if(s.Home==port.getID())score-=6;
                if(score>best){best=score;answer=port;}
            }
            return answer;
        }
        int Diplomats(Entry e){
            int count=0;
            foreach(var b in current)if(b!=e&&envoyRoutes.Contains(Treaty(e.K.id,b.K.id)))count++;
            return count;
        }
        static int RoadRange(Entry e)=>Reach.Road(e.R.NationalEra(),Span);
        static int SailRange(Entry e)=>e.R.Tech[5]>0&&e.Ports.Count>0?Reach.Mission(Math.Min(e.R.Tech[5],e.R.NationalEra()),Span):0;
        static readonly System.Reflection.FieldInfo ActorStats=HarmonyLib.AccessTools.Field(typeof(BaseSimObject),"stats");
        static int Talent(Actor a){
            if(a==null)return 0;
            var stats=ActorStats.GetValue(a) as BaseStats;
            if(stats==null||!stats.hasStat("intelligence"))return 0;
            return Math.Min(60,Math.Max(0,(int)stats["intelligence"]));
        }
        int Scholarship(Entry e,int population){
            int n=0,skill=0;
            if(e.K.king!=null){skill=Talent(e.K.king)*2;n=2;}
            foreach(var city in e.K.cities)if(city.leader!=null){skill+=Talent(city.leader);n++;}
            var r=e.R;
            int capacity=Math.Min(13,(int)Math.Sqrt(population/10.0));
            int assets=Math.Min(5,r.Shops.Count)+(Math.Min(110,r.Fiscal.Efficiency)-80)/8;
            int talent=n==0?0:Math.Min(12,skill/n/2);
            return Math.Max(-7,Math.Min(19,capacity+assets+talent-10));
        }
        // A service kit is issued to a specific soldier, survives transfer and
        // never overwrites a favourite or unique vanilla weapon.
        const string KitKey="tides.issued";
        int kitCount;
        static int Issued(Actor a){
            if(a==null||!(a.getData() is ActorData data))return 0;
            data.get(KitKey,out int n,0);
            return n>=6&&n<=10?n:0;
        }
        static string KitName(int n)=>n<6?"":n==6?"火绳枪":n==7?"后膛步枪":n==8?"连发步枪":n==9?"精确步枪":"脉冲步枪";
        // Use the native item factory and slots. Only fill empty slots.
        void Outfit(Entry e){
            var r=e.R;
            if(r.Tech[1]<2||e.Troops.Count==0||(r.Tick+r.Owner)%12!=0)return;
            int tier=Math.Min(r.Tech[1],Math.Max(2,r.Tech[3]+1));
            string material=tier>=9?"adamantine":tier>=8?"mythril":tier>=6?"steel":tier>=4?"iron":tier>=3?"bronze":"stone";
            foreach(var shop in r.Shops){
                if(shop.Parts<4||shop.Relocating||shop.X<0)continue;
                City city=CouncilCity(e,shop.City);if(city==null||city.isInDanger())continue;
                var local=e.Local(shop.City);
                for(int i=0;i<Math.Min(48,local.Count);i++){
                    var actor=local[(i+(r.Tick/12)*17)%local.Count];
                    if(!Soldier(actor,e.K)||actor.equipment==null||actor.current_tile.zone_city!=city)continue;
                    int issue=Math.Min(tier,Math.Min(shop.Tier,r.Tech[4]));
                    if(issue>=6&&FieldDoctrine.Branch(actor.getID(),e.Army.Age)==Arm.Line&&Issued(actor)<issue&&actor.getData() is ActorData data&&
                        (actor.getID()+r.Tick/12)%2==0&&shop.Spend(2)){
                        data.set(KitKey,issue);kitCount++;gearMade++;return;
                    }
                    int slot=(int)((actor.getID()+r.Tick/12)%3);
                    string type=slot==2?"helmet":slot==1?"armor":FieldDoctrine.Branch(actor.getID(),tier)==Arm.Missile?"bow":r.Lineage.Family==3?"axe":r.Lineage.Family==2?"hammer":"spear";
                    var asset=AssetManager.items.get(type+"_"+(tier==2&&slot!=0?"leather":material));
                    if(asset==null)continue;
                    var spot=actor.equipment.getSlot(asset.equipment_type);if(spot==null||!spot.isEmpty())continue;
                    var maker=city.leader??actor;
                    var item=World.world.items.generateItem(asset,e.K,maker.getName(),1,maker);
                    if(item==null)return;
                    actor.equipment.setItem(item,actor);actor.setStatsDirty();
                    shop.Spend();gearMade++;return;
                }
            }
        }
    }
}
