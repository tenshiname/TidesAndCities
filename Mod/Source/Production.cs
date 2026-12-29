using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    // The two intermediate stocks belong to a town, not its current ruler.
    // Native food and Works.Parts remain the only spendable outputs.
    public sealed class Production
    {
        public int Grain,Ore,Harvested,Delivered,Mined,Quarried,Refined,Parts,Tools,Charges;
        public int Fields,Mines,Mills,GrainIn,GrainOut,Relief;
        public string Note="等待收成";
        [JsonIgnore] public int HousingRate;
        public static int National(int[] tech){
            int n=0;
            for(int i=0;i<4;i++)n+=Math.Max(0,tech[i]-1);
            return 2*n;
        }
        public static int Local(TownLife t){
            return t.Level(TownLife.Urban)*3+t.Level(TownLife.Health)+t.Level(TownLife.Farm)+
                t.Level(TownLife.Power)+t.Plan.Tier(CivicPlan.Housing);
        }
        public static int Slots(int original,int rate){
            return original<=0?original:original+(original*rate+50)/100;
        }
        public bool Valid(){
            return Grain>=0&&Grain<=64&&Ore>=0&&Ore<=32&&Harvested>=0&&Delivered>=0&&
                Relief>=0&&Relief<=Delivered&&GrainIn>=0&&GrainOut>=0&&(long)Harvested+GrainIn-GrainOut-Delivered==Grain&&Mined>=0&&Quarried>=0&&Refined>=0&&
                (long)Mined+Quarried-Refined==Ore&&Parts>=Refined&&Parts<=2L*Refined&&
                Charges>=0&&Charges<=6&&Tools>=0&&Fields>=0&&Mines>=0&&Mills>=0;
        }
        public static int Target(int pop,TownLife t){
            return 6+pop+4*t.Plan.Tier(CivicPlan.Granary);
        }
        // Reserves are a claim on existing grain, never a second inventory.
        public static int Reserve(TownLife t){return 4*t.Plan.Tier(CivicPlan.Granary);}
        public static int EmergencyFloor(int pop,TownLife t){
            return Math.Min(Target(pop,t),Math.Max(2,(Target(pop,t)+2)/3));
        }
        int SendFood(int wanted,bool relief,Func<string,int,int> deliver){
            int request=Math.Min(Grain,wanted);
            if(request<=0)return 0;
            int sent=Math.Max(0,Math.Min(request,deliver(Mills>0?"bread":"wheat",request)));
            Grain-=sent;Delivered+=sent;
            if(relief)Relief+=sent;
            return sent;
        }
        public static int Stage(TownLife t,Works shop){
            if(shop==null||shop.X<0||shop.Relocating)return 0;
            int level=Math.Min(t.Level(TownLife.Industry),shop.Tier);
            return Math.Min(level,t.Level(TownLife.Power)+4);
        }
        public static readonly string[] Modes={"待建","手工","作坊","机械","电气","自动化"};
        public void Cycle(TownLife t,Works shop,int pop,int food,bool alarm,Func<bool> quarry,Func<string,int,int> deliver){
            int floor=EmergencyFloor(pop,t),tier=t.Plan.Tier(CivicPlan.Granary);
            bool crisis=pop>0&&tier>0&&food<floor;
            if(alarm||pop<4){
                if(crisis){
                    int n=SendFood(Math.Min(floor-food,1+tier+(Mills>0?1:0)),true,deliver);
                    Note=n>0?"开仓赈济 · 入库 "+n+" 份 · 生产暂停":Grain==0?"储备耗尽 · 等待补给":"赈济等待仓位";
                }else Note=alarm?"战时停产":"缺少劳力";
                return;
            }
            int farm=t.Level(TownLife.Farm),stage=Stage(t,shop);
            int goal=Target(pop,t),shortage=Math.Max(0,goal-food);
            int grainLimit=24+4*t.Plan.Tier(CivicPlan.Granary);
            int oreLimit=12+2*stage;
            int buffer=Reserve(t)+Math.Min(8,2*t.Plan.Tier(CivicPlan.Market));
            int target=shortage>0?grainLimit:buffer;
            bool canFarm=Fields>0&&Grain<target;
            bool canMine=Mines>0&&Ore<oreLimit&&food>0;
            if(Charges==0&&stage>=3&&shop.Parts>4&&(canFarm||canMine)&&shop.Spend()){
                Tools++;Charges=6;
            }
            int machines=Charges>0?1:0;
            if(canFarm){
                int n=Math.Min(target-Grain,Math.Min(1+Fields/4,1+pop/12)+farm/3+machines);
                Grain+=n;Harvested+=n;
            }
            if(canMine){
                int n=Math.Min(oreLimit-Ore,Math.Min(Mines,1+pop/24)+stage/4+machines);
                Ore+=n;Mined+=n;
            }
            if(machines>0&&(canFarm||canMine))Charges--;
            // Small settlements may work surplus stone, never their building reserve.
            if(Mines==0&&food>0&&stage>=1&&Ore==0&&shop.Parts<shop.Limit()&&quarry()){
                Ore++;Quarried++;
            }
            int sent=0,made=0;
            if(shortage>0&&Grain>0){
                int rate=1+farm/3+(Mills>0?2:0);
                if(crisis)rate=Math.Max(rate,1+tier+(Mills>0?1:0));
                sent=SendFood(Math.Min(crisis?floor-food:shortage,rate),crisis,deliver);
            }
            if(stage>0&&food>0&&Ore>0){
                int yield=stage>=7?2:1;
                int runs=Math.Min(Math.Min(Ore,1+stage/5+(t.Office.Service==3&&stage>=7?1:0)),(shop.Limit()-shop.Parts)/yield);
                made=runs*yield;
                Ore-=runs;Refined+=runs;Parts+=made;
                shop.Parts+=made;shop.Made+=made;
            }
            Note=crisis&&sent>0?"开仓赈济 · 入库 "+sent+" 份 · 余粮 "+Grain:sent+made>0?"入库  "+sent+" 份粮食   ·   "+made+" 件器件":
                shortage>0&&Grain>0?"等待原版仓库空位":shortage>0&&Fields==0?"缺少耕地":
                food<=0?"缺粮停工":stage==0?"等待本地工业与工坊":Ore==0?"等待原料":"库存充足";
        }
    }
}
