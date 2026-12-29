using System;
namespace Tides.Naval {
    internal enum AtlasMode { Off, Culture, Population, Commerce, Arms, Border, Supply, Sea }
    internal static class AtlasRules {
        public static int Shade(AtlasMode layer,int era,int people,int zones,int sales,int troops,int danger,int stores,bool closed){
            switch(layer){
                case AtlasMode.Culture:return Math.Min(3,Math.Max(0,era-1)*4/10);
                case AtlasMode.Population:return Math.Min(3,people/Math.Max(1,zones)/4);
                case AtlasMode.Commerce:return sales>=30?3:sales>=10?2:sales>0?1:0;
                case AtlasMode.Arms:return troops>=48?3:troops>=20?2:troops>=5?1:0;
                case AtlasMode.Border:return Math.Min(3,danger);
                case AtlasMode.Supply:return closed?0:stores<4?1:stores<16?2:3;
                default:return 0;
            }
        }
        public static int ArmySize(int population,int defenders,int level){
            int parity=Math.Max(population/8,defenders);
            return Math.Min(480,Math.Max(48,parity)*(level==0?90:level==1?135:190)/100);
        }
        public static int Wave(int budget,int sent)=>Math.Max(0,Math.Min(12,budget-sent));
        public static string Phase(bool ended,bool lost,bool taken,bool breach,bool fighting,int sent,int max){
            if(lost)return "远征溃败";
            if(taken)return "攻占首都";
            if(ended)return "战事结束";
            if(breach)return "突破防线";
            if(fighting)return "正面交锋";
            return sent<max?"增援集结":"向目标推进";
        }
    }
}