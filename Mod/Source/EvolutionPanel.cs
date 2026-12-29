using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        long civicTown=-1;
        int civicAxis=-1;
        static readonly string[] cityUse={
            "农业每 3 级增加 1 份军粮产量","工业与能源共同缩短加工周期",
            "商业提高交易收入，支持生活活动","教育加快推广，授课持续更久",
            "基建增加陆上运力，支持高阶建设","卫生加强居民活动的治疗效果",
            "城市化缩短居民活动间隔","能源改善加工，支持电气化普及"};
        void EvolutionPanel(Entry e){
            var r=e.R;int family=r.Lineage.Family;
            int[] heritage;
            if(e.Culture<0||!cultures.TryGetValue(e.Culture,out heritage))heritage=r.Tech;
            int known=Math.Max(TownLife.Horizon(heritage),TownLife.Horizon(r.Tech));
            if(r.Towns.Count==0){PrintAt(42,118,1020,48,"等待首次城市调查",Muted,18,true);return;}
            int index=r.Towns.FindIndex(a=>a.City==civicTown);
            if(index<0)index=Math.Max(0,r.Towns.FindIndex(a=>a.City==e.Hub));
            var t=r.Towns[index];SelectTown(t.City);
            int era=t.Era(),nation=r.NationalEra();
            Metric(18,61,262,"文化知识",Knowledge.Ages[known-1],Mint);
            Metric(297,61,262,"国家发展",Knowledge.Ages[nation-1],Paper);
            Metric(576,61,262,"本城阶段",TownLife.Form[era-1],Gold);
            Metric(855,61,263,"历史最高",Knowledge.Ages[t.Peak-1],Paper);
            Block(new Rect(18,152,356,489),Sea);
            int start=index/5*5,last=(r.Towns.Count-1)/5;
            PrintAt(39,166,180,35,"城市   "+r.Towns.Count,Gold,18);
            if(Chip(224,163,42,36,"◀",Slate,Paper))SelectTown(r.Towns[(start/5+last)%(last+1)*5].City);
            PrintAt(267,164,50,35,(start/5+1)+"/"+(last+1),Muted,14,true);
            if(Chip(318,163,42,36,"▶",Slate,Paper))SelectTown(r.Towns[(start/5+1)%(last+1)*5].City);
            for(int j=start;j<Math.Min(start+5,r.Towns.Count);j++){
                var a=r.Towns[j];int y=211+(j-start)*81;
                if(Chip(31,y,330,74,"",j==index?Teal:Ink,Paper))SelectTown(a.City);
                PrintAt(46,y+4,204,32,TownName(e,a.City),j==index?Gold:Paper,17);
                PrintAt(249,y+4,99,32,a.Population+" 人",Paper,15,true);
                PrintAt(46,y+35,287,30,TownLife.Form[a.Era()-1]+"   ·   "+
                    (a.Shock>0?"受损":a.Survey.Port?"港城":a.City==e.Hub?"人口中心":"内陆"),a.Shock>0?Gold:Mint,15);
            }
            Block(new Rect(389,152,729,489),Sea);
            PrintAt(408,163,390,38,TownName(e,t.City)+"    /    "+Knowledge.Ages[era-1],Gold,20);
            tradeNodes.TryGetValue(t.City,out var localNode);
            int advice=DeskMap.Priority(t,localNode);
            if(Chip(822,164,272,36,DeskMap.Advice(advice),Teal,Mint,"advice:"+t.City))GoDesk(advice);
            for(int i=0;i<8;i++){
                int x=406+(i%2)*351,y=211+(i/2)*74;
                bool selectedAxis=civicAxis==i,work=t.Project==i;
                if(Chip(x,y,340,66,"",selectedAxis?Teal:Ink,Paper))civicAxis=selectedAxis?-1:i;
                PrintAt(x+12,y+4,118,30,TownLife.Names[i],work?Gold:Paper,17);
                PrintAt(x+120,y+4,207,30,(work?"推广中    ":"")+t.Level(i)+" 级    /    已知 "+r.Tech[TownLife.Branch[i]],work?Gold:Mint,15,true);
                Meter(x+12,y+43,314,t.Score[i],100,work?Gold:Mint);
            }
            if(civicAxis<0){
                PrintAt(411,511,677,36,"当前   "+t.Note,t.Shock>0?Gold:Mint,17);
                PrintAt(411,550,678,34,"近况   "+t.Event,Paper,16);
                PrintAt(411,591,683,31,(family<0?"发展中":Heritage.Peoples[family]+" · "+TownLife.Focus[family])+"      五项达标进阶",Muted,15);
            }else{
                int i=civicAxis,branch=TownLife.Branch[i],lv=t.Level(i);
                string next=lv==10?"已完成":Knowledge.Topics[lv*6+branch];
                string state=t.Block(i,r.Tech)??(t.Project==i?"正在推广":"等待城市安排");
                PrintAt(411,511,678,35,TownLife.Names[i]+"   /   "+cityUse[i],Mint,17);
                PrintAt(411,550,678,34,"下一项   "+next+"     ·     "+state,Gold,16);
                string cost=t.Cost(i)==1?"1 木料":t.Cost(i)==2?"1 器件":"居民工时";
                if(lv<10&&Chip(925,586,165,38,"查看对应科技",Teal,Gold,"evolve:tech")){focus=lv*6+branch;GoDesk(1);}
                PrintAt(411,591,505,31,lv==10?"本项已普及":("本级进度 "+t.Score[i]%10+" / 10      完工需 "+cost+"      再点返回近况"),Muted,15);
            }
        }
    }
}
