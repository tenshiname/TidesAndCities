using System;
using UnityEngine;
using NeoModLoader.General;
using UnityEngine.UI;
using HarmonyLib;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        static bool registeredTerrain;
        static int terrain;
        static readonly string[] terrainNames={"原版","双陆海峡","群岛航路","环海列国"};
        static void ShowTerrain(WorldTemplatesWindow __instance){
            var preview=__instance.preview_template;
            if(preview==null)return;
            var old=preview.transform.Find("Seaways");
            if(Config.current_map_template!="continent"){
                terrain=0;if(old!=null)old.gameObject.SetActive(false);return;
            }
            if(old!=null){old.gameObject.SetActive(true);old.GetComponentInChildren<Text>().text=TerrainLabel();return;}
            var obj=new GameObject("Seaways",typeof(RectTransform),typeof(Image),typeof(Button));
            var rect=obj.GetComponent<RectTransform>();
            rect.SetParent(preview.transform,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(-85,49);rect.sizeDelta=new Vector2(136,25);
            var bg=obj.GetComponent<Image>();bg.color=new Color(.08f,.18f,.21f,.95f);
            var btn=obj.GetComponent<Button>();btn.targetGraphic=bg;
            var label=new GameObject("Chart",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(rect,false);
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.font=__instance.text_hi.font;label.color=new Color(1f,.88f,.55f);label.fontSize=13;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=7;label.resizeTextMaxSize=13;
            label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            label.text=TerrainLabel();
            btn.onClick.AddListener(()=>{terrain=(terrain+1)%terrainNames.Length;label.text=TerrainLabel();});
        }
        static string TerrainLabel()=>"地形  ·  "+terrainNames[terrain]+"  ▶";
        static bool ScheduleTerrain(){
            if(terrain==0||Config.current_map_template!="continent")return true;
            int style=terrain;
            terrain=0;
            int seed=UnityEngine.Random.Range(1,int.MaxValue);
            int w=MapBox.width,h=MapBox.height;
            var shape=new Seaways(style,seed);
            var levels=new[]{TileLibrary.deep_ocean.height_min,TileLibrary.close_ocean.height_min,
                TileLibrary.shallow_waters.height_min,TileLibrary.sand.height_min,TileLibrary.soil_low.height_min,
                TileLibrary.soil_high.height_min,TileLibrary.hills.height_min,TileLibrary.mountains.height_min};
            for(int i=1;i<levels.Length;i++)if(levels[i]<=levels[i-1]){
                Debug.LogWarning("[Tides] Unrecognized terrain heights: "+string.Join(",",levels));return true;
            }
            for(int i=0;i<levels.Length-1;i++)levels[i]+=(levels[i+1]-levels[i])/2;
            // Enqueue only the elevation work. Vanilla assigns tiles, biomes and resources afterwards.
            for(int row=0;row<h;row+=96){
                int start=row,end=Math.Min(h,row+96);
                SmoothLoader.add(()=>{
                    for(int y=start;y<end;y++)for(int x=0;x<w;x++){
                        float s=(x+.5f)/w,t=(y+.5f)/h;
                        World.world.GetTile(x,y).Height=levels[shape.Band(shape.At(s,t),s,t)];
                    }
                },terrainNames[style]);
            }
            Debug.Log("[Tides] relief="+style+" seed="+seed+" dims="+w+"x"+h+" heights="+string.Join(",",levels));
            return false;
        }
        internal static void AddWorldSizes(){
            var lib=AssetManager.map_sizes;
            if(lib==null)return;
            var ice=lib.get("iceberg");
            if(ice==null)return;
            void Add(string id,string name,int extra){
                var size=lib.get(id);
                if(size==null){
                    size=new MapSizeAsset{id=id,size=ice.size+extra,path_icon=ice.path_icon,show_warning=true};
                    lib.add(size);
                }
                LM.AddToCurrentLocale(size.getLocaleID(),name+" · "+size.size+"×"+size.size);
            }
            Add("tides_ocean","特大",2);
            Add("tides_globe","寰宇",4);
            Add("tides_vast","瀚海",7);
            Add("tides_great","万国",11);
            Add("tides_endless","无垠",15);
            if(!registeredTerrain){
                var harmony=new Harmony("tides.world.seaways");
                harmony.Patch(AccessTools.Method(typeof(WorldTemplatesWindow),"OnEnable"),
                    postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(ShowTerrain)));
                harmony.Patch(AccessTools.Method(typeof(MapGenerator),"schedulePerlinNoiseMap"),
                    prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(ScheduleTerrain)));
                registeredTerrain=true;
            }
            // The vanilla +/- selector reads the legacy ID cache, not the asset list.
            HarmonyLib.AccessTools.Method(typeof(MapSizeLibrary),"convertToOldFormat")?.Invoke(lib,null);
        }
    }
}
