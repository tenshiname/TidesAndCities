using System;
using NeoModLoader.api;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;
using UnityEngine.UI;

namespace Tides.Naval
{
    public sealed class TidesWindow:AbstractWideWindow<TidesWindow>
    {
        protected override void Init(){}
    }
    public sealed partial class TidesRuntime
    {
        const string ArchiveId="tides_chart";
        readonly Sprite[] medals=new Sprite[22];
        readonly PowerButton[] powers=new PowerButton[32];
        static readonly string[] pages={"国情","科技","传承","产业","城防","舰级","舰队","标记","属性","武备","总览","制海权","海战","战历","跟随","陆军","载具","战略","后勤","演进","建设","居民","农工","商贸","迁徙","民生","交流","治理","纪事","指引","地图册","入侵"};
        static readonly string[] tips={"国情与城市","科技树与研究路线","种族传承","工坊与国策","城墙与城门","图纸与装配","编队与战历","开关舰船标记与血条","","","","海域与舰队","战损与观战"};
        TidesWindow archive;
        bool uiBoot,uiFault;
        RectTransform strip,bottom;
        readonly Button[] choices=new Button[5];
        readonly Text[] legends=new Text[5];
        readonly Image[] badges=new Image[5];
        static readonly int[][] shortcuts={new[]{5,8,9,6,14},new[]{0,27,1,17,6},new[]{20,22,23,4,19},new[]{12,11,10,6},new[]{15,4,1,0},new[]{16,15,4,0},new[]{21,25,24,19}};
        int mode=-1;
        long contextId=-1,contextOwner=-1;
        bool visible;
        // NML assigns its box logo as the default hovering icon to every
        // custom window. Clear the previous pool only for our own archive.
        static readonly Action<HoveringBgIconManager> ClearArchiveIcons=
            (Action<HoveringBgIconManager>)Delegate.CreateDelegate(typeof(Action<HoveringBgIconManager>),
                HarmonyLib.AccessTools.Method(typeof(HoveringBgIconManager),"clear",Type.EmptyTypes));
        static bool ArchiveBackdrop(HoveringBgIconManager __instance,WindowAsset __0)
        {
            if(__0==null||__0.id!=ArchiveId)return true;
            ClearArchiveIcons(__instance);
            return false;
        }
        void NativeUI()
        {
            if(uiFault||Config.worldLoading)return;
            if(uiBoot){OfferCharts();RefreshNative();return;}
            if(PowersTab.getActiveTab()==null||TabManager.TabKingdoms==null)return;
            uiBoot=true;
            AddWorldSizes();
            LM.AddToCurrentLocale(LoyaltyKey,"地方治理");
            LM.AddToCurrentLocale(LoyaltyKey+"_strain","地方负担");
            LM.AddToCurrentLocale(ArchiveId,"奔流：海权与王冠");
            LM.AddToCurrentLocale(ArchiveId+" Title","奔流：海权与王冠");
            archive=TidesWindow.CreateAndInit(ArchiveId,new Vector2(456,310));
            var asset=AssetManager.window_library.get(ArchiveId);
            if(asset!=null)asset.window_toolbar_enabled=false;
            var open=HarmonyLib.AccessTools.Method(typeof(ScrollWindow),"showWindow",new[]{typeof(string),typeof(bool),typeof(bool)});
            new HarmonyLib.Harmony("tides.cities.windowstate").Patch(open,
                prefix:new HarmonyLib.HarmonyMethod(typeof(TidesRuntime),nameof(ReadyWindow)));
            for(int i=0;i<medals.Length;i++)medals[i]=new AtlasArt().Make(i);
            new HarmonyLib.Harmony("tides.cities.archive").Patch(
                HarmonyLib.AccessTools.Method(typeof(HoveringBgIconManager),"animate",new[]{typeof(WindowAsset)}),
                prefix:new HarmonyLib.HarmonyMethod(typeof(TidesRuntime),nameof(ArchiveBackdrop)));
            raised=Trim(true);inset=Trim(false);
            uiFont=archive.GetComponent<ScrollWindow>().titleText.font;
            desk=Child(archive.transform.Find("Background"),"TidesDesk");
            desk.sizeDelta=new Vector2(1140,722);
            desk.localScale=Vector3.one*.38f;
            desk.anchoredPosition=new Vector2(0,-2);
            var tab=PowerButtonCreator.GetTab(PowerTabNames.Kingdoms);
            // Country, settlement, study / land, fleet / events, layers / intervention.
            // Use the same icons as the archive instead of repeating four naval pages.
            foreach(int index in new[]{0,19,1,17,6,28,30,31})
            {
                string id="tides_tool_"+index;
                LM.AddToCurrentLocale(id,"奔流 · "+(index==19?"城市":index==17?"防务":pages[index]));
                LM.AddToCurrentLocale(id+"_description",index==30?"切换七种地图图层":index==31?"选择目标国与入侵地点":index==19?"城市演进、居民与地方治理":index==17?"战略、城防、陆军、载具和补给":index==28?"陆战、海战与历次战报":tips[index]);
                var button=PowerButtonCreator.CreateSimpleButton(id,()=>OpenArchive(index),Badge(index==30?20:index==31?21:index==28?17:LinkArt(index)),tab.transform);
                var before=tab.transform.Find("city_select");
                if(before!=null)button.transform.SetSiblingIndex(before.GetSiblingIndex());
                powers[index]=button;
            }
            tab.sortButtons();tab.recalc();
            for(Transform p=tab.transform;p!=null;p=p.parent)if(p.name=="BottomElementsMover"){bottom=p as RectTransform;break;}
            MakeStrip();
            Debug.Log("[Tides] native archive ready");
        }
        // An ordinary click may arrive between a close and the next window.
        // Don't take the same-window branch when there is no live window.
        static readonly System.Reflection.FieldInfo SelectorField=HarmonyLib.AccessTools.Field(typeof(MapBox),"selected_buttons");
        static bool ReadyWindow(string __0,ref bool __2){
            if(string.IsNullOrEmpty(__0)||World.world==null)return false;
            if(SelectorField!=null){
                var selector=SelectorField.GetValue(World.world);
                if(selector==null||selector is UnityEngine.Object obj&&obj==null){
                    Debug.LogWarning("[Tides] selector unavailable: "+__0);return false;
                }
            }
            if(__0==ArchiveId&&(Config.worldLoading||ReferenceEquals(live,null)||live.archive==null))return false;
            if(__2&&ScrollWindow.getCurrentWindow()==null)__2=false;
            return true;
        }
        void OpenArchive(int page)
        {
            viewShip=-1;
            if(page==31&&!CampaignLive){
                int strongest=-1,value=-1;
                for(int i=0;i<current.Count;i++)if(current[i].Error==null){
                    int weight=current[i].K.getPopulationPeople()+current[i].Army.Total*4;
                    if(weight>value){strongest=i;value=weight;}
                }
                if(strongest>=0)CountryAt(strongest);
            }
            if(page==28&&filedTitle==null)linePage=0;
            var a=SelectedUnit.unit;
            if(Live(a)&&Tracked(a.getID())!=null&&page==6)InspectShip(a.getID(),page);
            else {if(page==12)focusWar=-1;Navigate(page==5?10:page);}
            Reveal();
        }
        void Reveal()
        {
            if(onTrip)CloseTrip(false);
            trail.Clear();HideHint();pending=null;dirty=true;
            if(!ScrollWindow.isCurrentWindow(ArchiveId))ScrollWindow.showWindow(ArchiveId);
        }
        void MakeStrip()
        {
            strip=Child(bottom,"TidesSelection");strip.gameObject.SetActive(false);
            var frame=strip.gameObject.AddComponent<Image>();
            frame.type=Image.Type.Sliced;frame.sprite=inset;frame.color=new Color(.32f,.34f,.27f);
            frame.raycastTarget=false;
            for(int i=0;i<5;i++)
            {
                int slot=i;
                var t=Child(strip,"TidesShortcut");
                var face=t.gameObject.AddComponent<Image>();face.sprite=raised;face.type=Image.Type.Sliced;
                face.color=new Color(.36f,.39f,.30f);
                var b=choices[i]=t.gameObject.AddComponent<Button>();Style(b,face);
                b.onClick.AddListener(()=>Shortcut(slot));
                t.gameObject.AddComponent<TidesHint>().Host=this;
                var icon=Child(t,"Icon");
                badges[i]=icon.gameObject.AddComponent<Image>();badges[i].raycastTarget=false;
                var label=Child(t,"Title");
                var caption=legends[i]=label.gameObject.AddComponent<Text>();
                caption.resizeTextForBestFit=true;caption.resizeTextMinSize=11;caption.resizeTextMaxSize=17;
                caption.supportRichText=false;caption.font=uiFont;caption.color=Paper;caption.fontSize=16;caption.alignment=TextAnchor.MiddleCenter;caption.raycastTarget=false;
            }
        }
        void Shortcut(int slot)
        {
            if(mode<0||slot>=shortcuts[mode].Length)return;
            int page=shortcuts[mode][slot];
            if(mode==3){
                var war=SelectedMetas.selected_war;if(war==null)return;
                focusWar=war.id;showLedger=true;
                if(page==6){
                    int pick=current.FindIndex(e=>e.Error==null&&e.R.Ships.Count>0&&(war.isAttacker(e.K)||war.isDefender(e.K)));
                    if(pick<0)page=12;
                    else {CountryAt(pick);viewShip=-1;}
                }
                Navigate(page);Reveal();return;
            }
            if(mode==0)
            {
                if(!Live(SelectedUnit.unit)||SelectedUnit.unit.getID()!=contextId||Tracked(contextId)==null)return;
                if(page==14){Follow(contextId);return;}
                InspectShip(contextId,page);
            }
            else
            {
                int k=current.FindIndex(z=>z.K.id==contextOwner);
                if(k<0)return;
                if(mode==6&&(!Live(SelectedUnit.unit)||SelectedUnit.unit.getID()!=contextId||SelectedUnit.unit.city==null))return;
                if(mode==4||mode==5)armyFocus=contextId;
                if(page==16)motorPage=Math.Max(0,current[k].R.Motors.FindIndex(v=>v.Driver==contextId)/6);
                CountryAt(k);Navigate(page);viewShip=-1;
                if(mode==1&&page==27)SelectTown(current[k].K.capital?.id??current[k].Hub);
                if(mode==6){civicTown=SelectedUnit.unit.city.id;localPerson=contextId;civicAxis=-1;}
                if(mode==2)
                {
                    SelectTown(contextId);civicAxis=-1;
                    var r=current[k].R;
                    fortPage=Math.Max(0,r.Forts.FindIndex(z=>z.City==contextId)/3);
                    cityPage=Math.Max(0,r.Shops.FindIndex(z=>z.City==contextId)/3);pageOwner=owner;
                }
            }
            Reveal();
        }
        static readonly System.Reflection.FieldInfo AvatarField=HarmonyLib.AccessTools.Field(typeof(UnitWindow),"_avatar_element");
        Image portrait;
        bool oldAspect;
        long portraitId=-1;
        void ClearPortrait()
        {
            if(portrait!=null){portrait.overrideSprite=null;portrait.preserveAspect=oldAspect;}
            portrait=null;portraitId=-1;
        }
        void UnitPortrait(ScrollWindow win)
        {
            if(win==null||AvatarField==null){if(portraitId>=0)ClearPortrait();return;}
            if(portraitId!=contextId||portrait==null||!portrait.isActiveAndEnabled)
            {
                ClearPortrait();
                var window=win.GetComponent<UnitWindow>();if(window==null)return;
                var avatar=AvatarField.GetValue(window) as Component;
                if(avatar==null)return;
                foreach(var img in avatar.GetComponentsInChildren<Image>())
                    if(img.name=="actor_image")
                    {
                        portrait=img;portraitId=contextId;oldAspect=img.preserveAspect;
                        break;
                    }
            }
            if(portrait!=null&&mounted.TryGetValue(contextId,out var rig)&&rig.HP>0){
                portrait.preserveAspect=true;portrait.overrideSprite=MotorSprite(rig,false);return;
            }
            Skin skin;var c=Tracked(contextId);
            if(portrait==null||c==null||!skins.TryGetValue(c.Plan,out skin))return;
            portrait.preserveAspect=true;
            if(portrait.overrideSprite!=skin.Image)portrait.overrideSprite=skin.Image;
        }
        void SelectionBar(ScrollWindow win)
        {
            int next=-1;
            var a=SelectedUnit.unit;
            string id=win!=null?win.screen_id:"";
            if((win==null||id=="unit")&&Live(a)&&a.asset.is_boat&&Tracked(a.getID())!=null)
            {next=0;contextId=a.getID();}
            else if((win==null||id=="unit")&&Live(a)&&a.kingdom!=null&&Soldier(a,a.kingdom))
            {next=Driving(a)?5:4;contextId=a.getID();contextOwner=a.kingdom.id;}
            else if((win==null||id=="unit")&&Live(a)&&a.kingdom!=null&&a.city!=null&&a.is_profession_citizen&&a.isAdult()&&!a.asset.is_boat)
            {next=6;contextId=a.getID();contextOwner=a.kingdom.id;}
            else if(id=="kingdom"&&SelectedMetas.selected_kingdom!=null)
            {next=1;contextOwner=SelectedMetas.selected_kingdom.id;}
            else if(id=="city"&&SelectedMetas.selected_city!=null)
            {
                contextId=SelectedMetas.selected_city.id;
                foreach(var e in current)if(e.K.cities.Contains(SelectedMetas.selected_city)){next=2;contextOwner=e.K.id;break;}
            }
            else if((id=="war"||win!=null&&win.GetComponent<WarWindow>()!=null)&&SelectedMetas.selected_war!=null){next=3;}
            UnitPortrait(next==0||next==5?win:null);
            if(next>0&&next!=3&&!states.ContainsKey(contextOwner))next=-1;
            if(next<0){if(mode>=0)strip.gameObject.SetActive(false);mode=-1;return;}
            bool side=win!=null;
            var host=side?win.transform.Find("Background") as RectTransform:bottom;
            if(host==null){strip.gameObject.SetActive(false);mode=-1;return;}
            // The native previous/next selector owns the footer, including its hit area.
            // Fit one row above the selection title, keeping the moving window's X anchor.
            float width=side?Mathf.Clamp(host.rect.width*2f,360f,600f):520f;
            float top=side?host.InverseTransformPoint(new Vector3(host.position.x,Screen.height,host.position.z)).y-host.rect.yMax:0;
            bool wide=side&&(next==0||next==3)&&top>=55;
            float height=wide?56:54;
            float limit=Screen.height*.063f/Mathf.Max(.01f,Mathf.Abs(host.lossyScale.y));
            float scale=side?Mathf.Clamp(Mathf.Min(top-28,limit)/height,.30f,.5f):.5f;
            Vector2 dock=side?new Vector2(0,Mathf.Min(top-2,height*scale+28)):new Vector2(-Mathf.Max(0,host.rect.width*.5f-153),137);
            if(mode==next&&strip.parent==host&&wide==expanded&&Mathf.Abs(strip.rect.width-width)<.1f&&
                Mathf.Abs(strip.localScale.x-scale)<.001f){
                strip.anchoredPosition=dock;
                UpdateStrip();return;
            }
            mode=next;expanded=wide;stripStamp=-1;strip.SetParent(host,false);strip.SetAsLastSibling();
            strip.anchorMin=strip.anchorMax=new Vector2(.5f,side?1f:.5f);
            strip.pivot=new Vector2(.5f,side?1f:.5f);
            strip.localScale=Vector3.one*scale;
            strip.anchoredPosition=dock;
            strip.sizeDelta=new Vector2(width,height);
            int count=shortcuts[mode].Length;
            float pitch=(width-10)/count;
            for(int i=0;i<choices.Length;i++){
                choices[i].gameObject.SetActive(i<count);
                if(i>=count)continue;
                int key=shortcuts[mode][i];
                var t=choices[i].transform as RectTransform;t.name="Tides/"+pages[key];
                t.sizeDelta=new Vector2(pitch-3,height-10);
                t.anchoredPosition=new Vector2((i-(count-1)*.5f)*pitch,0);
                choices[i].GetComponent<TidesHint>().Message=hints[key];
                choices[i].image.color=i==0?new Color(.24f,.46f,.39f):new Color(.39f,.41f,.33f);
                badges[i].sprite=Badge(LinkArt(key));badges[i].preserveAspect=true;
                badges[i].rectTransform.sizeDelta=new Vector2(31,31);
                badges[i].rectTransform.anchoredPosition=new Vector2(21-pitch*.5f,0);
                legends[i].text=pages[key];legends[i].color=i==0?Gold:Paper;
                legends[i].rectTransform.sizeDelta=new Vector2(pitch-42,height-12);
                legends[i].alignment=TextAnchor.MiddleCenter;
                legends[i].rectTransform.anchoredPosition=new Vector2(15,0);
            }
            UpdateStrip();
            strip.gameObject.SetActive(true);
        }
        bool expanded;
        int stripStamp=-1;
        long stripKey;
        void UpdateStrip()
        {
            if(mode!=3&&mode!=0)return;
            long id=mode==3?SelectedMetas.selected_war.id:contextId;
            if(stripStamp==clock&&stripKey==id)return;
            stripStamp=clock;stripKey=id;
            if(mode==3)
            {
                var j=ReadLog(SelectedMetas.selected_war);
                legends[0].text=expanded?"阵亡 攻 / 守\n"+SelectedMetas.selected_war.getDeadAttackers()+" : "+SelectedMetas.selected_war.getDeadDefenders():"战损";
                if(!expanded)return;
                legends[1].text="制海权\n"+(seaLayer?"图层开启":"查看海区");
                legends[2].text="总览\n各国舰级";
                legends[3].text="舰队\n参战编队";
                return;
            }
            if(!expanded)return;
            var c=Tracked(id);if(c==null)return;
            Skin skin;
            if(skins.TryGetValue(c.Plan,out skin))
            {
                badges[0].sprite=skin.Image;
                badges[0].rectTransform.sizeDelta=new Vector2(34,34);
            }
            var v=c.Ship;
            legends[0].text="舰级\n"+(c.Plan.Hull.Type.Length<=4?c.Plan.Hull.Type:"查看设计");
            legends[1].text="属性\n"+c.Life+"%";
            legends[2].text=c.Range<=0?"武备\n辅助":"武备\n"+v.Ammo+"/"+c.Plan.Ammo;
            legends[3].text="舰队\n"+(v.Retreat?"返港":c.Group==null?"独航":"编队");
            legends[4].text="跟随\n击沉 "+v.Sunk;
        }
        void RefreshNative()
        {
            var win=ScrollWindow.getCurrentWindow();
            SelectionBar(win);Hover();
            if(win==null||win.screen_id!=ArchiveId||!archive.gameObject.activeInHierarchy)
            {visible=false;pending=null;return;}
            // The game's canvas scaler may settle one or more frames AFTER a
            // resolution change. Use its live scale, not a cached screen size.
            var parent=archive.transform.parent.lossyScale;
            if(parent.x<=0||parent.y<=0)return;
            float fit=Mathf.Min(Screen.width/(535f*parent.x),Screen.height/(352f*parent.y));
            float zoom=Mathf.Min(Mathf.Max(1f,2.32f/parent.y),fit);
            if(!visible||Mathf.Abs(archive.transform.localScale.x-zoom)>.001f)
            {
                archive.transform.localScale=Vector3.one*zoom;
                dirty=true;visible=true;
            }
            if(!dirty&&pending==null&&lastPaint==clock)return;
            lastPaint=clock;dirty=false;
            bool pressed=pending!=null;
            var before=pressed&&pending!="desk:back"?Here():null;
            DrawDesk();
            if(pressed){
                if(before!=null&&before.Page!=section&&(section==28||section==29))Chime();
                HideHint();
                if(before!=null)RememberPage(before);
                pending=null;DrawDesk();
            }
            EndDraw();
        }
        void ReleaseArchive()
        {
            if(bubble!=null)Destroy(bubble.gameObject);
            ClearPortrait();if(report!=null)Destroy(report.gameObject);
            if(strip!=null)Destroy(strip.gameObject);
            if(battleAshore!=null)Destroy(battleAshore.gameObject);if(alert!=null)Destroy(alert.gameObject);if(dropSurface!=null)Destroy(dropSurface.gameObject);ResetSeas();
            if(desk!=null)Destroy(desk.gameObject);
            foreach(var b in powers)if(b!=null)Destroy(b.gameObject);
            foreach(var s in medals)if(s!=null){Destroy(s.texture);Destroy(s);}
            if(raised!=null){Destroy(raised.texture);Destroy(raised);}
            if(inset!=null){Destroy(inset.texture);Destroy(inset);}
            if(vista!=null)Destroy(vista);
            if(harbor!=null)Destroy(harbor);
        }
    }
}
