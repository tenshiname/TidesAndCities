using System;
using System.Collections.Generic;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        readonly List<DispatchNote> reading=new List<DispatchNote>();
        int filter;
        static readonly string[] kinds={"时代","城市","粮荒","迁徙","下水","海战","陆战","攻城","破口","战报","人口","贸易","战役"};
        static readonly int[] stamps={1,15,11,19,5,6,18,4,9,17,15,16,21};
        static readonly string[] filters={"全部","战场","民生","战报","陆战"};
        string filedTitle,filedSummary;
        int filedStart,filedEnd,filedX,filedY,filedId;long filedRealm;
        void FileReport(string title,string summary,int start,int end,int x,int y,int action,long nation=-1){
            filedSheet=Lookup(action);
            if(filedSheet!=null){title=filedSheet.Title;summary=filedSheet.Summary;start=filedSheet.Start;end=filedSheet.End;}
            filedTitle=title;filedSummary=summary;filedStart=start;filedEnd=end;filedX=x;filedY=y;filedId=action;filedRealm=nation;
            filter=3;linePage=0;dirty=true;
        }
        void FiledBattle(){
            Emblem(39,35,68,17);PrintAt(126,33,920,54,filedTitle,Gold,23);
            PrintAt(127,97,920,40,"战场  "+filedX+", "+filedY+"       第 "+filedStart+" 至 "+filedEnd+" 轮",Muted,17);
            Block(new Rect(24,155,1083,113),Sea);
            PrintAt(56,164,1009,91,filedSummary,Paper,20);
            int y=283;
            if(filedSheet!=null)LossBars(filedSheet);
            else foreach(var n in diary.Lines){
                if(filedId!=0?n.Action!=filedId:filedRealm<0||n.Nation!=filedRealm||n.Tick<filedStart)continue;
                PrintAt(52,y,1012,54,"第 "+n.Tick+" 轮    "+n.Text,Paper,16);
                y+=58;if(y>475)break;
            }
            if(Chip(44,543,332,60,"全部战报",Slate,Paper,"reports:all")){filedTitle=null;filter=3;linePage=0;dirty=true;}
            if(Chip(398,543,335,60,"前往战场",Teal,Mint,"reports:site"))VisitSite(filedX,filedY,filedTitle,null);
            if(Chip(754,543,332,60,"继续观察世界",Slate,Gold,"reports:close"))ScrollWindow.moveAllToRightAndRemove(false);
        }
        void DiaryPanel(){
            if(filedTitle!=null){FiledBattle();return;}
            for(int j=0;j<filters.Length;j++)
                if(Chip(18+j*86,6,80,42,filters[j],filter==j?Teal:Slate,filter==j?Gold:Paper,"filter:"+j)){filter=j;linePage=0;}
            if(Chip(810,6,157,42,newsOn?"提示 · 开":"提示 · 关",Slate,newsOn?Mint:Muted,"updates"))newsOn=!newsOn;
            if(Chip(971,6,147,42,overlay?"标记 · 开":"标记 · 关",Slate,overlay?Mint:Muted,"markers"))Navigate(7);
            if(Chip(448,6,146,42,"海战实况",Teal,Paper,"all:naval"))GoDesk(12);
            if(Chip(609,6,163,42,"战场地图",Slate,Gold,"all:chart"))GoDesk(30);
            reading.Clear();
            if(filter==4){
                foreach(var f in diary.Active)if(f.Announced)
                    reading.Add(new DispatchNote{Kind=f.Siege?NewsKind.Siege:NewsKind.Field,Tick=f.Last,Action=f.Id,City=f.City,
                        Nation=f.A,X=f.X,Y=f.Y,Text=FrontName(f)+" · "+f.Stage+" · 伤亡 "+f.LossA.Total+" : "+f.LossB.Total});
                reading.Sort((a,b)=>diary.Active.Find(v=>v.Id==b.Action).Blows.CompareTo(diary.Active.Find(v=>v.Id==a.Action).Blows));
            }else foreach(var n in diary.Lines){
                if(filter==1&&(n.Action==0||n.Kind==NewsKind.Result))continue;
                if(filter==2&&n.Action!=0||filter==3&&n.Kind!=NewsKind.Result)continue;
                reading.Add(n);
            }
            int count=Math.Max(1,(reading.Count+5)/6);
            linePage=Math.Min(count-1,linePage);
            PrintAt(24,65,820,36,"本次世界记录   ·   "+reading.Count+" 条     当前海战 "+actions.Active.Count+" 处   陆上接敌 "+diary.Active.Count+" 处",Gold,17);
            if(Chip(899,63,46,37,"◀",Slate,Gold))linePage=Math.Max(0,linePage-1);
            PrintAt(950,63,113,37,(linePage+1)+" / "+count,Paper,16,true);
            if(Chip(1069,63,46,37,"▶",Slate,Gold))linePage=Math.Min(count-1,linePage+1);
            if(reading.Count==0){
                Block(new Rect(20,119,1096,438),Sea);Emblem(529,190,80,17);
                PrintAt(70,293,990,50,"这里还没有"+(filter==0?"新的事件":filters[filter]+"记录"),Gold,21,true);
                PrintAt(70,354,990,46,"暂无纪事",Paper,17,true);
                if(Chip(438,432,262,51,"了解如何观察世界",Teal,Mint,"learn"))GoDesk(29);
            }
            for(int i=0;i<6&&i+linePage*6<reading.Count;i++){
                var n=reading[i+linePage*6];int y=113+i*80;
                bool active=n.Action>0?diary.Active.Exists(v=>v.Id==n.Action):n.Action<0&&actions.Active.Exists(b=>b.Id==-n.Action);
                Block(new Rect(18,y,1100,73),Sea);
                Emblem(36,y+15,42,stamps[(int)n.Kind]);
                PrintAt(91,y+6,92,31,kinds[(int)n.Kind],active?Gold:Mint,17);
                PrintAt(91,y+37,137,29,Math.Max(0,clock-n.Tick)+" 轮前",Muted,14);
                PrintAt(229,y+6,579,33,n.Text,Paper,18);
                PrintAt(229,y+38,540,28,"位置  "+n.X+", "+n.Y+(n.Times>1?"    合并 "+n.Times+" 条":"")+(active?"     正在交战":""),active?Gold:Muted,14);
                if(n.Kind==NewsKind.Result||active){
                    if(Chip(810,y+14,119,45,"读战报",Teal,Paper,"detail:result:"+n.Tick+":"+n.Action))
                        FileReport("战报 · "+SideName(n.Nation),n.Text,n.Tick,n.Tick,n.X,n.Y,n.Action,n.Nation);
                }else if(n.City>=0&&states.TryGetValue(n.Nation,out var e)&&e.Error==null&&e.R.DistrictLife(n.City)!=null){
                    if(Chip(810,y+14,119,45,"查城市",Slate,Paper,"detail:"+n.Tick+":"+n.City))
                        OpenTown(e,n.City,n.Kind==NewsKind.Hunger?22:n.Kind==NewsKind.Trade?23:n.Kind==NewsKind.Exodus?24:n.Action>0?4:19);
                }
                if(Chip(941,y+14,155,45,active?"进入观战":"前往现场",active?Teal:Slate,active?Gold:Mint,
                    "visit:"+n.Tick+":"+n.Action+":"+n.City+":"+n.Kind+":"+n.Nation)){VisitNote(n);return;}
            }
            PrintAt(34,602,1070,38,"本次读档最近 64 条 · 定位至事发地",Muted,15,true);
        }
        static readonly string[] subjects={"初次游玩","文明与科技","生产与商贸","城防与陆战","海军与海战","地图与纪事"};
        static readonly string[,] lessons={
            {"入口","选中王国或城市，在窗口上方打开档案。","定位","点城名定位，左右箭头换城。","导航","悬停看提示，左上返回，右上关闭。"},
            {"普及","城市推广新技术需要工时和材料。","缺少条件","点演进指标可查所需科技。","传播","贸易和迁徙有助于传播技术。"},
            {"粮仓","农工页可查口粮和人口余量。","断供","封锁或拦截会延误商队，连续四轮受阻后撤单。","工坊","工坊维护需要器件，余量见商贸与军需。"},
            {"城防","点防线状态，定位城门或受袭处。","破城","围攻记入纪事，破口优先通报。","野战","附近战斗合并显示，点「换一方」切换视角。"},
            {"舰船","在单位页查看武备与战历。","观战","海战按近期参战舰数排序，点选一场观战。","跟随","跟随的舰船退场后，镜头转向同战场友舰或敌舰。"},
            {"现场","点纪事或世界日志里的位置。","镜头","「返回」留在现场，「回原位」恢复原镜头。","通知","世界提示和地图标记可单独关闭，不影响纪事。"}
        };
        static readonly int[] lessonDest={19,1,22,4,12,28};
        void GuidePanel(){
            for(int i=0;i<subjects.Length;i++)if(Chip(18+i*184,6,178,42,subjects[i],guidePage==i?Teal:Slate,guidePage==i?Gold:Paper,"lesson:"+i))guidePage=i;
            int target=lessonDest[guidePage];
            for(int i=0;i<3;i++){
                int y=72+156*i;
                Block(new Rect(18,y,1100,142),Sea);Emblem(48,y+36,69,i==0?LinkArt(target):i==1?7:17);
                PrintAt(155,y+20,900,43,lessons[guidePage,2*i],Gold,21);
                PrintAt(155,y+69,921,54,lessons[guidePage,2*i+1],Paper,18);
            }
            PrintAt(24,560,736,52,"观察即可，城市生产、治理和作战由 AI 自主进行。",Muted,16);
            if(Chip(817,552,297,56,"前往"+pages[target],Teal,Mint,"lesson:go"))GoDesk(target);
        }
    }
}