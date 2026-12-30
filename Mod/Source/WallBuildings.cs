using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        const string WallID="tides_freestanding_wall";
        static BuildingAsset wallAsset;
        delegate Building AddStone(BuildingManager manager,BuildingAsset asset,WorldTile tile,bool check,bool sound,BuildPlacingType mode);
        static readonly AddStone PlaceStone=(AddStone)Delegate.CreateDelegate(typeof(AddStone),
            AccessTools.Method(typeof(BuildingManager),"addBuilding",new[]{typeof(BuildingAsset),typeof(WorldTile),typeof(bool),typeof(bool),typeof(BuildPlacingType)}));
        static readonly Action<Building> BreakStone=(Action<Building>)Delegate.CreateDelegate(typeof(Action<Building>),AccessTools.Method(typeof(Building),"startDestroyBuilding"));
        static readonly System.Reflection.FieldInfo WallDirty=AccessTools.Field(typeof(Building),"sprite_dirty");
        static bool Stone(Building b){return b!=null&&wallAsset!=null&&wallAsset.buildings.Contains(b)&&!b.isOnRemove();}
        static bool HighWall(Building b){return Stone(b)&&(b.animData_index<48||b.animData_index>=52);}
        static BuildingSprites wallFrames;
        static bool LoadWallArt(BuildingAsset __instance)
        {
            if(__instance.id!=WallID){
                int kind=Array.IndexOf(civicIDs,__instance.id);
                if(kind<0||civicFrames[kind]==null)return true;
                __instance.building_sprites=civicFrames[kind];__instance.sprites_are_initiated=true;return false;
            }
            __instance.building_sprites=wallFrames;
            __instance.sprites_are_initiated=true;
            return false;
        }
        static void RegisterStonework()
        {
            if(wallAsset!=null)return;
            var ground=AssetManager.buildings.get("mineral_stone");
            var model=new BuildingAsset{
                kingdom=ground?.kingdom??"nature",group=ground?.group??"nature",scale_base=new Vector3(.125f,.125f,1),
                id=WallID,type=WallID,building_type=BuildingType.Building_None,
                fundament=new BuildingFundament(0,0,0,0),city_building=false,ignored_by_cities=true,
                can_be_abandoned=false,can_be_upgraded=false,has_ruin_state=false,has_ruins_graphics=false,
                can_be_demolished=true,removed_by_sponge=true,destroy_on_liquid=true,affected_by_lava=true,
                has_kingdom_color=false,shadow=false,random_flip=false,build_road_to=false,
                has_sprites_main=true,base_stats=new BaseStats(),building_sprites=new BuildingSprites()
            };
            if(ground!=null){
                model.material=ground.material;
                model.setAtlasID(ground.atlas_id,ground.atlas_id_fallback_when_not_wobbly);
            }
            model.base_stats["health"]=138;
            for(int frame=0;frame<60;frame++){
                int shape=(frame/4)%4;
                var image=frame>=48?TownArt.Outwork(frame):shape==3?TownArt.Marker(8):TownArt.Wall(frame/16,shape,(frame&1)!=0,(frame&2)!=0);
                image.name="Tides/Wall/"+frame;
                var sprites=new[]{image};
                model.building_sprites.animation_data.Add(new BuildingAnimationData{
                    main=sprites,main_disabled=sprites,ruins=sprites,spawn=sprites,special=sprites
                });
            }
            wallFrames=model.building_sprites;
            var dot=new Texture2D(1,1,TextureFormat.RGBA32,false);
            dot.SetPixel(0,0,new Color32(136,128,115,255));dot.Apply();
            wallFrames.map_icon=new BuildingMapIcon(Sprite.Create(dot,new Rect(0,0,1,1),new Vector2(.5f,.5f),1));
            new Harmony("tides.cities.wall-art").Patch(AccessTools.Method(typeof(BuildingAsset),"loadBuildingSprites"),
                prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(LoadWallArt)));
            model.sprites_are_initiated=true;
            AssetManager.buildings.add(model);
            wallAsset=model;
        }
        void ReadStonework()
        {
            foreach(var e in current)if(e.Error==null)
            foreach(var f in e.R.Forts){
                if(f.Route==null||f.Stones==null||f.Stones.Length!=f.Route.Length)continue;
                for(int i=0;i<f.Route.Length;i++){
                    if(f.Stones[i]<=0)continue;
                    var b=Point(f.Route[i])?.building;
                    if(Stone(b))f.ReadStone(i,b.getID(),b.getHealth());
                    else f.ReadStone(i,0,0);
                }
            }
        }
        readonly HashSet<int> managedSites=new HashSet<int>();
        readonly List<int> reclaim=new List<int>();
        void RetireOldLine(Fort f)
        {
            if(f.Superseded==null||f.Superseded.Count==0||f.Rest>0||f.Stones==null)return;
            if(f.RebuildDelay>0||f.ContactUntil>clock)return;
            int done=0;
            for(int i=0;i<f.Route.Length;i++)if(f.Intact(i)&&managedSites.Contains(f.Route[i]))done++;
            if(3*done<2*f.Route.Length&&f.Layer!=DefenceLine.Inner)return;
            reclaim.Clear();
            foreach(var pair in f.Superseded){
                var tile=Point(pair.Key);
                var b=tile?.building;
                if(!managedSites.Contains(pair.Key)&&tile!=null&&(tile.zone_city!=null&&tile.zone_city.id==f.City||tile.zone_city==null)&&
                    Stone(b)&&b.getID()==pair.Value)BreakStone(b);
                reclaim.Add(pair.Key);
                if(reclaim.Count>=(f.Layer==DefenceLine.Inner?8:4))break;
            }
            foreach(int key in reclaim)f.Superseded.Remove(key);
            if(f.Superseded.Count==0)f.Superseded=null;
        }
        void WriteStonework()
        {
            if(wallAsset.building_sprites!=wallFrames||!wallAsset.sprites_are_initiated)LoadWallArt(wallAsset);
            managedSites.Clear();
            foreach(var e in current)if(e.Error==null)
            foreach(var f in e.R.Forts)
            {
                if(f.Cells==null)continue;
                f.BindSites();
                for(int i=0;i<f.Route.Length;i++)
                {
                    var c=f.Cells[i];int part=c.Part,key=f.Route[i];
                    if(f.Hp[part]<=0)
                    {
                        if(f.Stones[i]==0)continue;
                        var old=Point(key)?.building;
                        if(Stone(old)&&old.getID()==f.Stones[i])BreakStone(old);
                        f.Stones[i]=0;continue;
                    }
                    if(f.Stones[i]==0||!f.Terrain[i]||!managedSites.Add(key))continue;
                    // The read pass already validated these IDs this tick. Only
                    // migrate art periodically on untouched and fully paid walls.
                    if(residentLoad>=3500&&f.Stones[i]>0&&f.Rest==0&&f.RebuildDelay==0&&!f.Recheck&&
                        f.Hp[part]==f.Strength(part)&&(clock+i)%7!=0)continue;
                    var t=Point(key);
                    if(!WallGround(t,f))continue;
                    var b=t.building;
                    if(b==null){
                        if(f.Stones[i]>0){
                            f.Stones[i]=0;f.Recheck=true;f.RebuildDelay=Math.Max(84,f.RebuildDelay);continue;
                        }
                        b=PlaceStone(World.world.buildings,wallAsset,t,false,false,BuildPlacingType.New);
                        if(b==null)continue;
                    }
                    if(!Stone(b))continue;
                    int hp=f.Hp[part];
                    if(f.Stones[i]<0&&b.getHealth()>0&&b.getHealth()<hp)hp=f.Hp[part]=b.getHealth();
                    if(f.Stones[i]<0)f.Recheck=true;
                    f.Stones[i]=b.getID();
                    if(b.getHealth()!=hp)b.setHealth(hp,false);
                    else if(residentLoad>=3500&&f.Rest==0&&!f.Recheck&&(clock+i)%7!=0)continue;
                    bool vertical=Stone(Tile(c.X,c.Y+1)?.building)||Stone(Tile(c.X,c.Y-1)?.building);
                    bool battered=hp*2<f.Strength(part);
                    bool special=f.Earthwork||f.Layer==DefenceLine.Redoubt&&c.Corner&&f.Tier[part]>=7&&!batteries.Contains(key);
                    int frame=special?Fort.DefenceFrame(f.Tier[part],vertical,battered,f.Earthwork):
                        Fort.Frame(f.Tier[part],c.Gate,c.Corner,batteries.Contains(key),vertical,battered);
                    if(b.animData_index!=frame){
                        b.setAnimData(frame);
                        ((BuildingData)b.getData()).frameID=frame;
                        WallDirty.SetValue(b,true);
                    }
                }
            }
            // Do this after every active town has registered its new perimeter.
            foreach(var e in current)if(e.Error==null)
                foreach(var f in e.R.Forts)if(f.Cells!=null&&f.Superseded!=null&&CouncilCity(e,f.City)?.isInDanger()==false)RetireOldLine(f);
        }
    }
}
