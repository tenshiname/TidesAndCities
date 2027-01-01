using System;
using System.Collections.Generic;
using UnityEngine;
using NeoModLoader.General;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        readonly WorldDiary diary=new WorldDiary();
        readonly Dictionary<long,int> erasSeen=new Dictionary<long,int>();
        sealed class TownStamp { public int Era,People,Flow,Goods; public bool Hungry; }
        readonly Dictionary<long,TownStamp> surveyed=new Dictionary<long,TownStamp>();
        readonly HashSet<string> hullsSeen=new HashSet<string>();
        readonly List<Engagement> featured=new List<Engagement>();
        WorldLogAsset dispatchAsset;
        int linePage,guidePage;
        float nextTip;
        bool scanned,newsOn=true,logUnavailable;
        void ClearDiary(){
            routeBook=-1;hostWar=null;CancelLanding();expeditionNote="";
            reading.Clear();detailsOn=false;
            diary.Clear();featured.Clear();erasSeen.Clear();surveyed.Clear();hullsSeen.Clear();scanned=false;
            filter=linePage=guidePage=0;nextTip=0;trail.Clear();CloseTrip(false);HideHint();
        }
        void PublishNote(DispatchNote n){
            if(logUnavailable||n==null||!newsOn)return;
            try{
                if(dispatchAsset==null){
                    const string key="tides_dispatch";
                    dispatchAsset=AssetManager.world_log_library.get(key);
                    if(dispatchAsset==null){
                        var sample=WorldLogLibrary.city_new;
                        dispatchAsset=new WorldLogAsset{id=key,group=sample.group,locale_id=key,
                            path_icon="ui/Icons/iconInspiration",color=sample.color,
                            text_replacer=(WorldLogMessage msg,ref string s)=>{s=msg.special1;}};
                        AssetManager.world_log_library.add(dispatchAsset);
                    }
                    LM.AddToCurrentLocale(dispatchAsset.getLocaleID(),"世界纪事");
                }
                var msg=new WorldLogMessage(dispatchAsset,n.Text,null,null);
                msg.location=new Vector2Int(n.X,n.Y);
                msg.add();
            }catch(Exception ex){
                logUnavailable=true;
                Debug.LogWarning("[Tides] world log unavailable: "+ex.Message);
            }
        }
        void NoteWall(Fort f,WallCell c,int amount,bool breach,long side){
            if(f.City<0)return;
            long nation=-1;
            foreach(var e in current)if(e.Error==null&&e.R.Forts.Contains(f)){nation=e.R.Owner;break;}
            var v=diary.Hit(clock,nation,side,f.City,c.X,c.Y,0,0,amount,breach);
            if(v!=null&&v.NameA==null)FrontName(v);
            if(CampaignLive&&hostWar.Goal==f.City){hostWar.Damage+=amount;if(breach)hostWar.Breaks++;}
            if(v!=null&&breach)diary.Add(clock,NewsKind.Breach,nation,f.City,c.X,c.Y,FrontName(v)+" · 防线被击穿",v.Id);
        }
        string FrontName(Front f){
            f.NameA=f.NameA??SideName(f.A);f.NameB=f.NameB??SideName(f.B);
            if(!f.Siege)return f.NameA+" 与 "+f.NameB+" 交战";
            if(f.Town!=null)return f.Town;
            return f.Town=FortTitle(f);
        }
        string FortTitle(Front f){
            return (states.TryGetValue(f.A,out var e)?TownName(e,f.City):"边境")+"攻城战";
        }
        string Totals(Front f){return f.Siege?"城墙受击 "+f.Blows+" 次 · 破口 "+f.Breaches+" 处":f.Orders>0?"士气  "+f.Formation+"   交锋 "+f.Blows+" 次":"交锋 "+f.Blows+" 次 · 迂回 "+f.Flanks+" · 撤离 "+f.Retreats;}
        string SeaTotals(Engagement b){return "海战 #"+b.Id+" · 开火 "+b.Shots+" 次 · 命中 "+b.Hits+" 次 · 沉没 "+b.Sunk+" 艘";}
        void RecordNews(){
            for(int i=diary.Active.Count-1;i>=0;i--){
                var f=diary.Active[i];
                if(f.NameA==null)FrontName(f);
                if(clock-f.Last>WorldDiary.Quiet){
                    if(f.Announced){
                        var sheet=Sheet(f);
                        diary.Add(clock,NewsKind.Result,f.A,f.City,f.X,f.Y,sheet.Title+" · 伤亡 "+sheet.A+" : "+sheet.B,f.Id);
                        diary.Lines[0].Sheet=sheet;
                        var war=Conflict(f.A,f.B);
                        if(war!=null){var j=ReadLog(war);Remember(j.Rows,sheet.Title+" · 伤亡 "+sheet.A+" : "+sheet.B+"   "+sheet.Summary,24);changedWars.Add(war);}
                    }
                    diary.Active.RemoveAt(i);
                }else if(!f.Announced&&(f.Siege||f.Blows>=5||f.LossA.Killed+f.LossB.Killed>0)){
                    f.Announced=true;
                    diary.Add(clock,f.Siege?NewsKind.Siege:NewsKind.Field,f.A,f.City,f.X,f.Y,FrontName(f),f.Id);
                }
            }
            for(int i=featured.Count-1;i>=0;i--){
                var b=featured[i];if(actions.Active.Contains(b))continue;
                diary.Add(clock,NewsKind.Result,b.SideA,-1,b.X,b.Y,SeaTotals(b),-b.Id);diary.Lines[0].Sheet=Sheet(b);
                featured.RemoveAt(i);
            }
            foreach(var b in actions.Active)if(b.Count>=6&&!featured.Contains(b)){
                featured.Add(b);b.NameA=SideName(b.SideA);b.NameB=SideName(b.SideB);
                diary.Add(clock,NewsKind.Fleet,b.SideA,-1,b.X,b.Y,SideName(b.SideA)+" 与 "+SideName(b.SideB)+" 爆发舰队会战",-b.Id);
            }
            if(!scanned)foreach(var v in fleet)hullsSeen.Add(v.Plan.Hull.Type);
            foreach(var e in current)if(e.Error==null){
                var r=e.R;int era=r.NationalEra();
                if(erasSeen.TryGetValue(r.Owner,out int old)&&era>old&&tradingSites.TryGetValue(e.Hub,out var seat))
                    diary.Add(clock,NewsKind.Era,r.Owner,e.Hub,seat.x,seat.y,e.Name+" 进入"+Knowledge.Ages[era-1]+"时代");
                erasSeen[r.Owner]=Math.Max(era,old);
                if(scanned&&clock%4!=0)continue;
                foreach(var t in r.Towns){
                    if(!tradeNodes.TryGetValue(t.City,out var city)||city.Realm!=r)continue;
                    int lv=t.Era(),flow=t.Migration.Left,goods=t.Market.Sales;
                    bool hungry=city.Population>=10&&city.Food<Production.EmergencyFloor(city.Population,t);
                    void Log(NewsKind kind,string desc)=>diary.Add(clock,kind,r.Owner,t.City,city.X,city.Y,city.Name+" · "+desc);
                    if(!surveyed.TryGetValue(t.City,out var h)){
                        surveyed[t.City]=h=new TownStamp{People=city.Population,Flow=flow,Goods=goods,Era=lv,Hungry=hungry};
                    }
                    if(lv>h.Era)Log(NewsKind.City,"发展为"+TownLife.Form[lv-1]);
                    if(hungry&&!h.Hungry)Log(NewsKind.Hunger,t.Survey.Blockade?"封锁下发生粮荒":"粮食储备告急");
                    if(city.Population/100>h.People/100)Log(NewsKind.People,"人口突破 "+city.Population/100*100);
                    if(flow>=h.Flow+5){Log(NewsKind.Exodus,"已有 "+flow+" 名居民迁出");h.Flow=flow;}
                    if(goods/10>h.Goods/10)Log(NewsKind.Trade,"已交付 "+goods+" 批商货");
                    h.Era=Math.Max(lv,h.Era);h.Hungry=hungry;h.People=Math.Max(h.People,city.Population);h.Goods=goods;
                }
            }
            scanned=true;
            if(clock%120==0){
                expired.Clear();foreach(var id in surveyed.Keys)if(!tradingSites.ContainsKey(id))expired.Add(id);
                foreach(var id in expired)surveyed.Remove(id);
                expired.Clear();foreach(var id in erasSeen.Keys)if(!states.ContainsKey(id))expired.Add(id);
                foreach(var id in expired)erasSeen.Remove(id);
            }
            if(newsOn&&Time.unscaledTime>=nextTip){
                var note=diary.Pop(clock);
                if(note!=null){PublishNote(note);nextTip=Time.unscaledTime+3f;}
            }
        }
    }
}