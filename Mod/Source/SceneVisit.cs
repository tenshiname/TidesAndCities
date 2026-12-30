using System;
using UnityEngine;
using UnityEngine.UI;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        bool routeView,quietButtons;
        Vector2 routeFrom,routeEnd;
        float lastButton=-10;
        void Chime(){
            if(quietButtons||Time.unscaledTime-lastButton<.6f)return;
            lastButton=Time.unscaledTime;
            try{MusicBox.playSoundUI("event:/SFX/UI/WindowWhoosh");}
            catch(Exception){quietButtons=true;}
        }
        void VisitRoute(TradeNode seller,TradeNode buyer,Consignment job){
            int x=(seller.X+buyer.X)/2,y=(seller.Y+buyer.Y)/2;
            VisitSite(x,y,seller.Name+" → "+buyer.Name,null);
            routeFrom=new Vector2(seller.X+.5f,seller.Y+.5f);routeEnd=new Vector2(buyer.X+.5f,buyer.Y+.5f);
            routeView=true;CenterTrip();
        }
        void DrawVisits(float scale){
            if(!uiBoot||medals[0]==null||scale<2)return;
            float bob=Mathf.Sin(Time.unscaledTime*3)*.16f;
            float s=Mathf.Clamp(1.7f/scale,.05f,.18f);
            if(onTrip&&watching<0){
                if(routeView){
                    for(int i=0;i<24;i++){
                        var pos=Vector2.Lerp(routeFrom,routeEnd,(i+Time.unscaledTime%1)/24f);
                        Dot(pos.x,pos.y,Mathf.Clamp(4/scale,.1f,.45f),Gold);
                    }
                    effects.Put(sceneRoot,"EffectsTop",medals[16],routeFrom.x,routeFrom.y+2+bob,0,Color.white,s,s);
                    effects.Put(sceneRoot,"EffectsTop",medals[15],routeEnd.x,routeEnd.y+2+bob,0,Color.white,s,s);
                }else if(front==null){
                    float x=visitX+.5f,y=visitY+.5f;
                    for(int j=0;j<8;j++){
                        float angle=j*Mathf.PI*.25f;
                        Dot(x+(1.4f+bob)*Mathf.Cos(angle),y+(1.4f+bob)*Mathf.Sin(angle),.16f,Gold);
                    }
                }
                return;
            }
            if(!overlay||scale<5)return;
            int drawn=0;
            foreach(var n in diary.Lines){
                if(clock-n.Tick>8||drawn>=4)break;
                if(n.Action!=0||!bounds.Contains(new Vector2(n.X,n.Y)))continue;
                effects.Put(sceneRoot,"EffectsTop",medals[stamps[(int)n.Kind]],n.X+.5f,n.Y+3+bob,0,Color.white,s,s);
                drawn++;
            }
        }
        bool onTrip,smallReport,otherSide,ended;
        int visitX,visitY,visitTick;
        Vector3 returnPoint;
        float returnZoom,tripZoom;
        MoveCamera moveView;
        string destination;
        Front front;
        readonly Text[] tripNames=new Text[4];
        void StartTrip(){
            if(onTrip)return;
            var cam=Camera.main;if(cam==null)return;
            if(moveView==null)moveView=UnityEngine.Object.FindObjectOfType<MoveCamera>();
            returnPoint=cam.transform.position;returnZoom=cam.orthographicSize;
            filedTitle=null;glide=false;tripZoom=0;onTrip=true;smallReport=otherSide=ended=false;
            if(report==null)MakeReport();
            ReportSize();
        }
        void CloseTrip(bool restore){
            bool active=onTrip;
            routeView=false;onTrip=false;front=null;destination=null;HideReport();
            if(!active||Config.worldLoading||World.world==null)return;
            MoveCamera.clearFocusUnitOnly();
            if(!restore)return;
            if(Camera.main!=null)Camera.main.transform.position=returnPoint;
            if(moveView!=null)moveView.forceZoom(returnZoom);
            else if(Camera.main!=null)Camera.main.orthographicSize=returnZoom;
        }
        void ReportSize(){
            if(report==null)return;
            report.sizeDelta=new Vector2(ReportLayout.Width,smallReport?66:ReportLayout.Height);
            shipName.gameObject.SetActive(!smallReport);sectorLine.gameObject.SetActive(!smallReport);
            battleLine.gameObject.SetActive(!smallReport);gauge.transform.parent.gameObject.SetActive(!smallReport);
            for(int i=0;i<4;i++)((RectTransform)tripNames[i].transform.parent).anchoredPosition=new Vector2((i-1.5f)*108,smallReport?0:-72);
            tripNames[0].text=ended?"看战报":front!=null?(front.Siege?"看城心":"换一方"):watching>=0?"换舰":"再定位";
            tripNames[1].text=smallReport?"展开":"收起";
            tripNames[2].text="返回";tripNames[3].text="回原位";
        }
        void TripButton(int n){
            if(!onTrip)return;
            if(n>=2){CloseTrip(n==3);return;}
            if(n==1){smallReport=!smallReport;ReportSize();return;}
            if(ended){
                if(front!=null)FileReport(FrontName(front),Totals(front),front.First,front.Last,front.X,front.Y,front.Id);
                else if(filedTitle==null)FileReport("海战战报",destination,clock,clock,visitX,visitY,0);
                CloseTrip(false);OpenArchive(28);return;
            }
            if(watching>=0){NextShip();return;}
            otherSide=!otherSide;
            if(front!=null&&front.Siege)tripNames[0].text=otherSide?"看破口":"看城心";
            CenterTrip();
        }
        void CenterTrip(bool resetScale=true){
            int x=visitX,y=visitY;
            if(front!=null){
                x=front.X;y=front.Y;
                if(front.Siege&&otherSide&&tradingSites.TryGetValue(front.City,out var tile)){x=tile.x;y=tile.y;}
                if(!front.Siege){
                    var person=World.world.units.get(otherSide?front.UnitB:front.UnitA);
                    if(Live(person)){x=person.current_tile.x;y=person.current_tile.y;}
                }
            }
            if(!resetScale&&Camera.main!=null){
                var pos=Camera.main.transform.position;
                var next=new Vector3(x+.5f,y+.5f,pos.z);
                float d=Vector3.Distance(pos,next);
                if(d>Mathf.Max(2f,Camera.main.orthographicSize*.28f)&&Time.unscaledTime>=holdView){
                    glideTo=next;glide=true;holdView=Time.unscaledTime+1.8f;
                }
                return;
            }
            glide=false;holdView=Time.unscaledTime+2;MoveCamera.clearFocusUnitOnly();
            if(Camera.main!=null){
                var cam=Camera.main;
                cam.transform.position=new Vector3(x+.5f,y+.5f,cam.transform.position.z);
                if(resetScale&&moveView!=null){
                    var d=routeEnd-routeFrom;
                    float span=Mathf.Max(Mathf.Abs(d.x)/Mathf.Max(cam.aspect,.1f),Mathf.Abs(d.y));
                    moveView.forceZoom(routeView?Mathf.Max(16,span*.78f+6):front==null?16f:12f);
                }
            }
        }
        void VisitSite(int x,int y,string label,Front f){
            if(Tile(x,y)==null||Camera.main==null)return;
            StartTrip();routeView=false;HideReport();front=f;destination=label;ended=false;
            visitX=x;visitY=y;visitTick=-1;otherSide=false;smallReport=false;
            ScrollWindow.moveAllToRightAndRemove(false);ReportSize();CenterTrip();
        }
        void VisitCity(Entry e,long city){
            foreach(var c in e.K.cities)if(c.id==city){
                var t=c.getTile();if(t==null)return;
                string desc=c.name+"  ·  "+c.getPopulationPeople()+" 人";
                var town=e.R.DistrictLife(city);
                if(town!=null)desc+="  ·  "+TownLife.Form[town.Era()-1];
                VisitSite(t.x,t.y,desc,null);return;
            }
        }
        void VisitWall(Entry e,Fort f){
            foreach(var v in diary.Active)if(v.Siege&&v.City==f.City&&v.A==e.R.Owner){
                VisitSite(v.X,v.Y,FrontName(v),v);return;
            }
            int x=f.X,y=f.Y;
            if(f.Cells.Length>0){
                var cell=f.Cells[0];
                foreach(var c in f.Cells)if(f.Tier[c.Part]>0&&f.Hp[c.Part]==0){cell=c;break;}else if(c.Gate)cell=c;
                x=cell.X;y=cell.Y;
            }
            VisitSite(x,y,TownName(e,f.City)+" · "+f.LineName(),null);
        }
        void VisitNote(DispatchNote n){
            if(n.Action<0){
                var b=actions.Active.Find(t=>t.Id==-n.Action);
                if(b!=null){
                    var a=b.Pick(fleet,ReadyToWatch);
                    if(a!=null){Spectate(b,a);return;}
                }
            }
            var v=n.Action>0?diary.Active.Find(t=>t.Id==n.Action):null;
            VisitSite(v?.X??n.X,v?.Y??n.Y,n.Text,v);
        }
        void TripLayout(){
            if(!report.gameObject.activeSelf)report.gameObject.SetActive(true);
            var area=((RectTransform)report.parent).rect;
            var layout=new ReportLayout(area.width,area.height);
            report.localScale=Vector3.one*layout.Scale;
            report.anchoredPosition=new Vector2(-layout.Right,-layout.Top);
        }
        bool glide;float holdView;Vector3 glideTo;
        void VisitUpdate(){
            if(!onTrip)return;
            if(drop!=null||planting){CloseTrip(false);return;}
            if(ScrollWindow.isWindowActive()){report.gameObject.SetActive(false);lastFrame=Time.frameCount;return;}
            TripLayout();
            if(glide&&front!=null&&!ended&&Camera.main!=null){
                var cam=Camera.main;var pos=cam.transform.position;
                cam.transform.position=Vector3.MoveTowards(pos,glideTo,Mathf.Max(6,cam.orthographicSize)*Time.unscaledDeltaTime);
                if(Vector3.Distance(cam.transform.position,glideTo)<.1f)glide=false;
            }
            // Apply the wheel relative to the prior user target, not the tracking default.
            if(moveView!=null&&Camera.main!=null){
                float wheel=Input.mouseScrollDelta.y;
                if(Mathf.Abs(wheel)>.001f){
                    float previous=tripZoom>0?tripZoom:Camera.main.orthographicSize;
                    tripZoom=Mathf.Clamp(previous*Mathf.Pow(.84f,wheel),2.5f,Mathf.Max(80f,MapBox.width*.55f));
                    moveView.forceZoom(tripZoom);
                }
            }
            if(watching>=0){
                if(selectedAction==null||!actions.Active.Contains(selectedAction)){
                    destination=selectedAction==null?"海战结束":SeaTotals(selectedAction);
                    if(selectedAction!=null)FileReport("海战 #"+selectedAction.Id,destination,selectedAction.Last,clock,
                        selectedAction.X,selectedAction.Y,-selectedAction.Id);
                    watching=-1;selectedAction=null;ended=true;MoveCamera.clearFocusUnitOnly();ReportSize();
                }else{RefreshReport();return;}
            }
            if(visitTick==clock)return;
            visitTick=clock;
            if(front!=null){
                if(!diary.Active.Contains(front)){ended=true;ReportSize();}
                else CenterTrip(false);
            }
            if(routeView){
                shipName.text=destination;sectorLine.text="集市为发货地，房屋为收货地";
                battleLine.text="虚线仅表示交易方向，不代表实际航迹。";
                gauge.rectTransform.sizeDelta=new Vector2(412,6);gauge.color=Mint;return;
            }
            shipName.text=destination;sectorLine.text=ended?"交锋结束 · 战报已归档":front!=null?front.Stage+"  ·  第 "+(clock-front.First+1)+" 轮":"地图位置  "+visitX+", "+visitY;
            gauge.rectTransform.sizeDelta=new Vector2(412,6);gauge.color=ended?Gold:Mint;
            battleLine.text=front==null?"返回：留在现场\n回原位：恢复原镜头":Totals(front)+"\n"+(front.Siege?"城墙损失 "+front.Damage+" 结构":"当前视角 · "+SideName(otherSide?front.B:front.A));
        }
    }
}