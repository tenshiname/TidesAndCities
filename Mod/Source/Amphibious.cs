using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    public enum BeachStage { Muster, Crossing, Assault, Return }
    public sealed class Landing
    {
        public long Transport,Enemy,Target,OriginPort;
        public SupplyTrain Cargo=new SupplyTrain();
        public int Quay,Shore,Beach,SeaGate,Start,Changed,Closest=int.MaxValue;
        public BeachStage Stage;
        public bool Pickup;
        public List<long> Soldiers=new List<long>();
        public int Landed,BlockedRounds;
        public static int Strength(int available,int era)
        {
            if(available<4||era<3)return 0;
            return Math.Min(available/2,Math.Min(12,2+era));
        }
        // Don't count the entire home army as landed strength. A relief mission to
        // an existing foothold is different from an unsupported first wave.
        public static bool CanLand(int wave,int guards,int lead,bool foothold){
            if(wave<2)return false;
            int power=wave*(10+Math.Max(-4,Math.Min(6,lead*2)));
            return guards*6<=power+(foothold?60:0);
        }
        public static int BeachValue(int voyage,int inland,int wall,bool defended,bool sameIsland)
        {
            return (int)Math.Sqrt(voyage)+2*(int)Math.Sqrt(inland)+wall*3+(defended?130:0)+(sameIsland?160:0);
        }
        public bool Depart(int boarded,int tick)
        {
            return boarded>=2&&(boarded>=Soldiers.Count||tick-Start>=18);
        }
        public bool Stranded(int distance,int tick)
        {
            if(distance<Closest){Closest=distance;Changed=tick;}
            return tick-Changed>40;
        }
        // Cargo is reserved on the quay until troops actually embark.
        public int Release(Depot home){
            if(Stage!=BeachStage.Muster)return 65;
            Cargo.Return(home);
            return 8;
        }
        public void Change(BeachStage stage,int tick){Stage=stage;Changed=tick;Closest=int.MaxValue;}
        public string Label {get{return Pickup?"接应回援":Stage==BeachStage.Muster?"港口集结":Stage==BeachStage.Crossing?"抢滩航渡":Stage==BeachStage.Assault?"夺取滩头":"撤回母港";}}
    }
    public sealed partial class Realm
    {
        public Landing Expedition;
        public int NextExpedition;
    }
    public static class AssaultRules
    {
        public static int Force(int men,int tech,int guards,bool gate,int turns)
        {
            if(men<2||turns<2)return 0;
            int attack=Math.Min(6,men)*(tech>=7?3:tech>=4?2:1);
            return Math.Max(1,attack+Math.Min(4,turns/3)+(gate?2:0)-Math.Min(4,guards));
        }
        public static bool CanOccupy(int fighters,int defenders,bool entered,bool hostile)
        {return hostile&&entered&&fighters>=2&&fighters>defenders;}
        public static bool NeedsDeathCheck(int health,bool alive,bool invulnerable,bool inside,int consecutive)
        {return alive&&health<=0&&!invulnerable&&!inside&&consecutive>=2;}
    }
}
