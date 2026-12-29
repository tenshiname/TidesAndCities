using System;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        bool detailsOn;
        void ProductionPanel(Entry e){
            var r=e.R;
            if(r.Towns.Count==0){PrintAt(40,90,1050,60,"等待城镇建立",Muted,20,true);return;}
            var t=r.DistrictLife(civicTown);
            var c=CouncilCity(e,t.City);if(c==null)return;
            var p=t.Output;var shop=r.Shops.Find(s=>s.City==t.City);
            int pop=c.getPopulationPeople(),cap=c.getPopulationMaximum(),nation=e.K.getPopulationTotalPossible();
            int n=e.K.getPopulationPeople(),stage=Production.Stage(t,shop);
            Block(new Rect(18,61,1100,153),Sea);
            PrintAt(45,76,492,33,"城市人口   "+pop+" / "+cap,cap<pop?Gold:Mint,20);
            PrintAt(584,76,498,33,"全国人口   "+n+" / "+nation,nation<n?Gold:Mint,20);
            Meter(45,120,480,pop,cap,Mint);Meter(584,120,490,n,nation,Gold);
            PrintAt(45,146,1017,29,"每栋住宅扩容   +"+p.HousingRate+"%      国家科技  +"+Production.National(r.Tech)+
                "%      本地发展与民居  +"+Production.Local(t)+"%      空余床位  "+c.status.housing_free,Paper,16);
            PrintAt(45,177,1030,28,WorldLawLibrary.world_law_civ_limit_population_100.isEnabled()?
                "人口受世界法则限制":"全国容量为各城之和",Muted,15);
            Block(new Rect(18,229,537,325),Sea);Block(new Rect(570,229,548,325),Sea);
            Emblem(42,245,40,branchArt[0]);Emblem(596,245,40,branchArt[1]);
            PrintAt(96,246,430,39,"农业   /   "+t.Level(TownLife.Farm)+" 级",Gold,19);
            PrintAt(650,246,444,39,"工业   /   "+Production.Modes[(stage+1)/2]+"   ·   "+stage+" 级",Gold,19);
            int food=c.getTotalFood(),goal=Production.Target(pop,t);
            PrintAt(45,303,493,36,"耕地  "+p.Fields+"      磨坊  "+p.Mills+"      存粮目标  "+goal,Paper,17);
            PrintAt(45,358,490,36,"城市食物   "+food+" / "+goal,Mint,18);
            Meter(45,402,480,food,goal,food<Production.EmergencyFloor(pop,t)?Gold:Mint);
            PrintAt(596,303,502,36,"矿场  "+p.Mines+"      原料  "+p.Ore+"      农机余次  "+p.Charges,Paper,17);
            int parts=shop?.Parts??0,limit=shop?.Limit()??0;
            PrintAt(596,358,488,36,"工坊器件   "+parts+" / "+limit,Mint,18);
            Meter(596,402,489,parts,limit,Gold);
            if(!detailsOn){
                int floor=Production.EmergencyFloor(pop,t);
                PrintAt(45,438,481,40,food<floor?"粮食不足，优先检查商队和仓储。":food<goal?"正在补充储备":"粮食充足",food<floor?Gold:Mint,18);
                if(Chip(45,492,229,40,"查看粮食贸易",Slate,Paper,"production:trade"))GoDesk(23);
                PrintAt(596,438,491,40,limit==0?"等待工坊投产":parts<5?"器件不足，留意维保需求":"器件库存充足",parts<5?Gold:Mint,18);
                if(shop!=null&&shop.X>=0&&!shop.Relocating&&Chip(596,492,219,40,"前往工坊",Slate,Paper,"shop:locate"))
                    VisitSite(shop.X,shop.Y,TownName(e,t.City)+" · "+Works.Names[shop.Tier],null);
            }else{
            PrintAt(45,435,493,34,"待加工谷物  "+p.Grain+"      累计收成  "+p.Harvested,Paper,16);
            PrintAt(45,478,493,32,"已交付食物  "+p.Delivered+"      当前产物  "+(p.Mills>0?"面包":"小麦"),Paper,16);
            int reserve=Production.Reserve(t);
            PrintAt(45,516,493,26,reserve==0?"修建粮仓后可储粮，危急时开仓赈济。":
                "储备 "+Math.Min(p.Grain,reserve)+"/"+reserve+"    赈济线 "+Production.EmergencyFloor(pop,t)+
                "    累计赈济 "+p.Relief,food<Production.EmergencyFloor(pop,t)?Gold:Muted,15);
            PrintAt(596,435,504,34,"累计采矿  "+p.Mined+"      石料替代  "+p.Quarried,Paper,16);
            PrintAt(596,478,505,32,"新增器件  "+p.Parts+"      机械耗材  "+p.Tools,Paper,16);
            PrintAt(596,516,505,26,"无矿场时可用富余石料，保留 10 石用于建设。",Muted,15);
            }
            Block(new Rect(18,570,1100,72),Teal);
            if(Chip(632,586,142,40,detailsOn?"收起明细":"生产明细",Slate,Gold,"production:detail"))detailsOn=!detailsOn;
            PrintAt(44,589,572,34,"最近一轮   /   "+p.Note,Paper,17);
            if(Chip(790,586,143,40,"城市工坊",Slate,Paper,"production:shop"))GoDesk(3);
            if(Chip(947,586,143,40,"军需库存",Slate,Mint,"production:supply"))GoDesk(18);
        }
    }
}
