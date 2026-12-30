using System;
using System.Collections.Generic;
using life.taxi;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        internal sealed class FieldReport
        {
            public int Age=1,Total,Hits,Volleys,Guards,Flanks,Withdrawals,Strikes;
            public readonly int[] Counts=new int[5];
            public readonly List<string> Log=new List<string>();
            public void Begin(int age){Age=age;Total=0;Array.Clear(Counts,0,5);}
        }
        readonly HashSet<Actor> siegeDetail=new HashSet<Actor>();
        readonly List<int[]> fieldFire=new List<int[]>();
        long armyFocus=-1;
        void ReadyArmy(){
            fieldFire.Clear();siegeDetail.Clear();
            foreach(var e in current)if(e.Error==null){
                var army=e.Army;army.Begin(FieldDoctrine.Age(e.R.Tech));
                foreach(var a in e.Troops)if(Soldier(a,e.K)){
                    army.Total++;army.Counts[(int)FieldDoctrine.Branch(a.getID(),army.Age)]++;
                }
            }
        }
        // Modify the existing weapon hit, not the victim's maximum health or
        // native equipment. Exclude boats, civilians, monsters and friendly fire.
        float ResolveArms(Actor from,Actor to,float damage,bool close){
            Entry a,b;
            if(from.kingdom==to.kingdom||!from.is_profession_warrior||!to.is_profession_warrior||
                !states.TryGetValue(from.kingdom.id,out a)||!states.TryGetValue(to.kingdom.id,out b)||
                a.Error!=null||b.Error!=null||!a.War||!Soldier(from,a.K)||!Soldier(to,b.K)||!Hostile(a.K.id,b.K.id))return damage;
            int x=a.Army.Age,y=b.Army.Age;
            int percent=FieldDoctrine.HitPercent(FieldDoctrine.Branch(from.getID(),x),x,FieldDoctrine.Branch(to.getID(),y),y,close);
            int kit=Issued(from);
            if(kit>=6&&!close)percent+=4+(kit-6)*3;
            a.Army.Hits++;
            diary.Hit(clock,a.R.Owner,b.R.Owner,-1,to.current_tile.x,to.current_tile.y,from.getID(),to.getID(),0,false);
            var train=Carried(a,from);
            if(train!=null)percent=train.Strength(percent);
            return damage*percent*.01f;
        }
        static bool Assigned(Entry e,Actor a){
            var op=e.R.Expedition;
            return op!=null&&op.Stage!=BeachStage.Assault&&op.Soldiers.Contains(a.getID());
        }
        static bool FieldLane(WorldTile from,WorldTile to){
            int dx=to.x-from.x,dy=to.y-from.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            for(int i=1;i<n;i++){
                var p=Tile(from.x+(int)Math.Round((double)dx*i/n),from.y+(int)Math.Round((double)dy*i/n));
                if(p==null||p.Type.mountains||HighWall(p.building))return false;
            }
            return true;
        }
        void FieldNote(Entry e,string text,WorldTile t){
            Remember(e.Army.Log,(clock/60+1)+"年  "+text+"  ("+t.x+","+t.y+")",6);
        }
        bool Redirect(Actor a,int x,int y){
            var tile=Tile(x,y);
            if(!Land(tile)||tile.hasBuilding()||!tile.isSameIsland(a.current_tile)||tile==a.current_tile||
               !FieldLane(a.current_tile,tile))return false;
            a.goTo(tile);return true;
        }
        void FieldOrders(){
            IndexShoreUnits();
            foreach(var e in current)if(e.Error==null&&e.War){
                var report=e.Army;int age=report.Age,issued=0;
                foreach(var a in e.Troops){
                    if(!Soldier(a,e.K)||spear.Contains(a.getID())&&FieldDoctrine.Branch(a.getID(),age)!=Arm.Missile||dispatched.Contains(a.getID())||siegeDetail.Contains(a)||Assigned(e,a)||!Land(a.current_tile))continue;
                    long id=a.getID();Arm role=FieldDoctrine.Branch(id,age);
                    int kit=age>=6&&role==Arm.Line?Issued(a):0;
                    bool issuedRifle=kit>=6;
                    if(issuedRifle)role=Arm.Missile;
                    bool fire=role==Arm.Missile&&(clock+id)%FieldDoctrine.Cycle(issuedRifle?kit:age)==0;
                    if(!fire&&((clock+id)%5!=0||issued>=12))continue;
                    var t=a.current_tile;
                    if(!NearArmy(e,t,12))continue;
                    Actor foe=null,rear=null;int best=int.MaxValue,nearest=145;
                    bool screen=false;
                    for(int x=(t.x-12)>>4;x<=(t.x+12)>>4;x++)
                    for(int y=(t.y-12)>>4;y<=(t.y+12)>>4;y++){
                        List<Actor> list;
                        if(!shoreUnits.TryGetValue(Site.Key(x,y),out list))continue;
                        foreach(var u in list){
                            if(u==a||!Live(u)||u.kingdom==null)continue;
                            int d=D(t,u.current_tile);
                            if(d>144)continue;
                            if(u.kingdom==e.K){
                                var ally=FieldDoctrine.Branch(u.getID(),age);
                                if(d<=25&&(ally==Arm.Line||ally==Arm.Pike))screen=true;
                                if(d<nearest&&ally==Arm.Missile){nearest=d;rear=u;}
                                continue;
                            }
                            if(u.is_invincible||!Hostile(e.K.id,u.kingdom.id)||!t.isSameIsland(u.current_tile))continue;
                            if(fire&&shelled.Contains(u))continue;
                            // Prefer opposing formations over a civilian a few paces closer.
                            int score=d+(u.is_profession_warrior?0:120);
                            if(e.R.Lineage.Family==1&&fire&&u.is_profession_warrior&&Driving(u))score-=36;
                            if(role==Arm.Wing){
                                var arm=FieldDoctrine.Branch(u.getID(),states[u.kingdom.id].Army.Age);
                                if(arm==Arm.Missile||arm==Arm.Sapper)score-=32;
                                if(arm==Arm.Pike)score+=45;
                            }
                            if(score>=best||!FieldLane(t,u.current_tile))continue;
                            best=score;foe=u;
                        }
                    }
                    if(foe==null)continue;
                    var p=foe.current_tile;int dist=D(t,p);
                    int hp=100*a.getHealth()/Math.Max(1,a.getMaxHealth());
                    var order=FieldDoctrine.Order(role,age,hp,dist,screen,rear!=null&&D(rear.current_tile,p)<dist);
                    int dx=Math.Sign(p.x-t.x),dy=Math.Sign(p.y-t.y);
                    if(order==Drill.Salvo&&fire&&DrawRounds(e,a,1)){
                        var enemy=states[foe.kingdom.id].Army;
                        int loss=FieldDoctrine.CoverDamage(age,enemy.Age,FieldDoctrine.Branch(foe.getID(),enemy.Age),screen,foe.getMaxHealth());
                        if(issuedRifle)loss=Math.Max(1,loss*(kit+1)/11);
                        loss=Math.Min(loss,foe.getHealth());shelled.Add(foe);
                        fieldFire.Add(new[]{t.x,t.y,p.x,p.y,issuedRifle?kit:age});report.Volleys++;
                        SoundAt(t.x,t.y,age<5?Cue.Bow:age<6?Cue.Bolt:Cue.Launch);
                        FieldNote(e,(issuedRifle?KitName(kit):FieldDoctrine.Kit(age,role))+(screen?" · 掩护齐射":" · 支援射击")+" −"+loss,p);
                        HurtTroop(foe,loss);
                        continue;
                    }
                    if(issued>=12||TaxiManager.getRequestForActor(a)!=null)continue;
                    bool moved=false;
                    if(order==Drill.FallBack){
                        moved=Redirect(a,t.x-dx*3,t.y-dy*3);
                        if(moved)report.Withdrawals++;
                    }else if(order==Drill.Guard){
                        var r=rear.current_tile;
                        moved=Redirect(a,r.x+Math.Sign(p.x-r.x),r.y+Math.Sign(p.y-r.y));
                        if(moved)report.Guards++;
                    }else if(order==Drill.Flank){
                        int side=(id%2==0?2:-2);
                        moved=Redirect(a,p.x+dy*side,p.y-dx*side);
                        if(moved)report.Flanks++;
                    }
                    if(moved){
                        issued++;
                        if(order==Drill.FallBack||order==Drill.Flank)foreach(var front in diary.Active){
                            if(front.Siege||!(front.A==e.R.Owner&&front.B==foe.kingdom.id||front.B==e.R.Owner&&front.A==foe.kingdom.id))continue;
                            int rx=front.X-t.x,ry=front.Y-t.y;
                            if(rx*rx+ry*ry>625)continue;
                            if(order==Drill.FallBack)front.Retreats++;else front.Flanks++;
                            break;
                        }
                    }
                }
            }
        }
    }
}
