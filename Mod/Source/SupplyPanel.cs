using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        int supplyPage;
        void RouteCard(Entry e,SupplyTrain train,int x,bool sea){
            Block(new Rect(x,158,540,174),Sea);
            Emblem(x+16,170,32,sea?6:4);
            PrintAt(x+57,170,246,33,sea?"远征航线":"陆军补给线",Gold,18);
            if(train==null||train.Source<0){
                PrintAt(x+278,170,239,33,"待命",Muted,17,true);
                PrintAt(x+22,228,502,38,sea?"出征后显示装船军需与护航状态":"主力集结后显示前线补给",Muted,16);
                return;
            }
            bool ok=train.Path==SupplyPath.Open||train.Path==SupplyPath.Long;
            PrintAt(x+281,170,234,33,SupplyTrain.Describe(train.Path)+"   "+train.Distance+" 格",ok?Mint:Gold,17,true);
            PrintAt(x+22,210,494,29,"来源  "+TownName(e,train.Source)+"     粮耗 "+train.Need+" / 5 轮",Paper,16);
            PrintAt(x+22,247,493,28,"随军粮 "+train.Food+"    弹药 "+train.Ammo+"    "+(train.Hunger==0?"给养正常":"缺粮 "+train.Hunger+" 期"),train.Hunger>0?Gold:Mint,16);
            Meter(x+22,291,235,train.Food,Math.Max(1,train.Need*5),Gold);
            Meter(x+274,291,240,train.Ammo,48,Mint);
        }
        void SupplyPanel(Entry e){
            var r=e.R;int food=0,ammo=0,kits=0,closed=0;
            foreach(var d in r.Depots){food+=d.Food;ammo+=d.Ammo;kits+=d.Kits;}
            foreach(var b in e.Ports)if(admiral.Closed(b.getID()))closed++;
            Emblem(29,7,42,3);
            PrintAt(82,7,427,40,"战争后勤   /   "+r.Depots.Count+" 座军需库",Gold,21);
            Metric(18,64,262,"军粮库存",food.ToString(),Gold);
            Metric(297,64,262,"弹药库存",ammo.ToString(),Paper);
            Metric(576,64,262,"船坞维修包",kits.ToString(),Mint);
            Metric(855,64,263,"封锁港 / 总港口",closed+" / "+e.Ports.Count,closed>0?Gold:Mint);
            RouteCard(e,r.Train,18,false);RouteCard(e,r.Expedition?.Cargo,578,true);
            Block(new Rect(18,348,1100,294),Sea);
            PrintAt(40,360,243,30,"各城军需库",Gold,18);
            PrintAt(275,360,250,30,"军粮   /   弹药   /   维修包",Muted,15);
            PrintAt(551,360,235,30,"器件转产   /   舰艇补弹",Muted,15);
            PrintAt(812,360,264,30,"供粮   /   港口",Muted,15);
            int pages=Math.Max(1,(r.Depots.Count+3)/4);
            supplyPage=Math.Max(0,Math.Min(pages-1,supplyPage));
            for(int i=0;i<4;i++){
                int j=supplyPage*4+i;if(j>=r.Depots.Count)break;
                var d=r.Depots[j];var town=CouncilCity(e,d.City);
                bool fed=town!=null&&town.hasAnyFood();
                int ports=0,block=0;
                if(town!=null)foreach(var b in e.Ports)if(b.city==town){ports++;if(admiral.Closed(b.getID()))block++;}
                int y=398+45*i;
                Block(new Rect(33,y,1071,40),Ink);
                if(Chip(39,y+2,221,36,TownName(e,d.City),d.City==civicTown?Teal:Slate,Mint,"depot:"+d.City))
                    OpenTown(e,d.City,22);
                PrintAt(277,y,252,39,d.Food+"     /     "+d.Ammo+"     /     "+d.Kits,Gold,16);
                PrintAt(556,y,233,39,d.Converted+"     /     "+d.Reloaded,Paper,16);
                PrintAt(814,y,268,39,(fed?"有粮":"断粮")+"   /   "+(ports==0?"无港":block==0?"畅通":block+" 港被封锁"),fed&&block==0?Mint:Gold,16);
            }
            PrintAt(41,588,441,36,"每 10 轮入库，连续 3 期缺粮触发撤退",Muted,15);
            if(Chip(491,586,160,38,"本城工坊",Slate,Paper))GoDesk(3);
            if(Chip(667,586,160,38,"制海权",Teal,Mint))GoDesk(11);
            if(Chip(856,586,56,38,"◀",Slate,Paper)&&supplyPage>0)supplyPage--;
            PrintAt(919,586,114,38,(supplyPage+1)+" / "+pages,Paper,16,true);
            if(Chip(1038,586,56,38,"▶",Slate,Paper)&&supplyPage+1<pages)supplyPage++;
        }
    }
}
