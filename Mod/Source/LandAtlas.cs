using System;
using System.Collections.Generic;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        AtlasMode layer,selectedMap=AtlasMode.Culture;
        int atlasRefresh=-1;
        Texture2D landTint;
        Sprite landSheet;
        Color32[] pixels;
        readonly Dictionary<long,int> shades=new Dictionary<long,int>();
        readonly HashSet<long> contacts=new HashSet<long>();
        static readonly string[] layerNames={"原貌","文明","人口","商贸","军力","前线","补给","制海权"};
        static readonly string[] layerNote={"恢复原貌","按本城八项技术的普及程度划分",
            "每区平均人口","累计发货次数。金线在途，红线受阻","各城现役战士，不含舰船",
            "交战城市、受袭地点与接触线","取粮弹中较低一项。封锁或失联标红","船旗色表示控制国，红金条纹表示争夺中"};
        static readonly int[,] colors={
            {0,0,0,0},{0x94704a,0x85bb47,0x20c7b9,0x9e76f2},{0x477e8a,0x6cb759,0xe1bf48,0xed672f},
            {0x716583,0x5ba491,0xdca241,0xffde64},{0x686e82,0x4c9fb2,0xb4658f,0xdc3646},
            {0x486f71,0xb59959,0xff733b,0xd73340},{0xc02b47,0xdc7b37,0xb7c952,0x3ccba7},
            {0x204d78,0x509e9c,0xe98040,0xc93736}};
        static readonly string[,] legend={
            {"","","",""},{"初兴 1–3","城邦 4–5","工业 6–8","先进 9–10"},{"0–3","4–7","8–11","12 以上"},
            {"无交易","1–9 批","10–29 批","30 批以上"},{"不足 5 人","5–19 人","20–47 人","48 人以上"},
            {"和平","交战国","遇袭","接战 / 破口"},{"封锁失联","不足 4","4–15","16 以上"},{"公海","控制","争夺","封锁"}};
        static Color InkAt(AtlasMode mode,int shade,float alpha=1){
            int value=colors[(int)mode,shade];
            return new Color((value>>16)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
        }
        void ForgetAtlas(){
            layer=AtlasMode.Off;atlasRefresh=-1;
            if(landSheet!=null)Destroy(landSheet);
            if(landTint!=null)Destroy(landTint);
            landTint=null;landSheet=null;pixels=null;shades.Clear();contacts.Clear();
        }
        void ApplyLayer(AtlasMode mode){
            layer=mode;seaLayer=mode==AtlasMode.Sea;atlasRefresh=-1;watchTick=-1;
            if(seaLayer)SurveySeas();else if(mode!=AtlasMode.Off)ColorLand();
            if(mode!=AtlasMode.Off)ScrollWindow.moveAllToRightAndRemove(false);
        }
        void ColorLand(){
            if(layer==AtlasMode.Off||layer==AtlasMode.Sea||MapBox.width<=0||MapBox.height<=0||clock<atlasRefresh)return;
            atlasRefresh=clock+5;shades.Clear();contacts.Clear();
            foreach(var f in diary.Active)if(f.Announced){
                var site=Tile(f.X,f.Y)?.zone_city;
                if(site!=null)contacts.Add(site.id);
            }
            foreach(var e in current)if(e.Error==null)foreach(var city in e.K.cities){
                var t=e.R.DistrictLife(city.id);if(t==null)continue;
                var d=e.R.Store(city.id);
                int danger=contacts.Contains(city.id)?3:city.isInDanger()?2:e.War?1:0;
                shades[city.id]=AtlasRules.Shade(layer,t.Era(),city.getPopulationPeople(),city.countZones(),t.Market.Sales,
                    city.countWarriors(),danger,d==null?0:Math.Min(d.Food,d.Ammo),t.Survey.Blockade||t.Office.Rule==Charter.Isolated);
            }
            // One sample per 2x2 or 4x4 block. Original worlds use multiples of 64.
            int step=Math.Max(MapBox.width,MapBox.height)>512?4:2;
            int w=MapBox.width/step,h=MapBox.height/step;
            if(landTint==null){
                landTint=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                landSheet=Sprite.Create(landTint,new Rect(0,0,w,h),Vector2.zero,1f/step,0,SpriteMeshType.FullRect);
                pixels=new Color32[w*h];
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var t=Tile(x*step+step/2,y*step+step/2);var city=t?.zone_city;
                pixels[y*w+x]=city==null||t.Type.ocean||!shades.TryGetValue(city.id,out int tone)?default(Color32):(Color32)InkAt(layer,tone,.62f);
            }
            landTint.SetPixels32(pixels);landTint.Apply(false,false);
        }
        void DrawLink(float x,float y,float tx,float ty,float scale,Color ink){
            float d=Mathf.Max(Mathf.Abs(x-tx),Mathf.Abs(y-ty));
            int count=Mathf.Clamp((int)(d*scale/11),3,30);float size=Mathf.Clamp(3.4f/scale,.22f,3.5f);
            for(int i=0;i<count;i++){
                float p=(i+Time.unscaledTime%1)/count;
                float px=Mathf.Lerp(x,tx,p),py=Mathf.Lerp(y,ty,p);
                if(bounds.Contains(new Vector2(px,py)))overlayShips.Put(sceneRoot,"EffectsTop",Sign(0),px,py,0,ink,size,size);
            }
        }
        void PaintAtlas(float scale){
            if(layer==AtlasMode.Off||layer==AtlasMode.Sea||landSheet==null)return;
            overlayShips.Put(sceneRoot,"Objects",landSheet,0,0,0,new Color(1,1,1,Mathf.Clamp(18/scale,.26f,1)),order:-1);
            if(layer==AtlasMode.Commerce){
                int routes=0;
                foreach(var source in tradeNodes.Values){
                    var job=source.Post.Outgoing;
                    if(job==null||!tradeNodes.TryGetValue(job.Buyer,out var dest))continue;
                    DrawLink(source.X,source.Y,dest.X,dest.Y,scale,job.Wait>0?Color.red:Gold);
                    if(++routes>=20)break;
                }
            }
            if(layer==AtlasMode.Border||layer==AtlasMode.Arms){
                float z=Mathf.Clamp(27/scale,.65f,10);
                foreach(var f in diary.Active)if(f.Announced){
                    overlayShips.Put(sceneRoot,"EffectsTop",Sign(10),f.X,f.Y,0,f.Siege?Gold:Color.white,z,z);
                }
                if(CampaignLive)DrawLink(hostWar.HX,hostWar.HY,hostWar.X,hostWar.Y,scale,Gold);
            }
        }
        string AtlasHint(){
            var t=World.world.getMouseTilePos();
            if(t?.zone_city!=null&&shades.TryGetValue(t.zone_city.id,out int val))return t.zone_city.name+" · "+legend[(int)layer,val];
            return layerNames[(int)layer]+" · 切换图层";
        }
    }
}