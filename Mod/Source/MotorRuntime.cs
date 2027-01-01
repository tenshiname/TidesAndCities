using System;
using System.Collections.Generic;
using life.taxi;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly Dictionary<long,Rig> mounted=new Dictionary<long,Rig>();
        readonly HashSet<long> dispatched=new HashSet<long>();
        readonly HashSet<int> parking=new HashSet<int>();
        readonly List<int[]> gunFire=new List<int[]>();
        int motorPaint;
        bool Driving(Actor a){return a!=null&&mounted.TryGetValue(a.getID(),out var rig)&&rig.HP>0;}
        static Works Garage(Entry e,Rig v){
            Works result=null;int best=int.MaxValue;
            foreach(var b in e.R.Shops){
                if(b.X<0||b.Tier<Rig.Need(v.Kind)||b.Relocating)continue;
                int dx=b.X-v.X,dy=b.Y-v.Y,d=dx*dx+dy*dy;
                if(d<best&&Tile(v.X,v.Y)?.isSameIsland(Tile(b.X,b.Y))==true){best=d;result=b;}
            }
            return result;
        }
        void OrderMotor(Entry e){
            var r=e.R;int age=e.Army.Age;
            if(age<3||r.Tick<r.MotorNext||!r.HasSlot(RigKind.Ram,e.Army.Total,e.War))return;
            foreach(var b in r.Shops){
                if(b.Tier<3||b.X<0||b.Relocating)continue;
                var town=e.K.cities.Find(t=>t.id==b.City);
                if(town==null||town.isInDanger()||!town.hasAnyFood())continue;
                var weapon=Rig.BatteryAt(Math.Min(b.Tier,age));
                int artillery=0;bool modern=false;
                foreach(var v0 in r.Motors)if(v0.Siege){artillery++;if(v0.Kind==weapon)modern=true;}
                bool need=e.War&&(!modern||artillery<Math.Min(3,1+e.Army.Total/90));
                if(!need&&Math.Min(b.Tier,age)<4)continue;
                var kind=need?weapon:r.NextRig(Math.Min(b.Tier,age));
                if(b.Parts<=Rig.Cost(kind)||r.Motors.Exists(m=>m.City==b.City&&m.Build>0))continue;
                for(int i=-2;i<=3;i++)for(int j=-2;j<=3;j++){
                    if(i>=0&&i<=1&&j>=0&&j<=1)continue;
                    var t=Tile(b.X+i,b.Y+j);
                    if(!Land(t)||t.zone_city!=town||t.hasBuilding()||parking.Contains(Key(t))||
                        !t.isSameIsland(town.getTile()))continue;
                    var v=r.CommissionRig(b,kind,t.x,t.y,e.Army.Total,e.War);
                    if(v==null)continue;
                    parking.Add(Key(t));v.Status="组装中";
                    r.Note=v.Name()+" · 投产，消耗 "+Rig.Cost(kind)+" 器件";return;
                }
            }
        }
        static bool AvailableDriver(Actor a,Entry e){
            return Soldier(a,e.K)&&Land(a.current_tile)&&!Assigned(e,a)&&TaxiManager.getRequestForActor(a)==null;
        }
        void AssignDriver(Entry e,Rig v){
            var place=Tile(v.X,v.Y);if(!Land(place)){v.HP=0;return;}
            Actor best=null;int score=int.MaxValue;
            foreach(var a in e.Troops){
                if(!AvailableDriver(a,e)||dispatched.Contains(a.getID()))continue;
                int d=D(place,a.current_tile);
                if(d>3600||!place.isSameIsland(a.current_tile))continue;
                var desired=v.Kind==RigKind.Gun||v.Siege?Arm.Sapper:Arm.Wing;
                if(d>2&&v.Fetch==a.getID()&&clock<v.Until)d-=5000;
                else if(d>2&&v.Fetch==a.getID()&&clock<v.Until+15)continue;
                else if(d>2&&FieldDoctrine.Branch(a.getID(),e.Army.Age)!=desired)d+=24;
                if(d<score){score=d;best=a;}
            }
            v.Status="等待乘员";
            if(best==null)return;
            long id=best.getID();dispatched.Add(id);
            if(D(place,best.current_tile)>2||!FieldLane(best.current_tile,place)){
                if(v.Fetch!=id||clock>=v.Until){v.Fetch=id;v.Until=clock+36;}
                if(!best.is_moving||(clock+v.Number)%6==0)best.goTo(place);
                v.Status="乘员集结";return;
            }
            v.Driver=id;v.Fetch=-1;mounted[id]=v;v.Status="就绪";
            FieldNote(e,v.Name()+" · 乘员就位",place);
        }
        void MountForces(){
            mounted.Clear();dispatched.Clear();parking.Clear();gunFire.Clear();
            foreach(var e in current)if(e.Error==null)
            foreach(var v in e.R.Motors){
                parking.Add(Site.Key(v.X,v.Y));
                if(v.Driver<0||v.HP<=0)continue;
                var a=World.world.units.get(v.Driver);
                if(!AvailableDriver(a,e)||!dispatched.Add(v.Driver)){v.Driver=-1;continue;}
                v.X=a.current_tile.x;v.Y=a.current_tile.y;
                mounted[v.Driver]=v;v.Status="巡逻";
            }
            foreach(var e in current)if(e.Error==null){
                foreach(var v in e.R.Motors){
                    if(v.HP<=0)continue;
                    if(Tile(v.X,v.Y)==null){v.HP=0;continue;}
                    bool active=true;
                    if(v.Build>0){
                        var shop=e.R.Shops.Find(b=>b.City==v.City);
                        if(shop==null){v.HP=0;continue;}
                        active=shop.X>=0&&!shop.Relocating&&shop.Tier>=Rig.Need(v.Kind);
                        v.Status=active?"组装中":"停工";
                    }
                    if(v.Advance(active))FieldNote(e,v.Name()+" · 出厂",Tile(v.X,v.Y));
                    if(v.Build>0)continue;
                    var yard=v.Siege&&v.Driver<0?Garage(e,v):null;
                    if(v.Siege&&v.Driver<0&&(v.Empty()||v.HP*4<v.Life()||SiegeGoal(e,v)==null)&&
                        (yard==null||D(Tile(v.X,v.Y),Tile(yard.X,yard.Y))<=25)){
                        v.Status=yard==null?"就地停放":"工坊待命";
                        if((v.HP<v.Life()||v.Empty())&&(clock+v.Number)%5==0&&v.Service(Garage(e,v)))v.Status="整补";
                        continue;
                    }
                    if(v.Driver<0)AssignDriver(e,v);
                    if(v.HP>0&&v.Cool==0&&(v.Empty()||v.HP*2<v.Life()||!e.War&&v.HP<v.Life())&&
                        (clock+v.Number)%5==0&&v.Service(Garage(e,v)))v.Status="整补";
                }
                OrderMotor(e);
            }
        }
        // Absorption is applied once, after wall interception. Overflow always
        // reaches the real soldier, who can survive the loss of their mount.
        int AbsorbRig(Actor victim,int amount,bool pierce){
            Rig v;
            if(victim==null||victim.is_invincible||!mounted.TryGetValue(victim.getID(),out v)||v.HP<=0)return 0;
            return v.Absorb(amount,pierce);
        }
        void HurtTroop(Actor a,int damage,bool piercing=false,long side=-1,string source=null){
            if(!Live(a)||a.is_invincible||damage<=0)return;
            var hit=BeforeImpact(a,side,0,source);
            int hp=damage-AbsorbRig(a,damage,piercing);
            if(hp>0)a.changeHealth(-Math.Min(hp,a.getHealth()));
            AfterWeapon(a,hit);
            if(a.getHealth()<=0)a.checkDeath();
        }
        void RetireMotors(){
            foreach(var e in current)if(e.Error==null){
                var list=e.R.Motors;
                for(int i=list.Count-1;i>=0;i--){
                    var v=list[i];
                    if(v.Driver>=0&&!Live(World.world.units.get(v.Driver))){mounted.Remove(v.Driver);v.Driver=-1;}
                    if(v.HP>0)continue;
                    mounted.Remove(v.Driver);e.R.MotorLosses++;
                    var t=Tile(v.X,v.Y);
                    if(t!=null){
                        FieldNote(e,v.Name()+" · 损失",t);
                        SoundAt(v.X,v.Y,v.Kind==RigKind.Rider?Cue.Ram:Cue.Gun);
                        gunFire.Add(new[]{v.X,v.Y,v.X,v.Y,4});
                    }
                    list.RemoveAt(i);
                }
            }
        }
    }
}
