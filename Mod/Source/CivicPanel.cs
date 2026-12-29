using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly string[] benefits={"加快灾后恢复，提供居民休憩场所","提升有粮时的军粮储备，提供分粮点","居民到场交易可增加收入","居民授课与学习效果提高","居民就诊恢复更多生命"};
        void CivicPanel(Entry e){
            var r=e.R;
            if(r.Towns.Count==0){PrintAt(40,90,1050,60,"等待城市勘察",Muted,20,true);return;}
            var t=r.DistrictLife(civicTown);var plan=t.Plan;
            Block(new Rect(18,60,1100,65),Sea);
            PrintAt(38,74,495,36,plan.Status,Gold,18);
            PrintAt(533,74,566,36,"设施 "+plan.Count()+" / 5     累计耗木 "+plan.Wood+"     器件 "+plan.Parts+"     到访 "+plan.Served,Mint,16,true);
            var city=CouncilCity(e,t.City);var shop=r.Shops.Find(z=>z.City==t.City);
            for(int k=0;k<5;k++){
                int y=138+102*k;
                var lot=plan.Lots[k];int n=plan.Tier(k);
                bool active=plan.Job==k;
                Block(new Rect(18,y,1100,93),active?Teal:Sea);
                int style=lot!=null?lot.Style:r.Lineage.Family;
                if(style<0||style>3)style=(int)(t.City%4);
                int frame=style*10+Math.Max(0,n-1);
                Picture(new Rect(40,y+1,60,90),civicFrames[k].animation_data[frame].main[0].texture);
                PrintAt(119,y+11,190,34,CivicPlan.Names[k],n==0?Muted:Gold,20);
                PrintAt(119,y+48,217,29,n==0?"尚未落成":Knowledge.Ages[n-1]+"  ·  "+Heritage.Peoples[style],Paper,15);
                PrintAt(337,y+11,471,34,benefits[k],Paper,16);
                var tile=lot!=null?Point(lot.Tile):null;
                PrintAt(337,y+47,465,29,"本地 "+TownLife.Names[CivicPlan.Axis[k]]+" "+t.Level(CivicPlan.Axis[k])+" 级"+
                    (tile==null?"":"      坐标 "+tile.x+", "+tile.y),Muted,15);
                string state=n>=10?"已达最高等级":t.Population<CivicPlan.Residents[k]?"需 "+CivicPlan.Residents[k]+" 名居民":
                    plan.Limit(t,k)<=n?"等待本地发展":active?"施工 "+plan.Done+" / "+CivicPlan.Visits(n+1):
                    !plan.Funded(k,city?.amount_wood??0,shop?.Parts??0)?"等待材料":"等待安排";
                PrintAt(813,y+12,275,32,state,active?Gold:Mint,17,true);
                if(n<10)PrintAt(811,y+47,277,30,(n==0?"新建":"改建")+"   "+CivicPlan.Timber(n+1)+" 木"+
                    (n>=6?"  ·  1 器件":""),Muted,15,true);
            }
        }
    }
}
