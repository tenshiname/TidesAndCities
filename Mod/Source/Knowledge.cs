using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    public static class Knowledge
    {
        public static readonly string[] Ages={"远古","新石器","青铜","铁器","中古","火器","工业","电气","信息","未来"};
        public static readonly string[] Branches={"食物与生产","工艺与能源","日常生活","知识与组织","城防工程","造船与海军"};
        public static readonly string[] Topics={
            "采集渔猎",
            "打制石器",
            "围火共食",
            "口述经验",
            "警戒岗哨",
            "独木舟",
            "定居农耕",
            "木作",
            "集市",
            "分工协作",
            "木栅与城门",
            "板船",
            "灌溉水渠",
            "青铜铸造",
            "公共粮仓",
            "文字记账",
            "夯土与望楼",
            "桨帆船",
            "畜力运输",
            "炼铁锻造",
            "驿站旅店",
            "测绘筑路",
            "石墙与闸门",
            "撞角战船",
            "水力磨坊",
            "齿轮传动",
            "行会学徒",
            "书院传抄",
            "瓮城与弩塔",
            "远洋帆装",
            "轮作与粮贸",
            "火药与铸炮",
            "报馆与茶社",
            "印刷航图",
            "棱堡与岸炮",
            "舷炮帆船",
            "铁路货运",
            "蒸汽与钢铁",
            "轮班与诊所",
            "工程学堂",
            "壕沟与堡垒",
            "蒸汽铁甲舰",
            "冷链供给",
            "电网与内燃机",
            "夜市与电车",
            "无线电",
            "探照与防空",
            "护航驱逐舰",
            "集装箱港",
            "芯片与自动化",
            "远程教育",
            "卫星通信",
            "联网防区",
            "模块化护卫舰",
            "垂直农场",
            "聚变与新材料",
            "人机协作社区",
            "协同智能",
            "自修复防线",
            "无人母舰"
        };
        // Each prerequisite is a row-major index into the original technology tree.
        public static readonly int[][] Prerequisites={
            new int[]{},
            new int[]{},
            new int[]{0},
            new int[]{},
            new int[]{1},
            new int[]{1,0},
            new int[]{0,1},
            new int[]{1,3},
            new int[]{2,6},
            new int[]{3,6},
            new int[]{4,7,9},
            new int[]{5,7,9},
            new int[]{6,9},
            new int[]{7},
            new int[]{8,12},
            new int[]{9,8},
            new int[]{10,13},
            new int[]{11,13},
            new int[]{12,13},
            new int[]{13,15},
            new int[]{14,18},
            new int[]{15,18},
            new int[]{16,19,21},
            new int[]{17,19},
            new int[]{18,19},
            new int[]{19,21},
            new int[]{20,25},
            new int[]{21,20},
            new int[]{22,25},
            new int[]{23,25,21},
            new int[]{24,27},
            new int[]{25,27},
            new int[]{26,27},
            new int[]{27,25},
            new int[]{28,31},
            new int[]{29,31,33},
            new int[]{30,37},
            new int[]{31,33},
            new int[]{32,36},
            new int[]{33,32},
            new int[]{34,37},
            new int[]{35,37},
            new int[]{36,43},
            new int[]{37,39},
            new int[]{38,43},
            new int[]{39,43},
            new int[]{40,45},
            new int[]{41,45},
            new int[]{42,45},
            new int[]{43,45},
            new int[]{44,49},
            new int[]{45,49},
            new int[]{46,51},
            new int[]{47,49,51},
            new int[]{48,49},
            new int[]{49,51},
            new int[]{50,54},
            new int[]{51,50},
            new int[]{52,55,57},
            new int[]{53,55,57}
        };
        public static bool Has(int[] level,int node){return level[node%6]>node/6;}
        public static bool CanStart(int[] level,int node)
        {
            if(node<0||node>=60||Has(level,node))return false;
            foreach(int before in Prerequisites[node])if(!Has(level,before))return false;
            return true;
        }
        public static int Select(int[] level,bool port,bool war,bool hungry,long id,Heritage heritage=null,Diffusion contacts=null)
        {
            int best=-1,bestScore=int.MinValue;
            for(int i=0;i<6;i++)
            {
                int index=level[i]*6+i;
                if((i==5&&!port)||!CanStart(level,index)) continue;
                int score= -10*level[i]+(int)(((ulong)id+(uint)i)%6);
                if(heritage!=null)score+=heritage.Affinity(index);
                if(contacts?.Notes[i]?.Available>0)score+=3;
                if(i==0&&hungry)score+=15;
                if(i==4&&war)score+=15;
                if(i==5&&port)score+=war?17:8;
                if(score>bestScore){bestScore=score;best=index;}
            }
            return best;
        }
        // Fixed-point work. Multipliers change the rate, never the stored progress.
        static readonly int[] Effort={180,420,1800,4600,8500,12800,18000,23000,29000,34500};
        public static int Cost(int node){return Effort[node/6]*5;}
        public static int Stage(int work,int node){return Math.Min(3,work*3/Cost(node));}
        public static bool Frontier(int[] levels,int node)
        {
            int age=node/6;
            if(age<2)return false;
            int n=0;
            foreach(int v in levels)if(v>=age)n++;
            return n<4;
        }
        public static void Route(int[] levels,int node,List<int> route)
        {
            if(Has(levels,node)||route.Contains(node))return;
            foreach(int p in Prerequisites[node])Route(levels,p,route);
            route.Add(node);
        }
        public static int Next(int[] levels,int goal)
        {
            if(Has(levels,goal))return -1;
            foreach(int p in Prerequisites[goal])if(!Has(levels,p))return Next(levels,p);
            return goal;
        }
    }
}
