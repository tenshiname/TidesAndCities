using System;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void MigrationPanel(Entry e){
            var towns=e.R.Towns;
            if(towns.Count==0){PrintAt(40,90,1050,60,"等待城镇建立",Muted,20,true);return;}
            var t=e.R.DistrictLife(civicTown);
            if(!tradeNodes.TryGetValue(t.City,out var node)||node.Town!=t){PrintAt(40,90,1050,60,"等待人口统计",Muted,20,true);return;}
            var m=t.Migration;var why=m.Pressure(node);
            int incoming=0;
            TradeNode from=m.Trip!=null?node:null;
            foreach(var other in tradeNodes.Values)if(other.Town.Migration.Trip?.Target==t.City){
                incoming++;if(from==null)from=other;
            }
            Block(new Rect(18,61,1100,101),Sea);
            Metric(37,74,177,"常住人口",node.Population.ToString(),Paper);
            Metric(245,74,187,"空床 / 预留",node.Beds+" / "+incoming,Gold);
            Metric(453,74,210,"累计迁入 / 迁出",m.Arrived+" / "+m.Left,Mint);
            Metric(683,74,192,"其中接纳难民",m.Refugees.ToString(),Mint);
            Metric(896,74,202,"中止行程",m.Cancelled.ToString(),Paper);
            Block(new Rect(18,176,1100,146),Sea);
            PrintAt(40,187,1032,35,"本城形势    "+Movement.Labels[(int)why]+"       动荡 "+t.Shock+" / 100      食物 "+node.Food+"      储粮 "+t.Output.Grain,Gold,18);
            PrintAt(40,231,1032,30,"连续缺粮 "+m.Scarcity+" / 4 轮       住房已满 "+m.Crowded+" / 6 轮       避难可接纳 "+Movement.Space(node,Motive.Siege)+" 人",Paper,17);
            PrintAt(40,273,1032,30,"先在本国安置。跨境避难需陆路、空床和口粮。",Muted,16);
            Block(new Rect(18,336,1100,141),Teal);
            if(from!=null&&tradeNodes.TryGetValue(from.Town.Migration.Trip.Target,out var to)){
                var j=from.Town.Migration.Trip;var person=World.world.units.get(j.Actor);
                PrintAt(40,348,848,36,from.Name+"  →  "+to.Name+"      "+Movement.Labels[(int)j.Reason],Gold,19);
                if(Live(person)){
                    int distance=(int)Math.Sqrt(D(person.current_tile,tradingSites[to.Town.City]));
                    PrintAt(40,404,830,38,person.getName()+"    距城心约 "+distance+" 格      已行 "+j.Age+" 轮",Paper,17);
                    if(Chip(907,348,182,40,from==node?"前往安置地":"查看出发地",Slate,Paper,"migration:peer")){
                        var peer=from==node?to:from;
                        if(states.TryGetValue(peer.Realm.Owner,out var target))OpenTown(target,peer.Town.City,24);
                    }
                    if(Chip(907,397,182,47,"跟随居民",Slate,Mint)){
                        ScrollWindow.moveAllToRightAndRemove(false);
                        SelectedUnit.clear();SelectedUnit.select(person,true);World.world.followUnit(person);
                    }
                }
            }else{
                PrintAt(40,350,1032,36,why==Motive.Stable?"暂无外迁需求":"等待合适的居民与安置地",Gold,19);
                PrintAt(40,404,1032,38,"每城同时派出一人，居民步行抵达后才落户。目的地遇袭或满员时取消行程。",Paper,16);
            }
            Block(new Rect(18,491,1100,153),Sea);
            PrintAt(40,507,1032,32,"最近动向",Gold,18);
            PrintAt(40,552,1032,40,m.News,Mint,18);
        }
    }
}
