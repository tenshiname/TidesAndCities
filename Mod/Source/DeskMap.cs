using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    internal static class DeskMap
    {
        public static readonly int[] Main={0,19,1,3,17,10,6,28};
        public static readonly string[] Labels={"国情","城市","科技","产业","防务","舰级","舰队","纪事"};
        public static readonly int[] City={19,20,22,23,21,25,24,27};
        public static readonly int[] Defence={17,4,15,16,18};
        public static readonly int[] Science={1,2,26};
        public static int Group(int page){
            if(page==31)return 4;
            if(page==28||page==29)return 7;
            if(page>=19&&page<=25||page==27)return 1;
            if(page==1||page==2||page==26)return 2;
            if(page==3)return 3;
            if(page==4||page>=15&&page<=18)return 4;
            if(page==5||page==10)return 5;
            if(page==6||page>=8&&page<=14)return 6;
            return 0;
        }
        public static int Resolve(List<TownLife> towns,long id,long hub){
            if(towns.Count==0)return -1;
            int preferred=0;
            for(int i=0;i<towns.Count;i++){
                if(towns[i].City==id)return i;
                if(towns[i].City==hub)preferred=i;
            }
            return preferred;
        }
        public static int Priority(TownLife town,TradeNode local){
            if(local!=null&&local.Alarm)return 4;
            if(town.Survey.Blockade||town.Office.Rule==Charter.Isolated)return 18;
            if(local!=null&&local.Food<Production.EmergencyFloor(local.Population,town))return 22;
            if(town.Living.Hardship>0)return 25;
            if(town.Migration.Trip!=null)return 24;
            if(town.Market.Outgoing!=null)return 23;
            if(town.Shock>0)return 20;
            return 25;
        }
        public static string Advice(int page){
            switch(page){
                case 4:return "遇袭 · 查看城防";
                case 18:return "交通受阻 · 后勤";
                case 22:return "缺粮 · 查看生产";
                case 24:return "居民迁徙中";
                case 23:return "查看在途商货";
                case 20:return "重建 · 查看施工";
                default:return "查看民生";
            }
        }
    }
}
