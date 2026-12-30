using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static string SignedGold(int value){return value>0?"+"+value:value.ToString();}
        void GovernmentPanel(Entry e){
            var r=e.R;var f=r.Fiscal;var towns=r.Towns;
            Block(new Rect(18,61,1100,101),Sea);
            Metric(34,74,190,"国库黄金",f.Cash.ToString(),Gold);
            Metric(240,74,190,"本期上缴 / 支出",f.Income+" / "+(f.Cost+f.Aid+f.Works+f.Army),Paper);
            Metric(446,74,190,"行政效率",f.Efficiency+"%",Mint);
            Metric(652,74,208,"自治 / 其中失联",f.Autonomous+" / "+f.Disconnected,Paper);
            Metric(876,74,222,"行政费用 / 欠额",f.Cost+" / "+f.Deficit,f.Deficit>0?Gold:Paper);
            if(towns.Count==0||f.Years==0){PrintAt(38,206,1040,43,"等待首都和首次财政结算",Muted,17,true);return;}
            int index=towns.FindIndex(x=>x.City==civicTown);
            if(index<0)index=Math.Max(0,towns.FindIndex(x=>x.City==e.K.capital?.id));
            int page=index/5,pages=(towns.Count+4)/5;
            PrintAt(35,169,806,39,f.Policy+"    赈济 "+f.Aid+" 金      建设 "+f.Works+" 金      军需 "+f.Army+" 金       下次结算约 "+Math.Max(0,f.Next-r.Tick)+" 轮",Paper,16);
            if(Chip(900,170,48,36,"◀",Slate,Paper))index=(page+pages-1)%pages*5;
            PrintAt(952,170,105,36,(index/5+1)+" / "+pages,Muted,16,true);
            if(Chip(1065,170,48,36,"▶",Slate,Paper))index=(page+1)%pages*5;
            PrintAt(39,211,255,30,"城市",Muted,15);
            PrintAt(290,211,140,30,"治理",Muted,15);
            PrintAt(443,211,120,30,"效率",Muted,15);
            PrintAt(557,211,138,30,"上缴黄金",Muted,15);
            PrintAt(684,211,170,30,"忠诚度修正",Muted,15);
            PrintAt(843,211,252,30,"本地设施",Muted,15);
            int start=index/5*5;
            for(int j=start;j<Math.Min(towns.Count,start+5);j++){
                var row=towns[j];var p=row.Office;int y=244+(j-start)*49;
                if(Chip(20,y,1096,45,"",j==index?Teal:Sea,Paper))index=j;
                PrintAt(39,y+5,230,34,TownName(e,row.City),j==index?Gold:Paper,17);
                PrintAt(290,y+5,145,34,Province.Titles[(int)p.Rule],Paper,16);
                PrintAt(443,y+5,110,34,p.Efficiency+"%",Mint,16);
                PrintAt(557,y+5,115,34,p.Tax.ToString(),Paper,16);
                PrintAt(684,y+5,126,34,p.Rule==Charter.Capital?"—":SignedGold(p.Effect),p.Effect<0?Gold:Mint,17);
                PrintAt(843,y+5,242,34,Province.Utilities[p.Service],Paper,16);
            }
            var t=towns[index];SelectTown(t.City);var local=t.Office;
            Block(new Rect(18,494,1100,148),Sea);
            string loyalty=local.Rule==Charter.Capital?"首都不受地方修正":
                "结算时基础忠诚 "+local.Native+"    治理修正 "+SignedGold(local.Effect);
            PrintAt(38,501,1050,32,TownName(e,t.City)+"   ·   "+local.Reason+"       "+loyalty,Gold,17);
            PrintAt(38,542,1052,30,"本期援粮 "+local.Grain+" 份     救济金 "+local.Grant+"     建设拨款 "+(local.Funded?1:0)+"     军需拨款 "+local.Supply+
                "      "+(WorldLawLibrary.world_law_rebellions.isEnabled()?"叛乱由原版判定":"世界法则已关闭叛乱"),Paper,16);
            PrintAt(38,589,1052,32,e.R.Succession??e.R.Founding??"分裂由原版判定。此处列出上期忠诚与治理影响，首都不受地方忠诚惩罚。",Muted,15);
        }
    }
}
