using System;
using UnityEngine;
using UnityEngine.UI;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        int bookPage;
        bool groupFits;
        Blueprint drop;
        RectTransform dropSurface;
        Text prompt;
        long rival=-1;
        string placement="";
        void Registry()
        {
            int total=0,display=0;
            foreach(var e in current)if(e.Error==null)total+=groupFits?e.R.UniqueDesigns().Count:e.R.Plans.Count;
            int count=Math.Max(1,(total+8)/9);
            bookPage=Math.Min(count-1,bookPage);
            PrintAt(21,6,480,45,"世界舰级总览    /    "+total+(groupFits?" 种配置":" 份定型图纸"),Gold,22);
            if(Chip(506,9,194,40,groupFits?"展开全部图纸":"合并相同配置",Slate,Paper)){groupFits=!groupFits;bookPage=0;dirty=true;return;}
            if(Chip(715,9,161,40,"制海权",Teal,Mint))Navigate(11);
            if(Chip(891,9,208,40,"海战实况",Slate,Gold)){focusWar=-1;Navigate(12);}
            PrintAt(53,60,200,39,"建造国",Muted,16);PrintAt(326,60,295,39,"舰级",Muted,16);
            PrintAt(627,60,106,39,"时代",Muted,16);PrintAt(745,60,98,39,"舰型",Muted,16);
            PrintAt(845,60,80,39,"耐久",Muted,16,true);PrintAt(925,60,80,39,"火力",Muted,16,true);PrintAt(1005,60,80,39,"在役",Muted,16,true);
            foreach(var e in current)if(e.Error==null)
            for(int row=0;row<(groupFits?e.R.UniqueDesigns().Count:e.R.Plans.Count);row++)
            {
                int slot=display++-bookPage*9;
                if(slot<0||slot>=9)continue;
                int i=groupFits?e.R.UniqueDesigns()[row]:e.R.Plans.Count-1-row;
                var b=e.R.Plans[i];int y=105+slot*51;
                if(Chip(24,y,1088,47,"",Slate,Paper))
                {
                    CountryAt(current.IndexOf(e));viewShip=-1;navyOwner=owner;draft=b;hullIndex=Array.IndexOf(Yard.Hulls,b.Hull);
                    yardMessage="";rival=-1;Navigate(5);return;
                }
                Block(new Rect(34,y+8,6,31),Ensign(b.Nation));
                PrintAt(53,y,200,46,e.Name,Paper,15);
                Skin skin;
                if(skins.TryGetValue(b,out skin))Picture(new Rect(260,y+1,60,45),skin.Texture);
                else Emblem(272,y+5,36,b.Reach==0?5:6);
                PrintAt(326,y,295,46,b.Name,Gold,16);
                PrintAt(627,y,106,46,Knowledge.Ages[b.Hull.Era-1],Paper,15);
                PrintAt(745,y,98,46,Realm.Roles[(int)b.Hull.Duty],Mint,16);
                PrintAt(845,y,80,46,b.Hp.ToString(),Paper,16,true);
                PrintAt(925,y,80,46,b.Attack.ToString(),Paper,16,true);
                int active=0;foreach(var ship in e.R.Ships)if(ship.Class==i||groupFits&&b.SameFit(e.R.Plans[ship.Class]))active++;
                PrintAt(1005,y,80,46,active.ToString(),active==0?Muted:Mint,16,true);
            }
            if(total==0)PrintAt(40,230,1050,60,"尚无国家定型舰船。港口与造船科技发展后将自动收录。",Paper,18,true);
            if(Chip(26,591,125,44,"上一页",Slate,Paper))bookPage=(bookPage+count-1)%count;
            PrintAt(168,587,807,50,(bookPage+1)+" / "+count+"     ·     点击一行查看放大图纸、装配与沙盒部署",Muted,16,true);
            if(Chip(981,591,125,44,"下一页",Slate,Paper))bookPage=(bookPage+1)%count;
        }
        void DeployOptions(Entry e,Blueprint b)
        {
            var other=current.Find(z=>z.K.id==rival&&z.Error==null&&z!=e);
            if(other==null)rival=-1;
            if(Chip(740,585,212,43,other==null?"目标：现有敌国":"宣战："+other.Name,Slate,other==null?Paper:Gold))
            {
                int index=other==null?0:current.IndexOf(other)+1;
                rival=-1;
                for(int j=index;j<current.Count;j++)if(current[j]!=e&&current[j].Error==null){rival=current[j].K.id;break;}
                return;
            }
            if(Chip(962,585,133,43,"沙盒放置",Teal,Mint))
            {
                if(!e.R.Plans.Contains(b)||b.Hull.Era>e.R.Tech[5]){yardMessage="请从总览选择已解锁且定型的舰级";return;}
                if(e.Ports.Count==0){yardMessage="建造国没有可用母港";return;}
                drop=b;placement="";ScrollWindow.moveAllToRightAndRemove(false);
            }
        }
        void SeaInput()
        {
            if(!uiBoot||uiFault||Config.worldLoading||World.world==null||bottom==null)return;
            Alert();
            if(drop==null&&!planting)return;
            if(dropSurface==null)
            {
                dropSurface=Child(bottom,"TidesDeployment");
                var img=dropSurface.gameObject.AddComponent<Image>();img.color=new Color(.1f,.23f,.32f,.09f);
                var b=dropSurface.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(()=>{var t=World.world.getMouseTilePos();if(planting)ChooseBeach(t);else Place(t);});
                var box=Child(dropSurface,"Cancel");box.anchorMin=box.anchorMax=new Vector2(.5f,1);
                box.sizeDelta=new Vector2(410,36);box.anchoredPosition=new Vector2(0,-44);
                var face=box.gameObject.AddComponent<Image>();face.color=Sea;
                var cancel=box.gameObject.AddComponent<Button>();cancel.targetGraphic=face;
                cancel.onClick.AddListener(()=>{drop=null;CancelLanding();dropSurface.gameObject.SetActive(false);});
                prompt=Child(box,"Hint").gameObject.AddComponent<Text>();prompt.font=uiFont;prompt.fontSize=11;
                prompt.alignment=TextAnchor.MiddleCenter;prompt.rectTransform.sizeDelta=box.sizeDelta;prompt.raycastTarget=false;
            }
            if(ScrollWindow.isWindowActive()){dropSurface.gameObject.SetActive(false);if(planting)CancelLanding();return;}
            dropSurface.gameObject.SetActive(true);dropSurface.SetAsLastSibling();
            dropSurface.sizeDelta=new Vector2(bottom.rect.width,Screen.height/bottom.lossyScale.y);
            dropSurface.anchoredPosition=new Vector2(0,dropSurface.sizeDelta.y/2);
            if(planting){
                prompt.text=(coastMode?"边城起事 · 选择非首都城市的空地":"远征入侵 · 选择同岛无主空地")+"   /   点此取消\n"+placement;return;
            }
            prompt.text=drop.Name+" · 点击海面免费部署"+(rival<0?"":"并对 "+(states.ContainsKey(rival)?states[rival].Name:"目标")+" 宣战")+"  /  点此取消\n"+placement;
        }
        void Place(WorldTile t)
        {
            if(drop==null)return;
            Entry e;
            if(t==null||!t.Type.ocean){placement="请选择海面";return;}
            if(!states.TryGetValue(drop.Nation,out e)||e.Error!=null||!e.R.Plans.Contains(drop))
            {placement="舰级或国家已失效";return;}
            Building port=null;
            foreach(var b in e.Ports)
            {
                if(admiral.Closed(b.getID()))continue;
                var d=Dock(b);if(d==null||!d.hasOceanTiles())continue;
                foreach(var water in d.tiles_ocean)if(water!=null&&water.isSameIsland(t)){port=b;break;}
                if(port!=null)break;
            }
            if(port==null){placement="此处与母港不通航或港口被封锁";return;}
            if(port.city==null){placement="母港失效";return;}
            var model=port.city.getActorAsset();if(model==null){placement="母港失效";return;}
            string template="boat_transport_"+model.id;
            if(AssetManager.actor_library.get(template)==null)template="boat_transport_human";
            if(AssetManager.actor_library.get(template)==null){placement="找不到可用船体";return;}
            var a=World.world.units.createNewUnit(template,t);if(a==null)return;
            Dock(port).addBoatToDock(a);
            var ship=e.R.Commission(a.getID(),port.getID(),e.R.Plans.IndexOf(drop));ship.NavalBerth=true;Fit(a,ship,drop,true);
            Entry enemy;
            if(rival>=0&&rival!=drop.Nation&&states.TryGetValue(rival,out enemy)&&!Hostile(e.K.id,rival))
                World.world.wars.newWar(e.K,enemy.K,WarTypeLibrary.whisper_of_war);
            SaveStudy(e);drop=null;rival=-1;
            if(dropSurface!=null)dropSurface.gameObject.SetActive(false);
        }
    }
}
