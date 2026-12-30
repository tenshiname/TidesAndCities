using System;
using UnityEngine;
using UnityEngine.UI;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        RectTransform report;
        Text shipName,battleLine,sectorLine;
        Image gauge;
        long watching=-1;
        int lastFrame,reportTick=-1;
        Engagement selectedAction;
        void HideReport()
        {
            watching=-1;reportTick=-1;selectedAction=null;
            if(sectorLine!=null)sectorLine.text="";
            if(report!=null)report.gameObject.SetActive(false);
        }
        void MakeReport()
        {
            var root=bottom.GetComponentInParent<Canvas>().rootCanvas.transform;
            report=Child(root,"TidesBattle");
            report.anchorMin=report.anchorMax=report.pivot=Vector2.one;
            report.sizeDelta=new Vector2(ReportLayout.Width,ReportLayout.Height);
            var face=report.gameObject.AddComponent<Image>();face.sprite=inset;face.type=Image.Type.Sliced;face.color=Sea;
            Text Caption(Transform parent,string id,float x,float y,int width,int height,Color tint)
            {
                var t=Child(parent,id);t.sizeDelta=new Vector2(width,height);t.anchoredPosition=new Vector2(x,y);
                var label=t.gameObject.AddComponent<Text>();label.font=uiFont;label.fontSize=18;
                label.alignment=TextAnchor.MiddleCenter;label.color=tint;label.raycastTarget=false;
                label.resizeTextForBestFit=true;label.resizeTextMinSize=13;label.resizeTextMaxSize=18;
                return label;
            }
            shipName=Caption(report,"Ship",0,82,424,34,Gold);
            sectorLine=Caption(report,"Contact",0,36,424,30,Mint);
            battleLine=Caption(report,"Exchange",0,-11,424,58,Paper);
            var t=Child(report,"Gauge");t.sizeDelta=new Vector2(412,6);t.anchoredPosition=new Vector2(0,57);
            t.gameObject.AddComponent<Image>().color=Ink;
            var bar=Child(t,"Fill");bar.pivot=bar.anchorMin=bar.anchorMax=new Vector2(0,.5f);bar.anchoredPosition=Vector2.zero;
            gauge=bar.gameObject.AddComponent<Image>();
            string[] labels={"换舰","收起","返回","回原位"};
            for(int i=0;i<4;i++)
            {
                int action=i;
                var rect=Child(report,"Control"+i);
                rect.sizeDelta=new Vector2(103,42);rect.anchoredPosition=new Vector2((i-1.5f)*108,-72);
                var image=rect.gameObject.AddComponent<Image>();image.sprite=raised;image.type=Image.Type.Sliced;image.color=i==0?Teal:Slate;
                tripNames[i]=Caption(rect,"Title",0,0,96,38,Paper);
                rect.GetComponentInChildren<Text>().text=labels[i];
                var b=rect.gameObject.AddComponent<Button>();Style(b,image);
                b.onClick.AddListener(()=>TripButton(action));
            }
        }
        bool ReadyToWatch(Contact a)
        {
            Actor actor;
            return actors.TryGetValue(a.Ship.Id,out actor)&&Live(actor);
        }
        float switchAfter;
        void Spectate(Engagement battle,Contact a)
        {
            if(!featured.Contains(battle))featured.Add(battle);
            StartTrip();front=null;ended=false;visitTick=-1;
            switchAfter=Time.unscaledTime+3.5f;
            selectedAction=battle;watching=a.Ship.Id;reportTick=-1;lastFrame=Time.frameCount;
            ReportSize();Follow(watching);
        }
        void NextShip()
        {
            if(selectedAction==null)return;
            var next=selectedAction.Pick(fleet,ReadyToWatch,watching);
            if(next==null){destination=SeaTotals(selectedAction);VisitSite(selectedAction.X,selectedAction.Y,destination,null);}
            else if(next.Ship.Id!=watching)Spectate(selectedAction,next);
        }
        void WatchBattle(){OpenArchive(12);}
        string SideName(long nation)
        {
            Entry e;
            return states.TryGetValue(nation,out e)?e.Name:"#"+nation;
        }
        void ActionList()
        {
            actions.Ranked(focusWar,actionRows);
            const int size=6;
            int total=actionRows.Count,last=Math.Max(0,(total-1)/size);
            actionPage=Math.Min(actionPage,last);
            PrintAt(28,60,780,40,"选择观战   ·   "+total+" 处    /    按近 "+Engagements.Window+" 轮参战舰数排序",Mint,17);
            if(Chip(859,60,45,40,"◀",Slate,Gold))actionPage=Math.Max(0,actionPage-1);
            if(Chip(1050,60,45,40,"▶",Slate,Gold))actionPage=Math.Min(last,actionPage+1);
            PrintAt(910,60,133,40,(actionPage+1)+" / "+(last+1),Paper,16,true);
            if(total==0){
                PrintAt(36,222,1040,80,"当前没有交火中的舰队。可在交战记录中回看战报。",Muted,19,true);
                return;
            }
            for(int i=0;i<size&&i+actionPage*size<total;i++){
                var battle=actionRows[i+actionPage*size];
                var ship=battle.Pick(fleet,ReadyToWatch);
                int y=111+i*88;
                bool main=i==0&&actionPage==0&&battle.Count>=6;
                Block(new Rect(24,y,1071,80),main?Slate:Sea);
                PrintAt(30,y+5,128,35,battle.Count+" 艘",Gold,19,true);
                PrintAt(30,y+40,128,32,battle.Shore?"岸防交火":main?"主战场":battle.Count>=6?"舰队战":"小规模",Mint,14,true);
                PrintAt(172,y+4,698,36,"#"+battle.Id+"   "+SideName(battle.SideA)+"  ×  "+SideName(battle.SideB),Paper,17);
                int age=clock-battle.Last;
                PrintAt(172,y+41,715,31,"海域 ("+battle.X+", "+battle.Y+")     开火 "+battle.Shots+"    命中 "+battle.Hits+
                    "     "+(age==0?"正在交火":age+" 轮前交火"),Muted,15);
                if(ship==null)PrintAt(906,y+15,162,48,"无可跟随舰",Muted,15,true);
                else if(Chip(906,y+15,162,48,"进入观战",Teal,Mint,"battle:"+battle.Id)){
                    Spectate(battle,ship);return;
                }
            }
        }
        void RefreshReport()
        {
            if(watching<0)return;
            if(ScrollWindow.isWindowActive())
            {
                if(report!=null)report.gameObject.SetActive(false);
                lastFrame=Time.frameCount;
                return;
            }
            Actor actor;
            var a=Tracked(watching);
            if(selectedAction==null||!actions.Active.Contains(selectedAction)||drop!=null){HideReport();return;}
            if(!selectedAction.Includes(a)||!actors.TryGetValue(watching,out actor)||!Live(actor)){if(Time.unscaledTime>=switchAfter)NextShip();return;}
            if(Time.frameCount-lastFrame>4&&!MoveCamera.isCameraFollowingUnit(actor)){CloseTrip(false);return;}
            if(report==null)MakeReport();
            if(!report.gameObject.activeSelf)report.gameObject.SetActive(true);
            // Canvas scale can change even while the simulation is paused.
            var area=((RectTransform)report.parent).rect;
            var layout=new ReportLayout(area.width,area.height);
            report.localScale=Vector3.one*layout.Scale;
            report.anchoredPosition=new Vector2(-layout.Right,-layout.Top);
            if(reportTick==clock)return;
            reportTick=clock;
            shipName.text="海战 #"+selectedAction.Id+"    "+a.Ship.CallSign+"    "+a.Plan.Hull.Type+"    "+a.Life+"%";
            gauge.rectTransform.sizeDelta=new Vector2(4.12f*a.Life,6);gauge.color=a.Life<=25?Color.red:a.Life<=55?Gold:Mint;
            int friendly=0,enemy=0,inbound=0;
            foreach(var v in fleet){
                if(v.Sea!=a.Sea||a.Distance(v)>40*40||v.Life<=0||v.Range==0||v.Passengers)continue;
                if(v.Nation==a.Nation)friendly++;else if(Hostile(a.Nation,v.Nation))enemy++;
            }
            foreach(var shot in admiral.Fire.Active)if(shot.Target==watching)inbound++;
            sectorLine.text="沉没 "+selectedAction.Sunk+"  我方 "+friendly+"  /  敌方 "+enemy+"     弹药 "+a.Ship.Ammo+"     来袭 "+inbound;
            string eventLine=a.Ship.Log.Count==0?"等待交火":a.Ship.Log[0];
            string status=a.Group==null?"独立航行":a.Group.Phase;
            if(a.Target!=0&&!a.InFlight)status=a.Hit?"命中 · −"+a.Impact+"%":"未中";
            else if(a.Ship.Cooldown>0&&OarTrace.Early(a.Battery))
                status=(a.Battery==Battery.Ram?"重整":"装填")+" "+a.Ship.Cooldown+" 轮";
            battleLine.text=status+"   "+a.Ship.Task+"\n"+eventLine;
        }
    }
}
