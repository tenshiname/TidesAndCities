using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    // A reading of native citizens, not a second roster. No wallet or job is saved here.
    public sealed class Census
    {
        public const int Poor=0, Ordinary=1, Comfortable=2;
        public const int Food=0, Craft=1, Commerce=2, Study=3, Other=4;
        public static readonly string[] Bands={"困顿","温饱","富足"};
        public static readonly string[] Roles={"农猎采集","工矿营造","集市当班","文教医护","其他居民"};
        public readonly int[] People=new int[3],Work=new int[5];
        public readonly long[] Example=new long[3];
        public int Count,Hungry,Homeless,Joy,Gold,FoodStock,FoodGoal,CityGold;
        public bool Attack,Blockade;
        public long WorkshopHand;
        public int Happiness=>Count==0?0:Joy/Count;
        public int Percent(int n)=>Count==0?0:n*100/Count;
        public static int Band(int money,bool home,bool hungry,bool starving){
            if(starving||hungry&&money<2||!home&&money==0)return Poor;
            return home&&!hungry&&money>=8?Comfortable:Ordinary;
        }
        public static int Occupation(string job){
            switch(job){
                case "farmer":case "hunter":case "gatherer_bushes":case "gatherer_herbs":case "gatherer_honey":return Food;
                case "builder":case "road_builder":case "woodcutter":case "miner":case "miner_deposit":return Craft;
                default:return Other;
            }
        }
        public void Include(long id,int money,bool home,bool hungry,bool starving,int happiness,int role){
            int band=Band(money,home,hungry,starving);
            if(People[band]++==0)Example[band]=id;
            Count++;Work[role]++;
            if(!home)Homeless++;
            if(hungry||starving)Hungry++;
            Joy+=Math.Max(0,Math.Min(100,happiness));Gold+=Math.Max(0,money);
        }
        public int Target(int shock,int commerce){
            int food=Math.Min(20,20*FoodStock/Math.Max(1,FoodGoal));
            int shelter=20-Percent(Homeless)/5;
            int security=20-Percent(Hungry)/5;
            int wealth=10-Percent(People[Poor])/10+Percent(People[Comfortable])/10;
            int disruption=(Attack?20:0)+(Blockade?10:0)+shock/4;
            return Math.Max(0,Math.Min(100,food+shelter+security+Happiness/5+wealth+
                Math.Min(5,commerce*2)-disruption));
        }
    }

    public sealed class Prosperity
    {
        [JsonIgnore] public Census View;
        public int Score,Delta,Surveys,Hardship,Wages,Payments,Activity;
        public bool Paid;
        public string Recent="尚无工钱或集市收付";
        public bool Valid(){
            return Score>=0&&Score<=100&&Delta>=-10&&Delta<=6&&Surveys>=0&&Hardship>=0&&Hardship<=4&&
                Wages>=0&&Payments>=0&&Activity>=0&&Recent!=null;
        }
        public string Label(){return Surveys==0?"待调查":Score<35?"萧条":Score<55?"拮据":Score<75?"安稳":"繁荣";}
        public void Review(Census c,TownLife t){
            View=c;Paid=false;
            int volume=t.Market.Sales+t.Market.Purchases+Payments;
            int trade=Math.Max(0,volume-Activity);Activity=volume;
            if(c.Count==0){Hardship=0;Delta=0;return;}
            int target=c.Target(t.Shock,trade);
            if(Surveys==0){Score=target;Delta=0;}
            else{
                Delta=Math.Max(-10,Math.Min(6,target-Score));Score+=Delta;
            }
            Surveys++;
            Hardship=c.Count>=6&&Score<50&&c.Percent(c.People[Census.Poor])>=35?Math.Min(4,Hardship+1):0;
        }
        public int Need(int kind){
            if(View==null||View.Count<4)return 0;
            if(kind==CivicPlan.Granary)return Math.Min(19,View.Percent(View.Hungry)/2);
            if(kind==CivicPlan.Housing)return Math.Min(17,View.Percent(View.Homeless)/2);
            return kind==CivicPlan.Market&&Hardship>0?6:0;
        }
        public static int Reserve(int population){return 8+population/8;}
        public bool CanPay(int cash,int population,int purse){
            return !Paid&&cash>Reserve(population)&&purse>=0&&purse<3;
        }
        public static bool CanBuy(int purse,int seller,bool hungry){
            return !hungry&&purse>=3&&seller>=0&&seller<12;
        }
    }
}
