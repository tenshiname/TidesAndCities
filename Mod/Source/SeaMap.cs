using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        const int Sector=8;
        readonly Dictionary<int,Dictionary<long,int>> claims=new Dictionary<int,Dictionary<long,int>>();
        readonly Dictionary<int,long> zones=new Dictionary<int,long>();
        readonly Dictionary<long,int> held=new Dictionary<long,int>();
        
        Texture2D chart;
        Sprite chartSprite;
        Color32[] chartPixels;
        int disputed,openSea,nextSurvey,legendPage;
        bool seaLayer;
        Button alert;
        Text alertText;

        readonly Batch overlayShips=new Batch();
        static Color Ensign(long nation)
        {
            float h=Mathf.Repeat((float)(nation%997)*.618034f+.07f,1);
            return Color.HSVToRGB(h,.74f,1);
        }
        void ResetSeas()
        {
            ForgetAtlas();HideReport();filedTitle=null;openings.Clear();spear.Clear();lastRush.Clear();gapOrders=screenOrders=engineSalvos=gearMade=0;crownsKept=crownsSplit=0;lineOrders=flankOrders=retreatOrders=chaseOrders=commits=kitCount=0;warCells.Clear();leftLine.Clear();rightLine.Clear();teams.Clear();wallBlocks.Clear();wallOwners.Clear();readyToBoard.Clear();changedWars.Clear();previousCities.Clear();schools.Clear();journals.Clear();lastGunner.Clear();lastImpact.Clear();lastEnemy.Clear();
            batteries.Clear();coastalFire.Clear();wrecks.Clear();recovering.Clear();liveEvents.Clear();zones.Clear();held.Clear();claims.Clear();
            lastZero.Clear();nowZero.Clear();clearedLand=0;disputed=openSea=clearedBoats=bookPage=0;rival=-1;watchTick=nextSurvey=-1;focusWar=-1;
            exchanges.Clear();damageLeads.Clear();echoes.Clear();strikes.Clear();shoreUnits.Clear();shelled.Clear();shoreIndexTick=-1;towerFire.Clear();towerShots=0;fieldFire.Clear();siegeDetail.Clear();armyFocus=-1;
            mounted.Clear();parking.Clear();dispatched.Clear();gunFire.Clear();motorPaint=motorPage=0;
            troopFire=wallFire=portFire=denials=soundsSent=0;
            actions.Clear();actionRows.Clear();actionPage=0;showLedger=false;legendPage=0;drop=null;
            if(dropSurface!=null)dropSurface.gameObject.SetActive(false);
            if(alert!=null)alert.gameObject.SetActive(false);if(battleAshore!=null)battleAshore.gameObject.SetActive(false);
            if(chartSprite!=null)Destroy(chartSprite);if(chart!=null)Destroy(chart);
            chartSprite=null;chart=null;chartPixels=null;overlayShips.Hide();
        }
        void Claim(long id,int x,int y,int sea,int radius,int weight)
        {
            for(int i=Math.Max(0,(x-radius)/Sector);i<=(x+radius)/Sector;i++)
            for(int j=Math.Max(0,(y-radius)/Sector);j<=(y+radius)/Sector;j++)
            {
                int cx=i*Sector+4,cy=j*Sector+4;
                int d=(int)Math.Sqrt((cx-x)*(cx-x)+(cy-y)*(cy-y));
                if(d>=radius)continue;
                var tile=Tile(cx,cy);
                if(tile==null||!tile.Type.ocean||sea<0||sea>=waters.Count||!tile.isSameIsland(waters[sea]))continue;
                int key=Site.Key(i,j);
                Dictionary<long,int> scores;
                if(!claims.TryGetValue(key,out scores))claims[key]=scores=new Dictionary<long,int>();
                int prev;scores.TryGetValue(id,out prev);scores[id]=prev+weight*(radius-d);
            }
        }
        void UpdateSeas()
        {
            foreach(var w in changedWars)w.data.set(LedgerKey,JsonConvert.SerializeObject(ReadLog(w)));
            changedWars.Clear();wrecks.RemoveAll(p=>clock-p.Tick>=4);recovering.RemoveAll(p=>clock-p.Tick>=p.Duration);
            if(nextSurvey>clock)return;
            SurveySeas();
        }
        void SurveySeas()
        {
            int w=MapBox.width,h=MapBox.height;
            if(w<=0||h<=0||(long)w*h>16777216)return;
            nextSurvey=clock+5;
            claims.Clear();held.Clear();zones.Clear();disputed=openSea=0;
            foreach(var p in admiral.Ports)Claim(p.Nation,p.X,p.Y,p.Sea,37,admiral.Closed(p.Id)?1:4);
            foreach(var a in fleet)
                if(a.Range>0&&!a.Ship.Retreat&&a.Life>0&&a.Job!=Duty.Transport)
                    Claim(a.Nation,a.X,a.Y,a.Sea,24+a.Plan.Hull.Era*3,2+a.Plan.Attack/9);
            foreach(var q in claims)
            {
                int best=0,second=0;long first=-1;
                foreach(var pair in q.Value)
                    if(pair.Value>best){second=best;best=pair.Value;first=pair.Key;}
                    else second=Math.Max(second,pair.Value);
                if(second*2>=best){zones[q.Key]=-2;disputed++;}
                else{zones[q.Key]=first;int total;held.TryGetValue(first,out total);held[first]=total+1;}
            }
            if(!seaLayer)return;
            int stride=w>=1024?4:w>=640?2:1;
            int texW=(w+stride-1)/stride,texH=(h+stride-1)/stride;
            if(chart==null)
            {
                chart=new Texture2D(texW,texH,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                chartSprite=Sprite.Create(chart,new Rect(0,0,texW,texH),Vector2.zero,1f/stride,0,SpriteMeshType.FullRect);
                chartPixels=new Color32[texW*texH];
            }
            for(int y=0;y<h;y+=stride)for(int x=0;x<w;x+=stride)
            {
                int pixel=(y/stride)*texW+x/stride;var tile=Tile(x+stride/2,y+stride/2);
                if(tile==null||!tile.Type.ocean){chartPixels[pixel]=default(Color32);continue;}
                long id;
                if(!zones.TryGetValue(Site.Key(x/Sector,y/Sector),out id))
                {openSea+=stride*stride;chartPixels[pixel]=new Color32(12,40,70,68);continue;}
                Color color=id==-2?((x+y)%5<2?Color.red:Gold):Ensign(id);
                color.a=id==-2?.62f:.4f;chartPixels[pixel]=color;
            }
            chart.SetPixels32(chartPixels);chart.Apply(false,false);
        }
        void PaintSeas(float scale)
        {
            overlayShips.Count=0;PaintAtlas(scale);
            if(seaLayer&&chartSprite!=null)
            {
                // Render beneath units and fade tactical ink while inspecting an individual ship.
                float fade=Mathf.Clamp(15/scale,.32f,1);
                overlayShips.Put(sceneRoot,"Objects",chartSprite,0,0,0,new Color(1,1,1,fade),order:-1);
                foreach(var p in admiral.Ports)if(admiral.Closed(p.Id)){
                    float k=Mathf.Clamp(29/scale,.85f,10);
                    overlayShips.Put(sceneRoot,"EffectsTop",Sign(10),p.X+.5f,p.Y+k,0,new Color(1,.28f,.16f),k,k);
                }
                foreach(var a in fleet)
                {
                    if(a.Life<=0||a.Range==0||a.Job==Duty.Transport||a.Group!=null&&a.Group.Flag!=a.Ship.Id)continue;
                    float z=Mathf.Clamp(32/scale,.8f,12);
                    bool fight=a.Target!=0||a.Pending>0||a.Group!=null&&(a.Group.Engaged||a.Group.Shots>0);
                    float x=a.X+.5f,y=a.Y+3+z*1.7f;
                    overlayShips.Put(sceneRoot,"EffectsTop",Sign(9),x,y,0,Ensign(a.Nation),z,z);
                    if(fight)overlayShips.Put(sceneRoot,"EffectsTop",Sign(10),x+.9f*z,y+.18f*z,.1f,Color.white,z*.85f,z*.85f);
                }
            }
            overlayShips.End();
        }
        void MapPanel()
        {
            PrintAt(28,12,583,43,"制海权    /    港口与作战舰队的控制范围",Gold,21);
            if(Chip(660,10,183,42,seaLayer?"关闭海图":"开启海图",Teal,Mint)){ToggleSea();if(seaLayer)ScrollWindow.moveAllToRightAndRemove(false);}
            if(Chip(861,10,234,42,"海战实况",Slate,Paper)){focusWar=-1;Navigate(12);}
            PrintAt(29,72,1067,36,"暗蓝  公海     红金条纹  争夺海区     三角旗  舰队     白剑  交战     红剑  港口封锁",Paper,17);
            PrintAt(29,115,1078,35,"控制按 8×8 格海区统计。第二方影响力达第一方一半即为争夺。每 5 轮更新一次。",Muted,15);
            Block(new Rect(26,168,1085,401),Sea);
            int count=Math.Max(1,(current.Count+6)/7);legendPage%=count;
            for(int i=0;i<7;i++)
            {
                int n=legendPage*7+i;if(n>=current.Count)break;
                var e=current[n];int y=184+i*53,total;
                held.TryGetValue(e.K.id,out total);
                Block(new Rect(48,y+7,31,31),Ensign(e.K.id));
                PrintAt(98,y,293,44,e.Name,Paper,17);
                var g=admiral.Largest(e.K.id);
                PrintAt(400,y,448,44,total+" 海区   "+(g==null?"分舰巡逻":g.Phase+"   "+g.Strength+" 艘")+"    被封锁 "+admiral.SiegeCount(e.K.id),Mint,16);
                if(g!=null&&Chip(896,y,190,42,"跟随旗舰",Slate,Gold))Follow(g.Flag);
            }
            if(Chip(34,588,76,42,"◀",Slate,Paper))legendPage=(legendPage+count-1)%count;
            PrintAt(124,586,870,42,(legendPage+1)+" / "+count+"    "+(seaLayer?"公海 "+openSea+" 格    争夺 "+disputed+" 区":"图层已关闭")+"    ·    海上部署请进入舰级总览",Muted,16,true);
            if(Chip(1010,588,76,42,"▶",Slate,Paper))legendPage=(legendPage+1)%count;
        }
        void ToggleSea(){ApplyLayer(seaLayer?AtlasMode.Off:AtlasMode.Sea);}
        Button battleAshore;Text ashoreText;int lastAshore=-1;
        int watchTick=-1;
        void Alert()
        {
            if(bottom==null)return;
            if(alert==null)
            {
                var t=Child(bottom,"TidesWatch");t.sizeDelta=new Vector2(305,62);t.localScale=Vector3.one*.5f;
                var img=t.gameObject.AddComponent<Image>();img.type=Image.Type.Sliced;img.sprite=raised;img.color=new Color(.57f,.22f,.15f);
                alert=t.gameObject.AddComponent<Button>();Style(alert,img);
                alertText=Child(t,"Action").gameObject.AddComponent<Text>();alertText.rectTransform.sizeDelta=t.sizeDelta;
                alertText.raycastTarget=false;alertText.font=uiFont;alertText.fontSize=20;alertText.alignment=TextAnchor.MiddleCenter;
                alert.onClick.AddListener(()=>{if(layer!=AtlasMode.Off&&layer!=AtlasMode.Sea)OpenArchive(30);else if(actions.Active.Count>0)WatchBattle();else OpenArchive(11);});
            }
            VisitUpdate();
            bool free=!planting&&!onTrip&&!ScrollWindow.isWindowActive()&&drop==null;
            bool active=free&&(actions.Active.Count>0||seaLayer||layer!=AtlasMode.Off);
            int battles=0;
            if(free)foreach(var f in diary.Active)if(f.Announced)battles++;
            if(battleAshore==null){
                var r=Child(bottom,"TidesLand");r.sizeDelta=new Vector2(305,62);r.localScale=Vector3.one*.5f;
                var img=r.gameObject.AddComponent<Image>();img.type=Image.Type.Sliced;img.sprite=raised;img.color=new Color(.37f,.29f,.16f);
                battleAshore=r.gameObject.AddComponent<Button>();Style(battleAshore,img);
                ashoreText=Child(r,"Land").gameObject.AddComponent<Text>();ashoreText.rectTransform.sizeDelta=r.sizeDelta;
                ashoreText.raycastTarget=false;ashoreText.font=uiFont;ashoreText.fontSize=20;ashoreText.alignment=TextAnchor.MiddleCenter;
                battleAshore.onClick.AddListener(()=>{filedTitle=null;filter=4;linePage=0;OpenArchive(28);});
                lastAshore=-1;
            }
            if(battleAshore.gameObject.activeSelf!=(battles>0))battleAshore.gameObject.SetActive(battles>0);
            if(battles>0){
                ((RectTransform)battleAshore.transform).anchoredPosition=new Vector2(bottom.rect.width/2-86,active?172:137);
                if(lastAshore!=battles){lastAshore=battles;ashoreText.text="陆战 "+battles+" 处 · 选择观战";}
            }
            if(alert.gameObject.activeSelf!=active)alert.gameObject.SetActive(active);
            if(!active)return;
            (alert.transform as RectTransform).anchoredPosition=new Vector2(bottom.rect.width/2-86,137);
            bool terrain=layer!=AtlasMode.Off&&layer!=AtlasMode.Sea;
            alert.image.color=terrain?Teal:new Color(.57f,.22f,.15f);
            if(terrain){alertText.text=AtlasHint();return;}
            if(watchTick!=clock||seaLayer||alertText.text=="")
            {
                watchTick=clock;
                var t=World.world.getMouseTilePos();
                long id;
                string label=actions.Active.Count>0?"海战 "+actions.Active.Count+" 处 · 选择观战":"海区图例";
                if(seaLayer&&t!=null&&t.Type.ocean)label=(!zones.TryGetValue(Site.Key(t.x/8,t.y/8),out id)?"公海":id<0?"争夺中":states.ContainsKey(id)?states[id].Name:"公海")+(actions.Active.Count>0?" · 选择海战":" · 海图");
                alertText.text=label;
            }
        }
    }
}
