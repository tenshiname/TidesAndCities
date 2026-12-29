using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly BuildingAsset[] civicAsset=new BuildingAsset[5];
        static readonly BuildingSprites[] civicFrames=new BuildingSprites[5];
        static readonly string[] civicIDs={"tides_court","tides_silo","tides_bazaar","tides_academy","tides_infirmary"};
        static void RegisterCivic(){
            if(civicAsset[0]!=null)return;
            var basis=AssetManager.buildings.get("mineral_stone");
            for(int k=0;k<5;k++){
                var frames=civicFrames[k]=new BuildingSprites();
                var model=new BuildingAsset{
                    kingdom=basis?.kingdom??"nature",group=basis?.group??"nature",
                    id=civicIDs[k],type=civicIDs[k],building_type=BuildingType.Building_None,
                    scale_base=new Vector3(.125f,.125f,1),fundament=new BuildingFundament(1,1,1,1),
                    city_building=false,ignored_by_cities=true,can_be_abandoned=false,can_be_upgraded=false,
                    has_ruin_state=false,has_ruins_graphics=false,can_be_demolished=true,removed_by_sponge=true,
                    destroy_on_liquid=true,affected_by_lava=true,has_kingdom_color=false,shadow=false,
                    random_flip=false,build_road_to=false,has_sprites_main=true,base_stats=new BaseStats(),
                    building_sprites=frames
                };
                if(basis!=null){
                    model.material=basis.material;
                    model.setAtlasID(basis.atlas_id,basis.atlas_id_fallback_when_not_wobbly);
                }
                model.base_stats["health"]=180;
                for(int family=0;family<4;family++)for(int level=1;level<=10;level++){
                    var sprites=new[]{TownArt.Hall(k,family,level)};
                    frames.animation_data.Add(new BuildingAnimationData{
                        main=sprites,main_disabled=sprites,ruins=sprites,spawn=sprites,special=sprites
                    });
                }
                frames.map_icon=wallFrames.map_icon;
                model.sprites_are_initiated=true;
                AssetManager.buildings.add(model);civicAsset[k]=model;
            }
        }
        static bool CivicMatch(Building b,int kind){
            return b!=null&&!b.isOnRemove()&&b.getHealth()>0&&civicAsset[kind].buildings.Contains(b);
        }
        static void StyleBuilding(Building b,CivicSite lot){
            int frame=lot.Frame();
            if(b.animData_index!=frame){
                b.setAnimData(frame);WallDirty.SetValue(b,true);
            }
            ((BuildingData)b.getData()).frameID=frame;
        }
        static void CheckSites(TownLife town){
            var plan=town.Plan;
            for(int k=0;k<5;k++){
                var lot=plan.Lots[k];if(lot==null)continue;
                var b=Point(lot.Tile)?.building;
                if(!CivicMatch(b,k)||b.getID()!=lot.Id){plan.Lost(town,k);continue;}
                if(b.animData_index!=lot.Frame())StyleBuilding(b,lot);
            }
        }
        static bool FrontDoor(WorldTile t,City city){
            return Land(t)&&t.zone_city==city&&!t.hasBuilding()&&t.isSameIsland(city.getTile());
        }
        static WorldTile Door(WorldTile t,City city){
            if(t==null)return null;
            foreach(int d in entranceOffsets){
                int x=t.x+(d==2?2:d==3?-2:0),y=t.y+(d==0?-2:d==1?2:0);
                var gate=Tile(x,y);
                if(FrontDoor(gate,city))return gate;
            }
            return null;
        }
        static readonly int[] entranceOffsets={0,2,3,1};
        static bool CivicPlot(City city,WorldTile t,Works shop,HashSet<int> walls){
            if(!FrontDoor(t,city)||Door(t,city)==null)return false;
            for(int x=t.x-1;x<=t.x+1;x++)for(int y=t.y-1;y<=t.y+1;y++){
                var a=Tile(x,y);
                if(!Land(a)||a.zone_city!=city||a.building!=null||a.road_island!=null||
                    walls.Contains(Key(a))||shop!=null&&shop.X>=0&&x>=shop.X&&x<=shop.X+1&&y>=shop.Y&&y<=shop.Y+1)return false;
            }
            return true;
        }
        readonly HashSet<int> civicWalls=new HashSet<int>();
        void MapDefences(Realm r,long city){
            civicWalls.Clear();
            foreach(var f in r.Forts)if(f.City==city&&f.Route!=null)
                foreach(int cell in f.Route)civicWalls.Add(cell);
        }
        WorldTile SiteForHall(Entry e,City city,WorldTile center,Works shop,TownLife town,int kind){
            MapDefences(e.R,city.id);
            int best=int.MaxValue;WorldTile selected=null;
            var port=e.Ports.Find(b=>b.city==city)?.current_tile;
            int desired=kind==CivicPlan.Market?5:kind==CivicPlan.Granary?11:8;
            // Walk rings, prefer existing roads without paving over them.
            // The door and footing are checked again at the final visit.
            for(int radius=3;radius<=17;radius++){
                for(int j=-radius;j<radius;j++)for(int side=0;side<4;side++){
                    int x=center.x+(side==0?j:side==1?radius:side==2?-j:-radius);
                    int y=center.y+(side==0?-radius:side==1?j:side==2?radius:-j);
                    var t=Tile(x,y);
                    if(!CivicPlot(city,t,shop,civicWalls))continue;
                    int score=4*Math.Abs(desired-radius);
                    if(Door(t,city).road_island!=null)score-=14;
                    if(port!=null&&(kind==CivicPlan.Market||kind==CivicPlan.Granary))score+=(int)Math.Sqrt(D(t,port));
                    foreach(var lot in town.Plan.Lots)if(lot!=null&&D(t,Point(lot.Tile))<20)score+=16;
                    if(score>=best)continue;
                    selected=t;best=score;
                }
                if(selected!=null&&radius>=desired+3)break;
            }
            return selected;
        }
        void BuildDistrict(Entry e,City city,WorldTile center,Works shop,TownLife town,Fort fort){
            var r=e.R;var plan=town.Plan;
            int pulse=r.Tick+(int)(town.City%60);
            if(pulse%6==0)CheckSites(town);
            if(plan.Delay>0){plan.Delay--;return;}
            if(plan.Worker==0&&pulse%4!=0)return;
            if(city.isInDanger()||!city.hasAnyFood()||fort!=null&&fort.Rest>0){
                plan.Worker=0;plan.Status="避战或缺粮 · 暂停施工";return;
            }
            int parts=shop!=null&&shop.X>=0&&!shop.Relocating?shop.Parts:0;
            if(plan.Job<0){
                int next=plan.Select(town,city.amount_wood,parts);
                if(next<0){plan.Delay=14;return;}
                var old=plan.Lots[next];
                var plot=old==null?SiteForHall(e,city,center,shop,town,next):Point(old.Tile);
                if(plot==null){plan.Stop("缺少连通的 3×3 空地",52);return;}
                plan.Job=next;plan.Plot=Key(plot);
            }
            int k=plan.Job,tier=plan.Tier(k)+1;
            var t=Point(plan.Plot);var door=Door(t,city);
            string job=(tier==1?"新建":"改建")+CivicPlan.Names[k];
            if(t==null||t.zone_city!=city||door==null||plan.Limit(town,k)<tier){
                plan.Stop("地块或发展条件已变化",12);return;
            }
            if(!plan.Funded(k,city.amount_wood,parts)){plan.Stop(job+" · 材料不足",12);return;}
            if(plan.Worker==0){
                var worker=Volunteer(e,city,door);
                if(worker==null){plan.Status=job+" · 等待居民";return;}
                plan.Worker=worker.getID();plan.Lease=24;
            }
            var a=World.world.units.get(plan.Worker);
            if(--plan.Lease<0||!Live(a)||a.city!=city||!a.is_profession_citizen||a.is_unconscious||
                a.isInsideSomething()||a.isCarryingResources()||a.isTask("chop_trees")){
                plan.Worker=0;return;
            }
            marks.Add(new Mark(a.current_tile,job,Gold));
            if(D(a.current_tile,door)>6){
                if(!a.is_moving||plan.Lease%6==0)a.goTo(door);
                plan.Status=job+" · 工人赶路";return;
            }
            town.Residents.Labour(plan.Worker,r.Tick);PayShift(town,city,a);
            plan.Worker=0;plan.Done++;plan.Delay=3;
            plan.Status=job+" · "+plan.Done+"/"+CivicPlan.Visits(tier);
            if(plan.Done<CivicPlan.Visits(tier))return;
            var b=t.building;
            if(tier==1){
                MapDefences(r,city.id);
                if(!CivicPlot(city,t,shop,civicWalls)){plan.Stop("地块已被占用 · 重新选址",12);return;}
                b=PlaceStone(World.world.buildings,civicAsset[k],t,false,false,BuildPlacingType.New);
            }
            if(!CivicMatch(b,k)||b.current_tile!=t||b.getID()<=0||tier>1&&b.getID()!=plan.Lots[k].Id){
                plan.Stop("建筑变化 · 项目取消",16);return;
            }
            int style=r.Lineage.Family;
            if(style<0||style>3)style=(int)(town.City%4);
            if(!plan.Complete(b.getID(),style))return;
            city.takeResource("wood",CivicPlan.Timber(tier));
            if(CivicPlan.Components(tier)>0)shop.Spend();
            StyleBuilding(b,plan.Lots[k]);
            town.Event=plan.Status;r.Note=city.name+" · "+plan.Status;
        }
        static int Destination(int level){
            switch(level){
                case 2:case 8:return CivicPlan.Market;
                case 3:return CivicPlan.Granary;
                case 5:case 6:case 9:return CivicPlan.School;
                case 7:return CivicPlan.Clinic;
                default:return CivicPlan.Housing;
            }
        }
    }
}
