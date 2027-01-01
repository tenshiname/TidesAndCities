using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        Actor MotorTarget(Entry e,Rig v,WorldTile t){
            if(!e.UnderRaid&&!NearArmy(e,t,18))return null;
            int best=int.MaxValue;Actor target=null;
            for(int x=(v.X-18)>>4;x<=(v.X+18)>>4;x++)
            for(int y=(v.Y-18)>>4;y<=(v.Y+18)>>4;y++){
                List<Actor> units;
                if(!shoreUnits.TryGetValue(Site.Key(x,y),out units))continue;
                foreach(var u in units){
                    if(!Live(u)||u.is_invincible||u.kingdom==null||u.kingdom==e.K)continue;
                    bool raid=v.Kind==RigKind.Rider&&raiders.Contains(u.kingdom)&&
                        (e.K.isEnemy(u.kingdom)||u.kingdom.isEnemy(e.K));
                    if(!raid&&!Hostile(e.K.id,u.kingdom.id))continue;
                    var p=u.current_tile;int d=D(t,p);
                    if(d>324||!t.isSameIsland(p))continue;
                    Arm arm=raid?Arm.Line:FieldDoctrine.Branch(u.getID(),states[u.kingdom.id].Army.Age);
                    int score=Rig.Priority(v.Kind,arm,Driving(u),d);
                    if(v.Kind==RigKind.Rider){
                        if(v.Pursuit==u.getID()&&v.RunTicks>0)score-=85;
                        if(Driving(u))score+=75;
                    }else if(d>v.Range()*v.Range()||v.Kind==RigKind.Gun&&d<16)score+=400;
                    if(shelled.Contains(u))score+=200;
                    if(score>=best||!FieldLane(t,p))continue;
                    best=score;target=u;
                }
            }
            return target;
        }
        bool MotorSiege(Entry e,Rig v,WorldTile from){
            if(v.Cool>0||v.Empty()||blocking==null||v.Kind==RigKind.Rider||v.Kind==RigKind.Car)return false;
            Barrier choice=null;WorldTile site=null;
            int best=int.MaxValue,range=v.Range();
            for(int y=-range;y<=range;y++)for(int x=-range;x<=range;x++){
                int d=x*x+y*y;if(d>range*range||v.Kind==RigKind.Gun&&d<16)continue;
                var p=Tile(v.X+x,v.Y+y);Barrier b;
                if(p==null||!blocking.TryGetValue(p,out b)||!b.Enemies.Contains(e.K)||!b.Standing(p)||!from.isSameIsland(p))continue;
                int score=d+b.Fort.Hp[b.Cell.Part]-(b.Cell.Gate?85:0);
                if(score>=best||!FieldLane(from,p))continue;
                choice=b;site=p;best=score;
            }
            if(choice==null||choice.Fort.Primary&&(InsideRing(choice.Fort,from)||Opening(choice.Fort,from)!=null))return false;
            int hit=v.Fire(D(from,site),true);if(hit<=0)return false;
            var f=choice.Fort;var cell=choice.Cell;int before=f.Hp[cell.Part];
            f.Assault(cell.Part,cell.Gate,states[choice.Owner].R.Impact(cell.Gate,hit));
            bool breach=f.Hp[cell.Part]==0;
            if(breach){breachCount++;e.R.BreachReward();}
            WallImpact(f,cell,before-f.Hp[cell.Part],v.Kind!=RigKind.Ram,e.K.id);e.Army.Strikes++;
            v.Status=breach?"打开缺口":"炮击城防";
            FieldNote(e,v.Name()+" · "+v.Status+" −"+(before-f.Hp[cell.Part]),site);
            if(v.Kind==RigKind.Ram){v.Status=breach?"城门突破":"冲撞";engineSalvos++;SoundAt(v.X,v.Y,Cue.Ram);}
            else {if(v.Siege)engineSalvos++;MotorFlash(v,site);}
            return true;
        }
        void MotorFlash(Rig v,WorldTile p){
            v.Left=p.x<v.X;
            gunFire.Add(new[]{v.X,v.Y,p.x,p.y,(int)v.Kind});
            SoundAt(v.X,v.Y,v.Kind==RigKind.Rider?Cue.Ram:v.Kind==RigKind.Car?Cue.Launch:Cue.Gun);
        }
        // Yield a firing lane to the earlier hull. This is a movement order,
        // not a hard collision rule: a narrow gateway must remain passable.
        bool Spread(Entry e,Rig v,Actor a,WorldTile target){
            if(v.Kind==RigKind.Rider||a.is_moving||v.Cool==0)return false;
            bool packed=false;
            foreach(var ally in e.R.Motors){
                if(ally==v||ally.HP<=0||ally.Build>0||ally.Number>v.Number)continue;
                int x=ally.X-v.X,y=ally.Y-v.Y;
                if(x*x+y*y<6){packed=true;break;}
            }
            if(!packed)return false;
            int dx=Math.Sign(target.x-v.X),dy=Math.Sign(target.y-v.Y);
            for(int i=0;i<3;i++){
                int side=i==2?0:((i+v.Number)%2==0?2:-2);
                int x=v.X-dx+dy*side,y=v.Y-dy-dx*side;
                bool free=true;
                foreach(var other in e.R.Motors)if(other!=v){
                    int ox=other.X-x,oy=other.Y-y;
                    if(ox*ox+oy*oy<5){free=false;break;}
                }
                if(free&&Redirect(a,x,y)){v.Status="展开阵线";return true;}
            }
            return false;
        }
        WorldTile SiegeGoal(Entry e,Rig v){
            var p=e.R.Council;
            if(!e.War||p.Aim!=WarAim.March||!states.TryGetValue(p.Enemy,out var enemy))return null;
            var city=CouncilCity(enemy,p.Target);var t=Tile(v.X,v.Y);
            if(t==null||city?.getTile()==null||!city.getTile().isSameIsland(t))return null;
            foreach(var f in enemy.R.Forts)if(f.City==city.id&&f.Primary&&f.Cells!=null&&f.CountBuilt()>0&&
                !InsideRing(f,t)&&Opening(f,t)==null)return Approach(enemy,city,t,out _,out _);
            return null;
        }
        void DriveEngine(Entry e,Actor driver,Rig v){
            // A crew already in contact can complete its blow even when
            // the theatre changes from March to Relief on this very tick.
            if(e.War&&4*v.HP>=v.Life()&&MotorSiege(e,v,driver.current_tile))return;
            var goal=SiegeGoal(e,v);
            if(goal!=null&&!v.Empty()&&4*v.HP>=v.Life()){
                if(D(driver.current_tile,goal)<=v.Range()*v.Range()&&v.Cool>0){v.Status="装填";return;}
                v.Status="向城门推进";
                if(!driver.is_moving||(clock+v.Number)%7==0)Send(driver,goal,1);
                return;
            }
            var yard=Garage(e,v);v.Status="返回工坊";
            if(yard!=null&&D(driver.current_tile,Tile(yard.X,yard.Y))>16){
                if(!driver.is_moving||clock%7==0)Send(driver,Tile(yard.X,yard.Y),3);
                return;
            }
            if(driver.current_tile.hasBuilding()&&yard!=null){Send(driver,Tile(yard.X,yard.Y),0);return;}
            v.Status="停放";mounted.Remove(v.Driver);dispatched.Remove(v.Driver);v.Driver=v.Fetch=-1;
            if(yard!=null)v.Service(yard);
        }
        void MotorActions(){
            IndexShoreUnits();
            foreach(var e in current)if(e.Error==null)
            foreach(var v in e.R.Motors){
                if(v.Driver<0||v.HP<=0)continue;
                var a=World.world.units.get(v.Driver);if(!Soldier(a,e.K))continue;
                var t=a.current_tile;
                if(v.Siege){DriveEngine(e,a,v);continue;}
                if(v.Empty()||v.HP*4<v.Life()){
                    var b=Garage(e,v);
                    v.Status=b==null?"缺少补给点":"回厂整补";
                    if(b!=null&&(!a.is_moving||clock%5==0))a.goTo(Tile(b.X,b.Y));
                    if(b!=null||v.Empty())continue;
                }
                if(!e.War&&!(e.UnderRaid&&v.Kind==RigKind.Rider)){v.Pursuit=-1;continue;}
                var target=MotorTarget(e,v,t);
                int d=target==null?int.MaxValue:D(t,target.current_tile);
                bool outOfReach=d>v.Range()*v.Range()||v.Kind==RigKind.Gun&&d<16;
                if(v.Cool==0&&(outOfReach||v.Kind==RigKind.Gun)&&MotorSiege(e,v,t))continue;
                if(target==null){v.Pursuit=-1;continue;}
                v.Pursue(target.getID(),t.x,t.y,d);
                var p=target.current_tile;
                int dx=Math.Sign(p.x-t.x),dy=Math.Sign(p.y-t.y);
                if(v.Kind==RigKind.Gun&&d<16){
                    v.Status="后撤架炮";Redirect(a,t.x-dx*4,t.y-dy*4);continue;
                }
                if(outOfReach){
                    bool flank=v.Kind==RigKind.Rider||v.Kind==RigKind.Car;
                    int offset=flank&&d>12?(v.Number%2==0?2:-2):0;
                    if(!a.is_moving||(clock+v.Number)%3==0){
                        if(!Redirect(a,p.x-dx+dy*offset,p.y-dy-dx*offset))a.goTo(p);
                    }
                    v.Status=flank?"迂回突击":"进入射程";continue;
                }
                if(Spread(e,v,a,p))continue;
                if(!a.is_moving||v.Cool==0)a.stopMovement();v.Status="装填";
                int power=v.Fire(d,false);if(power<=0)continue;
                bool anti=Driving(target)&&v.Kind==RigKind.Tank;
                if(anti)power+=12;
                v.Status=anti?"反装甲":"交战";
                if(v.Kind==RigKind.Rider){
                    var foe=states.TryGetValue(target.kingdom.id,out var opponent)?FieldDoctrine.Branch(target.getID(),opponent.Army.Age):Arm.Line;
                    power=v.Lance(power,foe,Driving(target));
                    if(v.Status=="冲锋破阵"){
                        target.stopMovement();
                        SoundAt(p.x,p.y,Cue.Bolt);
                    }
                }
                MotorFlash(v,p);shelled.Add(target);
                HurtTroop(target,power,anti,e.K.id,"车炮");
                if(!Live(target))v.Frags++;
                FieldNote(e,v.Name()+" · "+v.Status+(Live(target)?"":" 击倒"),p);
            }
        }
    }
}
