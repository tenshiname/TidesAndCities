using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Tides.Naval {
    public sealed class TidesHint:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
        internal TidesRuntime Host;
        internal string Message;
        public void OnPointerEnter(PointerEventData ev){if(Host!=null)Host.PointAt(this);}
        public void OnPointerExit(PointerEventData ev){if(Host!=null)Host.PointAway(this);}
        void OnDisable(){if(Host!=null)Host.PointAway(this);}
    }
    public sealed partial class TidesRuntime {
        sealed class Bookmark {
            public long Country,Town,Ship,Person,War,Army;
            public int Page,Axis,Fort,Shop,Supply,Roster,Study,Art,Atlas,Plans,Motor,Book,Naval,Weapon,Diary,Guide,Hull;
            public bool Ledger;
            public int Filter;
            public Blueprint Plan;
        }
        readonly List<Bookmark> trail=new List<Bookmark>();
        Bookmark Here()=>new Bookmark{Country=owner,Town=civicTown,Ship=viewShip,Person=localPerson,War=focusWar,Army=armyFocus,
            Page=section,Axis=civicAxis,Fort=fortPage,Shop=cityPage,Supply=supplyPage,Roster=rosterPage,Study=focus,Art=artFocus,
            Atlas=atlas,Plans=planPage,Motor=motorPage,Book=bookPage,Naval=actionPage,Weapon=pin,Diary=linePage,Guide=guidePage,
            Ledger=showLedger,Filter=filter,Plan=draft,Hull=hullIndex};
        void RememberPage(Bookmark b){
            if(b.Page==section&&b.Country==owner&&b.Town==civicTown&&b.Ship==viewShip&&b.Person==localPerson&&
               b.Army==armyFocus&&b.Axis==civicAxis&&b.Ledger==showLedger)return;
            if(trail.Count>=32)trail.RemoveAt(0);
            trail.Add(b);
        }
        void RestorePage(Bookmark b){
            int index=current.FindIndex(e=>e.Error==null&&e.K.id==b.Country);
            if(index<0){Navigate(28);return;}
            CountryAt(index);var r=current[index].R;
            bool same=b.Town>=0&&r.DistrictLife(b.Town)!=null;
            SelectTown(same?b.Town:-1);localPerson=same?b.Person:-1;civicAxis=same?b.Axis:-1;
            armyFocus=b.Army;focusWar=b.War;
            viewShip=-1;
            if(b.Ship>=0&&Tracked(b.Ship)?.Nation==b.Country)InspectShip(b.Ship,b.Page);
            else Navigate(b.Ship>=0?6:b.Page);
            fortPage=b.Fort;pageOwner=owner;cityPage=b.Shop;supplyPage=b.Supply;rosterPage=b.Roster;focus=b.Study;
            artFocus=b.Art;atlas=b.Atlas;planPage=b.Plans;motorPage=b.Motor;bookPage=b.Book;actionPage=b.Naval;
            pin=b.Weapon;linePage=b.Diary;guidePage=b.Guide;showLedger=b.Ledger;filter=b.Filter;
            if(section==5&&viewShip<0){draft=b.Plan;hullIndex=b.Hull;navyOwner=owner;}
        }
        void BackOne(){
            if(section==28&&filedTitle!=null){filedTitle=null;dirty=true;return;}
            if(trail.Count==0){ScrollWindow.getCurrentWindow()?.clickBack();return;}
            int last=trail.Count-1;var b=trail[last];trail.RemoveAt(last);RestorePage(b);
        }
        static readonly string[] hints={
            "人口、国库与治理",
            "研究路线与城市普及",
            "种族特长与实践","从工坊进入农工页",
            "点防线定位，点城名查看建设",
            "舰级设计与实装","在役舰船与战历",
            "开关舰船标记与血条","舰体、航速与损伤",
            "按编号查看武器","各国已定型舰级",
            "海区、封锁与舰队","按参战规模选战场",
            "本舰近期战斗","跟随此舰","兵种、装备与战绩",
            "乘员与服役状态","战略、城防与军需",
            "点城名查看当地生产","城市近况与需求",
            "施工与战后修复","职业与日常活动",
            "粮食、器件与人口余量","商队、供需与受阻路线",
            "迁徙原因与去向","住房与家庭",
            "跨文化技术传播","税收、救济与忠诚",
            "战场与事件回顾","操作指引"};
        string Hint(string key,string label){
            if(key=="home:atlas")return "切换地图图层";
            if(key!=null&&key.StartsWith("layer:")&&int.TryParse(key.Substring(6),out int kind))return layerNote[kind];
            if(key=="desk:back")return trail.Count==0?"关闭档案":"返回上页";
            if(key=="city:locate")return "定位城市，回原位可还原镜头";
            if(key=="city:prev"||key=="city:next")return "切换城市";
            if(key=="trade:map")return "虚线连接交易双方";
            if(key=="production:detail")return "收支与库存";
            if(key=="shop:locate")return "定位工坊";
            if(key=="production:shop")return hints[3];
            if(key=="production:supply")return hints[18];
            if(key!=null&&key.StartsWith("wall:locate:"))return hints[4];
            if(key=="guide")return hints[29];
            if(key=="markers")return hints[7];
            if(key=="updates")return "开关世界提示，保留纪事";
            if(key!=null&&(key.StartsWith("main:")||key.StartsWith("town:")||key.StartsWith("study:")||key.StartsWith("defence:"))
                &&int.TryParse(key.Substring(key.IndexOf(':')+1),out int n)&&n>=0&&n<hints.Length)return hints[n];
            if(label=="◀"||label=="▶")return label=="◀"?"上一项":"下一项";
            return null;
        }
        TidesHint hovered;
        RectTransform bubble;
        Text explanation;
        float hintStart;
        internal void PointAt(TidesHint t){HideHint();hovered=t;hintStart=Time.unscaledTime;}
        internal void PointAway(TidesHint t){if(hovered==t)HideHint();}
        void HideHint(){hovered=null;if(bubble!=null)bubble.gameObject.SetActive(false);}
        void Hover(){
            if(hovered==null||!hovered.isActiveAndEnabled||string.IsNullOrEmpty(hovered.Message)){if(bubble!=null&&bubble.gameObject.activeSelf)HideHint();return;}
            if(Time.unscaledTime-hintStart<.34f)return;
            if(bubble==null){
                bubble=Child(bottom.GetComponentInParent<Canvas>().rootCanvas.transform,"TidesHint");
                var img=bubble.gameObject.AddComponent<Image>();img.sprite=inset;img.type=Image.Type.Sliced;img.color=Ink;img.raycastTarget=false;
                explanation=Child(bubble,"Description").gameObject.AddComponent<Text>();
                explanation.font=uiFont;explanation.fontSize=18;explanation.color=Paper;explanation.raycastTarget=false;
                explanation.alignment=TextAnchor.MiddleCenter;explanation.resizeTextForBestFit=true;explanation.resizeTextMinSize=14;explanation.resizeTextMaxSize=18;
            }
            // Keep tips in the same sorting canvas as their button, above its text.
            var parent=(RectTransform)hovered.transform.parent;
            if(bubble.parent!=parent)bubble.SetParent(parent,false);
            var r=(RectTransform)hovered.transform;
            var pos=r.TransformPoint(r.rect.center);
            float s=Mathf.Min(Mathf.Max(1.05f,Screen.height/850f),Screen.width/435f);
            float w=200*s,h=38*s;
            bubble.sizeDelta=new Vector2(400,76);bubble.localScale=Vector3.one*(s/Mathf.Max(.01f,Mathf.Abs(parent.lossyScale.y)));
            explanation.rectTransform.sizeDelta=new Vector2(370,62);
            explanation.text=hovered.Message;
            float pad=r.rect.height*Mathf.Abs(r.lossyScale.y)*.5f+6;
            bubble.position=new Vector3(Mathf.Clamp(pos.x,w+6,Screen.width-w-6),pos.y+(pos.y>Screen.height*.5f?-1:1)*(h+pad),pos.z);
            if(!bubble.gameObject.activeSelf){bubble.SetAsLastSibling();bubble.gameObject.SetActive(true);}
        }
    }
}