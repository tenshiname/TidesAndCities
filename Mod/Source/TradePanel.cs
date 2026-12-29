using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void TradePanel(Entry e){
            var r=e.R;
            if(r.Towns.Count==0){PrintAt(40,90,1050,60,"等待城市建立",Muted,20,true);return;}
            var t=r.DistrictLife(civicTown);var m=t.Market;
            int total=0,routes=0;
            foreach(var town in r.Towns){total+=town.Market.Cash;if(town.Market.Outgoing!=null)routes++;}
            Block(new Rect(18,61,1100,101),Sea);
            Metric(37,74,187,"本城商金",m.Cash.ToString(),Gold);
            Metric(245,74,187,"市税累计",m.Tax.ToString(),Paper);
            Metric(453,74,210,"贸易收入 / 支出",m.Revenue+" / "+m.Spent,Mint);
            Metric(683,74,192,"全国商金",total.ToString(),Gold);
            Metric(896,74,202,"全国发货订单",routes.ToString(),Paper);
            if(!tradeNodes.TryGetValue(t.City,out var node)||node.Town!=t){
                PrintAt(40,200,1050,44,"正在清点库存",Muted,18);return;
            }
            Block(new Rect(18,175,536,198),Sea);Block(new Rect(568,175,550,198),Sea);
            Emblem(39,189,36,branchArt[0]);Emblem(590,189,36,branchArt[1]);
            PrintAt(89,190,442,36,"谷物   库存 "+t.Output.Grain+"   储备 "+Math.Min(t.Output.Grain,Production.Reserve(t))+"/"+Production.Reserve(t),Gold,18);
            PrintAt(639,190,442,36,"器件    /    库存 "+(node.Shop?.Parts??0),Gold,18);
            for(int j=0;j<2;j++){
                bool parts=j==1;int x=43+j*551;
                PrintAt(x,236,482,32,"可售  "+node.Supply(parts)+"     需求  "+node.Need(parts)+
                    "     本地报价  "+(node.Price(parts,false,false)==0?"赈济":node.Price(parts,false,false)+" 商金"),Mint,16);
                PrintAt(x,280,492,31,parts?"工坊调入  "+(node.Shop?.Received??0)+"      调出  "+(node.Shop?.Sent??0):
                    "商路购入  "+t.Output.GrainIn+"      送出  "+t.Output.GrainOut,Paper,16);
                PrintAt(x,325,492,30,parts?(node.PartFloor==5?"预留 4 件自用、1 件维保 · "+Province.Utilities[t.Office.Service]:"保留 4 件自用；工坊停工时暂停订单。"):
                    "本城食物  "+node.Food+" / "+node.Goal+"     严重缺粮时国内免费赈济",Muted,15);
            }
            TradeNode seller=node,buyer=null;var order=m.Outgoing;
            if(order!=null)tradeNodes.TryGetValue(order.Buyer,out buyer);
            else foreach(var z in tradeNodes.Values)if(z.Post.Outgoing?.Buyer==t.City){
                seller=z;buyer=node;order=z.Post.Outgoing;break;
            }
            Block(new Rect(18,387,1100,85),Teal);
            if(order!=null&&buyer!=null){
                PrintAt(39,394,514,34,seller.Name+"  →  "+buyer.Name,Paper,18);
                PrintAt(553,394,533,34,order.Label()+"    "+(order.Price==0?"国内赈济":"单价 "+order.Price)+
                    (order.Wait>0?"    暂停 "+order.Wait+" / 4":"    余 "+order.Left+" 轮"),Gold,17);
                if(order.Wait>0){
                    int link=order.Sea?11:18;
                    if(Chip(39,428,233,35,order.Sea?"检查海上封锁":"检查陆路补给",Slate,Gold,"trade:route"))GoDesk(link);
                }
                Meter(order.Wait>0?287:39,442,order.Wait>0?433:681,order.Duration-order.Left,order.Duration,Mint);
                if(Chip(752,428,162,35,"两地位置",Slate,Gold,"trade:map"))VisitRoute(seller,buyer,order);
                if(Chip(926,428,167,35,"查看对方",Slate,Paper)){
                    var peer=seller==node?buyer:seller;
                    int index=current.FindIndex(s=>s.R==peer.Realm);
                    if(index>=0)OpenTown(current[index],peer.Town.City,23);
                }
            }else{
                PrintAt(40,397,1050,33,!node.Open?"停市 · 城镇遇袭或劳力不足":"等待撮合   ·   "+(t.Plan.Tier(CivicPlan.Market)>0?"已开放对外贸易":"建成集市后可对外贸易"),Gold,18);
                PrintAt(40,433,1050,27,"同岛走陆路，跨海需同海区通航港口。按实收结算。",Paper,15);
            }
            Block(new Rect(18,484,1100,160),Sea);
            if(Chip(911,491,180,37,"文化交流",Slate,Mint,"trade:study"))GoDesk(26);
            PrintAt(38,497,847,30,"最近账目     售出 "+m.Sales+" 笔     购入 "+m.Purchases+" 笔     撤销 "+m.Failed+" 笔",Gold,17);
            if(m.History.Count==0)PrintAt(38,548,1035,36,"尚无成交记录。集市每次成交可补充 1 商金。",Muted,16);
            for(int j=0;j<m.History.Count;j++)PrintAt(39,528+j*27,1034,26,m.History[j],j==0?Mint:Paper,15);
        }
    }
}
