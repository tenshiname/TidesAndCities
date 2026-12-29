using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    // Military stores are distinct from native civilian food. Parts, unlike
    // provisions, are paid for by the existing workshop ledger.
    public sealed class Depot
    {
        public long City;
        public int Food,Ammo,Kits,Converted,Reloaded,Repairs;
        public const int FoodMax=96,AmmoMax=144,KitMax=24;
        public bool Valid(){
            return City>=0&&Food>=0&&Food<=FoodMax&&Ammo>=0&&Ammo<=AmmoMax&&Kits>=0&&Kits<=KitMax&&
                Converted>=0&&Reloaded>=0&&Repairs>=0;
        }
        public void Produce(bool fed,bool surplus,bool besieged,int population,int age,Works shop){
            if(population<=0)return;
            int grain=!fed?0:besieged?1:1+Math.Min(4,population/24)+(surplus?2:0);
            Food=Math.Min(FoodMax,Food+grain);
            // A small manual output keeps preindustrial armies playable.
            if(!besieged){
                Ammo=Math.Min(AmmoMax,Ammo+(age<5?4:2));
                Kits=Math.Min(KitMax,Kits+1);
            }
            if(shop==null||shop.City!=City||shop.Tier<1||shop.X<0||shop.Relocating||
               shop.Parts<=2||besieged||Ammo>=AmmoMax/2&&Kits>=KitMax/2||!shop.Spend())return;
            Converted++;
            Ammo=Math.Min(AmmoMax,Ammo+8+shop.Tier*2);
            Kits=Math.Min(KitMax,Kits+2+shop.Tier/3);
        }
        public bool SpendAmmo(int n){
            if(n<=0||Ammo<n)return false;
            Ammo-=n;return true;
        }
        public int Readiness(int distance,int reach){
            // Penalize a long route when the source lacks a reserve.
            return Math.Min(12,Food/3)+Math.Min(10,Ammo/4)-(distance>reach?(Food<12?28:12):0);
        }
        public void Service(Contact c){
            if(!c.AtDock)return;
            var ship=c.Ship;
            if(c.Job!=Duty.Transport){
                int count=Math.Min(Math.Min(Ammo,8),Math.Max(0,c.Plan.Ammo-ship.Ammo));
                Ammo-=count;ship.Ammo+=count;Reloaded+=count;
                if(c.Job==Duty.Carrier&&ship.Sorties<3&&SpendAmmo(2)){ship.Sorties++;Reloaded+=2;}
            }
            if((c.Life<100||ship.Fire+ship.Leak+ship.Engine+ship.Jammed>0)&&Kits>0){
                Kits--;Repairs++;ship.Fire=ship.Engine=ship.Leak=ship.Jammed=0;c.Repair+=5;
            }
        }
    }

    public enum SupplyPath { Waiting, Open, Long, Raided, Closed, NoBase, NoEscort }
    public sealed class SupplyTrain
    {
        public long Source=-1,Target=-1;
        public int Food,Ammo,Distance,Need,Hunger,Loads,Missed;
        public SupplyPath Path;
        public bool Valid(){
            return Food>=0&&Food<=36&&Ammo>=0&&Ammo<=48&&Hunger>=0&&Hunger<=100&&Need>=0&&
                Need<=36&&Loads>=0&&Missed>=0&&(uint)Path<=(uint)SupplyPath.NoEscort;
        }
        public static SupplyPath Route(bool origin,bool sea,bool closed,bool escorted,bool raided,int distance){
            if(!origin)return SupplyPath.NoBase;
            if(sea&&closed)return SupplyPath.Closed;
            if(raided)return SupplyPath.Raided;
            if(sea&&!escorted)return SupplyPath.NoEscort;
            return distance>(sea?105:65)?SupplyPath.Long:SupplyPath.Open;
        }
        public static string Describe(SupplyPath path){
            switch(path){
                case SupplyPath.Open:return "畅通";
                case SupplyPath.Long:return "远程减运";
                case SupplyPath.Raided:return "沿线遇敌";
                case SupplyPath.Closed:return "母港封锁";
                case SupplyPath.NoBase:return "失去据点";
                case SupplyPath.NoEscort:return "缺少护航";
                default:return "待命";
            }
        }
        public bool Starved(){return Hunger>=3;}
        public bool Ready(){return Food>=Need&&Need>0&&Ammo>=2;}
        public int Strength(int value){
            return Hunger==0?value:Math.Max(1,value*(Hunger==1?85:Hunger==2?70:50)/100);
        }
        public bool SpendAmmo(int n){
            if(n<=0||Ammo<n)return false;
            Ammo-=n;return true;
        }
        // One pulse per five simulation rounds. A broken link consumes the
        // carried reserve first; it never deletes the country's depot stock.
        public void Pulse(Depot source,SupplyPath path,int distance,int men,int organization,bool consume){
            Path=source==null?SupplyPath.NoBase:path;Distance=distance;
            Need=Math.Min(36,Math.Max(1,(men+5)/6));
            if(source!=null&&(Path==SupplyPath.Open||Path==SupplyPath.Long)){
                int capacity=4+organization;
                if(Path==SupplyPath.Long)capacity=Math.Max(1,capacity/2);
                int food=Math.Min(source.Food,Math.Min(capacity,Math.Max(0,Math.Min(36,Need*5)-Food)));
                int rounds=Math.Min(source.Ammo,Math.Min(capacity*2,Math.Max(0,Math.Min(48,8+men)-Ammo)));
                Food+=food;Ammo+=rounds;source.Food-=food;source.Ammo-=rounds;
                if(food+rounds>0)Loads++;
            }else Missed++;
            if(!consume)return;
            Hunger=Food>=Need?0:Math.Min(100,Hunger+1);
            Food=Math.Max(0,Food-Need);
        }
        public void Return(Depot depot){
            if(depot!=null&&depot.City==Source){
                depot.Food=Math.Min(Depot.FoodMax,depot.Food+Food);
                depot.Ammo=Math.Min(Depot.AmmoMax,depot.Ammo+Ammo);
            }
            Food=Ammo=0;
        }
    }

    public sealed partial class Realm
    {
        public List<Depot> Depots=new List<Depot>();
        public SupplyTrain Train=new SupplyTrain();
        public Depot Store(long id){return Depots.Find(d=>d.City==id);}
        public void ReadSupply(){
            if(Depots==null||Depots.Count>4096||Train==null||!Train.Valid()||
               Expedition!=null&&(Expedition.Cargo==null||!Expedition.Cargo.Valid()))throw new FormatException("Supply train");
            var used=new HashSet<long>();
            foreach(var d in Depots)if(d==null||!d.Valid()||!used.Add(d.City))throw new FormatException("City depot");
        }
    }
}
