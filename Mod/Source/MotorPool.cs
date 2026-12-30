using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public enum RigKind { Rider, Car, Tank, Gun, Ram, Catapult, Cannon, Howitzer, Rail }
    // A hull is paid for once. Neither its lifetime nor its serial number belongs
    // to its driver. No Actor references go into kingdom data.
    public sealed class Rig
    {
        public static readonly string[] Names={"骑兵","装甲侦察车","主战坦克","自行火炮","冲车","投石机","攻城炮","榴弹炮","电磁重炮"};
        static readonly int[] unlock={4,7,8,9,3,4,6,8,10},price={2,4,7,8,3,4,5,7,10},labour={5,9,14,17,8,10,11,13,18};
        static readonly int[] integrity={48,105,210,115,96,82,115,135,170},magazine={0,18,12,8,0,8,10,12,9},reach={2,7,10,15,3,7,10,13,17};
        static readonly int[] rate={3,2,4,6,3,5,4,5,5},power={12,13,31,38,24,28,41,56,83},screen={45,67,85,60,50,24,31,40,52};
        public RigKind Kind;
        [JsonIgnore] public bool Siege=> (int)Kind>=4;
        public static RigKind BatteryAt(int era)=>era>=10?RigKind.Rail:era>=8?RigKind.Howitzer:era>=6?RigKind.Cannon:era>=4?RigKind.Catapult:RigKind.Ram;
        public int Number,Year,Tier,X,Y,HP,Ammo,Build,Cool,Frags,Shots;
        public long City,Driver=-1;
        [JsonIgnore] public string Status="待命";
        [JsonIgnore] public long Fetch=-1;
        [JsonIgnore] public int Until;
        [JsonIgnore] public bool Left;
        public static int Need(RigKind k){return unlock[(int)k];}
        public static int Cost(RigKind k){return price[(int)k];}
        public static int Time(RigKind k){return labour[(int)k];}
        public int Life(){return integrity[(int)Kind]+(Tier-Need(Kind))*6;}
        public int Clip(){return magazine[(int)Kind];}
        public int Range(){return reach[(int)Kind];}
        public string Name(){return Names[(int)Kind]+" #"+Number;}
        public bool Empty(){return Clip()>0&&Ammo==0;}
        public bool Valid(){
            if((int)Kind<0||(int)Kind>8||Tier<Need(Kind)||Tier>10)return false;
            return Number>0&&X>=0&&Y>=0&&HP>0&&HP<=Life()&&Ammo>=0&&Ammo<=Clip()&&
                Cool>=0&&Cool<=6&&Build>=0&&Build<=Time(Kind)&&Shots>=0&&Frags>=0&&(Build==0||Driver<0);
        }
        public int Absorb(int amount,bool piercing){
            if(amount<=0||HP<=0||Build>0)return 0;
            int pct=screen[(int)Kind];
            int stopped=Math.Min(HP,(int)((long)amount*pct/100));
            HP=Math.Max(0,HP-stopped*(piercing?2:1));
            return stopped;
        }
        public bool Advance(bool factoryReady){
            if(Cool>0)Cool--;
            return Build>0&&factoryReady&&--Build==0;
        }
        public bool Service(Works b){
            if(HP<=0||Build>0||b==null||b.Relocating||b.Tier<Need(Kind)||b.X<0||
                (X-b.X)*(X-b.X)+(Y-b.Y)*(Y-b.Y)>25||
                (HP==Life()&&Ammo==Clip())||!b.Spend())return false;
            HP=Math.Min(Life(),HP+Life()/3);Ammo=Clip();return true;
        }
        [JsonIgnore] public long Pursuit=-1;
        [JsonIgnore] public int RunX,RunY,RunTicks;
        public void Pursue(long target,int x,int y,int d2){
            if(Kind!=RigKind.Rider)return;
            if(Pursuit!=target||RunTicks<=0){
                Pursuit=target;RunX=x;RunY=y;RunTicks=d2>=25?12:0;
            }else RunTicks--;
        }
        public int Lance(int power,Arm defender,bool mounted){
            if(power<=0||Kind!=RigKind.Rider)return power;
            int dx=X-RunX,dy=Y-RunY;
            bool charge=RunTicks>0&&dx*dx+dy*dy>=16;
            RunTicks=0;Pursuit=-1;
            if(defender==Arm.Pike)return Math.Max(1,power/2);
            if(!charge||mounted)return power;
            Status="冲锋破阵";
            return power+(defender==Arm.Missile||defender==Arm.Sapper?24:14);
        }
        public int Fire(int d2,bool wall){
            if(Driver<0||Build>0||HP<=0||Cool>0||Empty()||d2>Range()*Range()||
               Kind==RigKind.Gun&&d2<16||wall&&Kind!=RigKind.Tank&&Kind!=RigKind.Gun&&!Siege||!wall&&Siege)return 0;
            if(Clip()>0)Ammo--;
            Cool=rate[(int)Kind];Shots++;
            int hit=power[(int)Kind]+(Tier-Need(Kind))*2;
            return wall?hit*2/3:hit;
        }
        public static int Priority(RigKind k,Arm role,bool armored,int d2){
            if(k==RigKind.Tank&&armored)return d2-125;
            if(k==RigKind.Gun)return d2-(role==Arm.Sapper||role==Arm.Missile?95:0);
            if(k==RigKind.Rider||k==RigKind.Car)return d2+(role==Arm.Pike?70:role==Arm.Missile||role==Arm.Sapper? -75:0);
            return d2;
        }
    }
    public sealed partial class Realm
    {
        public List<Rig> Motors=new List<Rig>();
        public int MotorSerial,MotorLosses,MotorNext;
        public void ReadMotors(){
            if(Motors==null||Motors.Count>256||MotorSerial<0||MotorLosses<0)throw new FormatException("Motor pool");
            var serials=new HashSet<int>();var crew=new HashSet<long>();
            foreach(var v in Motors)
                if(v==null||!v.Valid()||v.Number>MotorSerial||!serials.Add(v.Number)||v.Driver>=0&&!crew.Add(v.Driver))
                    throw new FormatException("Motor record");
        }
        public static int VehicleLimit(int troops,bool war){return Math.Min(32,troops/(war?4:7));}
        public bool HasSlot(RigKind kind,int troops,bool war){
            int cap=VehicleLimit(troops,war);
            if(Motors.Count<cap)return true;
            // One emergency battery, not a new slot per era.
            return war&&cap>=2&&Motors.Count==cap&&(int)kind>=4&&!Motors.Exists(v=>v.Siege);
        }
        public RigKind NextRig(int tier){
            if(tier<7)return RigKind.Rider;
            if(tier<8)return RigKind.Car;
            int tanks=0,cars=0,guns=0;
            foreach(var v in Motors){
                if(v.Kind==RigKind.Tank)tanks++;
                if(v.Kind==RigKind.Car)cars++;
                if(v.Kind==RigKind.Gun)guns++;
            }
            if(tanks==0)return RigKind.Tank;
            if(cars*2<tanks)return RigKind.Car;
            if(tier>=9&&guns*2<tanks)return RigKind.Gun;
            return RigKind.Tank;
        }
        public Rig CommissionRig(Works b,RigKind kind,int x,int y,int troops,bool war){
            int age=FieldDoctrine.Age(Tech);
            if(b==null||b.X<0||b.Relocating||Math.Min(b.Tier,age)<Rig.Need(kind)||x<0||y<0||
                Tick<MotorNext||!HasSlot(kind,troops,war)||Motors.Exists(m=>m.City==b.City&&m.Build>0)||
                b.Parts<=Rig.Cost(kind)||!b.Spend(Rig.Cost(kind)))return null;
            var v=new Rig{Kind=kind,City=b.City,Number=++MotorSerial,Tier=age,X=x,Y=y,Year=1+Tick/60,Build=Rig.Time(kind)};
            v.HP=v.Life();v.Ammo=v.Clip();Motors.Add(v);MotorNext=Tick+(war?12:26);
            return v;
        }
    }
}
