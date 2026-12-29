using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void ProsperityPanel(Entry e){
            var towns=e.R.Towns;
            if(towns.Count==0){PrintAt(40,90,1050,60,"等待城镇建立",Muted,20,true);return;}
            var t=e.R.DistrictLife(civicTown);var l=t.Living;var c=l.View;
            if(c==null||c.Count==0){PrintAt(40,90,1050,60,"等待成年平民定居",Muted,20,true);return;}
            Block(new Rect(18,61,1100,101),Sea);
            Metric(35,74,190,"民生   ·   "+l.Label(),l.Score+(l.Delta==0?" / 100":"  ("+(l.Delta>0?"+":"")+l.Delta+")"),l.Score>=55?Mint:Gold);
            Metric(237,74,185,"平均幸福",c.Happiness+"%",Paper);
            Metric(443,74,198,"饥饿 / 无住所",c.Hungry+" / "+c.Homeless,Gold);
            Metric(667,74,198,"城中食物 / 目标",c.FoodStock+" / "+c.FoodGoal,Paper);
            Metric(885,74,209,"城市黄金",c.CityGold.ToString(),Gold);
            Block(new Rect(18,175,621,266),Sea);
            PrintAt(38,186,585,32,"生活状况     成年平民 "+c.Count+" 人   ·   合计持有 "+c.Gold+" 金",Gold,17);
            for(int k=0;k<3;k++){
                int y=230+k*53;
                PrintAt(40,y,82,38,Census.Bands[k],Paper,17);
                Meter(110,y+15,175,c.People[k],c.Count,k==0?Gold:Mint);
                PrintAt(293,y,117,38,c.People[k]+" 人",Paper,17,true);
                long id=c.Example[k];var actor=id>0?World.world.units.get(id):null;
                if(Civilian(actor)&&actor.city?.id==t.City&&LivingBand(actor)==k&&PersonLink(e,t,id,425,y))Navigate(21);
            }
            PrintAt(40,395,590,30,"按饥饿、住房和持金划分。点名字查看居民近况。",Muted,15);
            Block(new Rect(653,175,465,266),Sea);
            PrintAt(676,186,415,32,"调查时的分工",Gold,17);
            for(int k=0;k<5;k++){
                int y=225+k*40;
                PrintAt(676,y,112,34,Census.Roles[k],Paper,16);
                Meter(798,y+12,185,c.Work[k],c.Count,Mint);
                PrintAt(988,y,109,34,c.Work[k]+" 人",Paper,16,true);
            }
            Block(new Rect(18,454,1100,88),Teal);
            string need=c.Attack?"战火影响生计":c.Blockade?"港口封锁":l.Hardship>=4?"持续困顿，部分居民正在寻找出路":
                c.Hungry>0&&c.Hungry>=c.Homeless?"优先保障口粮":c.Homeless>0?"优先改善住房":"衣食安稳";
            if(Chip(927,462,167,34,"地方治理",Slate,Mint))Navigate(27);
            PrintAt(40,460,865,36,need+"      民用建筑 "+t.Buildings+"      技术推广 "+t.Visits+" 次",Gold,17);
            PrintAt(40,501,1052,30,"工钱累计 "+l.Wages+" 金     集市支付 "+l.Payments+" 金      "+l.Recent,Paper,16);
            Block(new Rect(18,554,1100,88),Sea);
            PrintAt(40,563,1055,30,"饥荒、失所、战乱降低繁荣度",Paper,16);
            PrintAt(40,598,1055,30,"每 12 轮更新 · 商金仅用于城际贸易",Muted,15);
        }
    }
}
