using System;
namespace Tides.Naval
{
    public enum Arm { Line, Pike, Missile, Wing, Sapper }
    public enum Train { Ram, Thrower, Cannon, Howitzer, Rail }
    public enum Drill { Hold, Guard, Flank, FallBack, Salvo }
    public static class FieldDoctrine
    {
        static readonly string[,] Gear={
            {"部落战士","猎矛手","投石手","斥候","筑垒手"},
            {"木盾兵","石矛手","猎弓手","斥候","筑垒手"},
            {"铜盾兵","长矛兵","弓箭手","轻装兵","破门手"},
            {"重装步兵","铁矛兵","强弓手","游骑兵","攻城工兵"},
            {"重甲卫士","长枪方阵","弩手","突击骑兵","机弩工兵"},
            {"火绳枪兵","长枪卫队","火枪手","龙骑兵","炮兵"},
            {"步枪兵","刺刀兵","线膛射手","机动骑兵","野战炮兵"},
            {"突击步兵","反装甲兵","机枪手","装甲突击队","榴弹炮兵"},
            {"合成步兵","反坦克组","精确射手","机械化侦察","自行炮兵"},
            {"动力装甲兵","电磁长枪兵","脉冲射手","无人突击队","轨道炮兵"}
        };
        static readonly string[] Machines={"冲车","投石机","攻城炮","榴弹炮","电磁重炮"};
        public static string Machine(Train k){return Machines[(int)k];}
        public static string Kit(int era,Arm a){return Gear[era-1,(int)a];}
        public static int Age(int[] tech){
            return Math.Max(1,Math.Min(10,Math.Min(tech[1],Math.Min(tech[3]+1,tech[4]))));
        }
        // The same physical soldier keeps their billet across saves and
        // casualties. Locked specialities serve as ordinary infantry.
        public static Arm Branch(long id,int era){
            int i=(int)((ulong)id%10);
            if(i==1||i==6)return Arm.Pike;
            if(i==2||i==7)return Arm.Missile;
            if((i==3||i==8)&&era>=4)return Arm.Wing;
            if((i==4||i==9)&&era>=3)return Arm.Sapper;
            return Arm.Line;
        }
        public static int Range(int era){return era<2?4:era<5?6:era<7?8:era<9?10:12;}
        public static int Cycle(int era){return era<=5?5:era==6?6:era<=8?4:3;}
        public static int HitPercent(Arm from,int a,Arm to,int b,bool close){
            int p=100+Math.Max(-24,Math.Min(42,(a-b)*6));
            if(to==Arm.Line)p-=close?8:16;
            if(from==Arm.Pike&&to==Arm.Wing&&close)p+=38;
            if(from==Arm.Wing&&to==Arm.Pike&&close)p-=28;
            if(from==Arm.Wing&&(to==Arm.Missile||to==Arm.Sapper)&&close)p+=24;
            if(from==Arm.Missile&&close)p-=18;
            return Math.Max(50,Math.Min(165,p));
        }
        public static int CoverDamage(int era,int defence,Arm target,bool screen,int hp){
            int power=2+era+(screen?2:0);
            return Math.Min(Math.Max(1,hp/7),Math.Max(1,power*HitPercent(Arm.Missile,era,target,defence,false)/100));
        }
        public static Drill Order(Arm role,int era,int health,int distance2,bool screen,bool friendExposed){
            if(health<=24&&distance2<64)return Drill.FallBack;
            if(role==Arm.Missile){
                if(distance2<=9&&!screen)return Drill.FallBack;
                if(distance2>=9&&distance2<=Range(era)*Range(era))return Drill.Salvo;
            }
            if(role==Arm.Wing&&distance2>9&&screen)return Drill.Flank;
            if((role==Arm.Line||role==Arm.Pike)&&distance2>4&&friendExposed)return Drill.Guard;
            return Drill.Hold;
        }
        public static Train Machine(int era,bool specialist,bool gate){
            if(!specialist||era<4||era<6&&gate)return Train.Ram;
            return era<6?Train.Thrower:era<8?Train.Cannon:era<10?Train.Howitzer:Train.Rail;
        }
        public static int Reach(int era){return era<4?2:era<6?6:era<8?8:11;}
        public static int SiegeForce(int men,int era,int guards,bool gate,int turns,bool specialist,bool covered){
            int force=AssaultRules.Force(men,era,guards,gate,turns);
            if(force<=0)return 0;
            var k=Machine(era,specialist,gate);
            if(!specialist)force=Math.Max(1,force*2/3);
            else force+=k==Train.Ram?gate?3:1:2+(int)k*2;
            return force+(covered&&specialist?2:0);
        }
    }
}
