using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    // These are simulation counters, never a bonus persisted into the next war.
    public sealed partial class Fort
    {
        [JsonIgnore] public int Stops,Screened,Denied,Returns,StormHits;
        [JsonIgnore] public int ContactUntil,ContactX,ContactY;
        [JsonIgnore] int[] wearTick,wearSpent;
        public void Contact(int now,WallCell c){
            ContactUntil=now+10;ContactX=c.X;ContactY=c.Y;
        }
        public static int Sample(int from,int delta,int i,int length){
            return from+(delta<0?-1:1)*((Math.Abs(delta)*i+length/2)/length);
        }
        // Small arms, monsters and infantry compete for the same narrow face.
        // Rams, engineers, cannon and explosions do NOT share this budget.
        public int Wear(int part,int clock,int force){
            if(wearTick==null||wearTick.Length!=Tier.Length){
                wearTick=new int[Tier.Length];wearSpent=new int[Tier.Length];
            }
            if(wearTick[part]!=clock){wearTick[part]=clock;wearSpent[part]=0;}
            int limit=Tier[part]<4?4:Tier[part]<7?3:2;
            int hit=Math.Max(0,Math.Min(force,limit-wearSpent[part]));
            wearSpent[part]+=hit;return hit;
        }
        // A sapper pushing on foot still needs space. Double damage against
        // gates belongs to deployed machines, not to every movement retry.
        public int Press(int part,int tick,int power){
            int hit=Wear(part,tick,power);
            if(hit>0)Assault(part,false,hit);
            return hit;
        }
        public static int FootBlow(int force,int tier,int guards,bool engineer){
            if(engineer)return Math.Max(1,force-guards-tier/5);
            return Math.Max(1,(force+1)/2-guards-tier/4);
        }
        public static float Cover(int tier,bool blast,bool close){
            if(blast)return Math.Min(.72f,.36f+.035f*tier);
            return close?1f:Math.Min(.96f,.76f+.025f*tier);
        }
        public static int Volley(int tier,int distance,bool gate){
            int hit=TowerHit(tier,distance,true,true);
            return hit==0?0:hit+(gate?2:1)+tier/2;
        }
        public static int Sally(int men,int tier,bool thorn){
            return men<=0?0:2+Math.Min(men,3)*2+tier/3+(thorn?2:0);
        }
        public static int Ram(int power,bool trained,int tier){
            if(power<=0)return 0;
            return trained?power:Math.Max(1,power*2/(tier>=4?5:3));
        }
        // Only actual return fire rallies the town. A distant unit wandering
        // through a suburb cannot take it while the front is still fighting.
        [JsonIgnore] public int RallyUntil;
        public void ReturnFire(int now,int tier){
            Returns++;
            if(Primary)RallyUntil=Math.Max(RallyUntil,now+12+2*Math.Min(10,tier));
        }
        public bool RequiresAdvance(int now,int d2){
            return d2>25&&now<RallyUntil;
        }
        public void TransferWatch(){
            partialPoints.Clear();
            ContactUntil=RallyUntil=Quiet=0;
            Guards=Posted=Stops=Screened=Denied=Returns=StormHits=0;
        }
        // A posted guard can contest occupation close to his frontage. No
        // global invulnerability: troops behind the screen or at the objective
        // still receive full credit. Fractional points carry per attacking side.
        public static bool Flank(int attackerToCity,int guardToCity,int separation){
            return attackerToCity>25&&guardToCity<attackerToCity&&separation<=64;
        }
        public static int Contest(int points,ref int remainder){
            int half=points/2;
            remainder+=points%2;
            if(remainder>=2){half++;remainder=0;}
            return half;
        }
        // Keep every third file in contact with the defenders. The other two
        // must not stop just because the defenders can be seen across a gap.
        public static bool PressGap(long id,int distance2,bool objective,bool engaged,int health,int max){
            if(distance2>(objective?484:100)||health<=0)return false;
            return !engaged||distance2<=25&&id%3!=0&&health*3L>=max;
        }
        // An unbuilt frontage is a potential route, NOT a breach or a repair job.
        // Pending construction and corners do not provide a reliable passage.
        public bool UnbuiltLane(int i,out int nx,out int ny){
            nx=ny=0;
            if(Cells==null||Cells.Length<4||Terrain==null||Stones==null||
                i<0||i>=Cells.Length||!Terrain[i]||Stones[i]!=0)return false;
            int n=Cells.Length;var c=Cells[i];
            if(c.Part==Job||Tier[c.Part]!=0||Hp[c.Part]!=0)return false;
            var a=Cells[(i+n-1)%n];var b=Cells[(i+1)%n];
            if(a.X==c.X&&b.X==c.X&&Math.Abs(a.Y-c.Y)==1&&a.Y+b.Y==2*c.Y)nx=1;
            if(a.Y==c.Y&&b.Y==c.Y&&Math.Abs(a.X-c.X)==1&&a.X+b.X==2*c.X)ny=1;
            return nx+ny==1;
        }
        // Only commissioned tiles count towards battle damage.
        public bool Breached(int i){
            if(Cells==null||i<0||i>=Cells.Length||!Terrain[i])return false;
            int part=Cells[i].Part;
            return Tier[part]>0&&(Hp[part]==0||Stones!=null&&Stones[i]==0);
        }
        public static bool CanRelieve(bool local,bool contact,bool inTown,int distance2){
            return local||contact&&inTown&&distance2<=18*18;
        }
        public static int Shoulder(int dx,int dy,int ax,int ay,bool broken){
            if(!broken)return 0;
            // Once a post on one side has been filled, cover the other side.
            return dx*ax+dy*ay<0?1800:0;
        }
        [JsonIgnore] readonly System.Collections.Generic.Dictionary<long,int> partialPoints=new System.Collections.Generic.Dictionary<long,int>();
        public int Contest(long enemy,int points){
            partialPoints.TryGetValue(enemy,out int partialPoint);
            int allowed=Contest(points,ref partialPoint);
            if(partialPoint==0)partialPoints.Remove(enemy);else partialPoints[enemy]=partialPoint;
            Denied+=points-allowed;return allowed;
        }
    }
}
