using System;
using System.Collections.Generic;
using life.taxi;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static City CouncilCity(Entry e,long id){
            if(e!=null&&id>=0)foreach(var town in e.K.cities)if(town.id==id)return town;
            return null;
        }
        int Around(Entry e,WorldTile t,int radius,bool enemy){
            int n=0;
            for(int x=(t.x-radius)>>4;x<=(t.x+radius)>>4;x++)
            for(int y=(t.y-radius)>>4;y<=(t.y+radius)>>4;y++){
                List<Actor> bucket;
                if(!shoreUnits.TryGetValue(Site.Key(x,y),out bucket))continue;
                foreach(var a in bucket)if(Live(a)&&a.kingdom!=null&&D(a.current_tile,t)<=radius*radius&&a.current_tile.isSameIsland(t)&&
                    (enemy?Hostile(e.K.id,a.kingdom.id):a.kingdom==e.K))n++;
            }
            return n;
        }
        City ReviewHome(Entry e,Strategy p){
            City first=null,second=null;int high=0,next=0;
            foreach(var town in e.K.cities){
                var t=town.getTile();if(t==null)continue;
                bool siege=e.R.Forts.Exists(f=>f.City==town.id&&f.Rest>0);
                bool raid=false;
                foreach(var ship in fleet){
                    if(!ship.Invasion||!Hostile(e.K.id,ship.Nation))continue;
                    int x=t.x-ship.X,y=t.y-ship.Y;
                    if(x*x+y*y<=28*28){raid=true;break;}
                }
                int value=Strategy.Danger(Around(e,t,18,true),Around(e,t,16,false),siege,raid,town.isInDanger());
                if(value>high){next=high;second=first;high=value;first=town;}
                else if(value>next){next=value;second=town;}
            }
            p.Threat=high;p.Second=next;
            p.Guard=second?.id??-1;
            return first;
        }
        static int Prize(Entry e,Entry foe,City town,int distance){
            var wall=foe.R.Forts.Find(f=>f.City==town.id&&f.Layer==DefenceLine.Curtain&&f.CountBuilt()>0)
                ??foe.R.Forts.Find(f=>f.City==town.id&&f.Primary);
            return Strategy.Priority(distance,town.getPopulationPeople(),town.countWarriors(),wall?.CountBuilt()??0,
                foe.Ports.Exists(b=>b.city==town),!town.hasAnyFood(),e.Army.Age-foe.Army.Age);
        }
        readonly List<Actor> levy=new List<Actor>();
        void CollectLevy(Entry e){
            levy.Clear();
            foreach(var a in e.Troops){
                if(!Soldier(a,e.K)||!Land(a.current_tile)||TaxiManager.getRequestForActor(a)!=null)continue;
                long id=a.getID();
                if(e.R.Expedition!=null&&e.R.Expedition.Soldiers.Contains(id))continue;
                if(dispatched.Contains(id)&&(!mounted.TryGetValue(id,out var rig)||rig.Empty()||rig.HP*4<rig.Life()))continue;
                levy.Add(a);
            }
        }
        void ChooseFront(Entry e){
            var r=e.R;var p=r.Council;int tick=r.Tick;
            var danger=ReviewHome(e,p);
            var home=CouncilCity(e,p.Base);
            var op=r.Expedition;
            bool urgent=p.Threat>=48||p.Aim==WarAim.Relief&&p.Threat>=20;
            if(urgent){
                bool lift=Recall(e,danger,op);
                p.Set(WarAim.Relief,danger.id,-1,danger.id,tick);
                p.Reason=lift?"本土告急 · 海外军团回援":"敌军压境，优先驰援本土";return;
            }
            p.Guard=danger?.id??-1;
            if(op!=null&&op.Pickup){p.Set(WarAim.Standby,-1,-1,-1,tick);p.Reason="等待回援舰";return;}
            if(op!=null&&op.Stage!=BeachStage.Return){
                p.Set(WarAim.Beachhead,Point(op.Shore)?.zone_city?.id??-1,op.Enemy,op.Target,tick);
                p.Reason="舰队护航，登陆队夺取滩头";return;
            }
            if(p.Aim==WarAim.Regroup&&home!=null&&tick-p.Since<24){
                p.Reason="恢复兵力，暂缓进攻原目标";return;
            }
            if(p.Aim==WarAim.March&&home!=null&&r.Train.Starved()){
                p.Avoid=p.Target;p.AvoidUntil=tick+55;
                p.Set(WarAim.Regroup,home.id,-1,-1,tick);
                p.Reason="连续三次断粮 · 撤回补给";Signal(e,p.Reason);return;
            }
            if(p.Aim==WarAim.March&&home!=null&&Hostile(r.Owner,p.Enemy)){
                var target=CouncilCity(states[p.Enemy],p.Target);
                if(target?.getTile()!=null&&home.getTile()!=null&&home.getTile().isSameIsland(target.getTile())){
                    p.Reason="维持主攻方向，避免反复调兵";return;
                }
            }
            int best=int.MinValue;City start=null,goal=null;Entry rival=null;
            foreach(var own in e.K.cities){
                var h=own.getTile();if(h==null||!Provisioned(r,own.id))continue;
                int force=0;
                foreach(var a in levy)if(a.current_tile.isSameIsland(h))force++;
                if(Strategy.Force(force,false,danger!=null)==0)continue;
                foreach(var foe in current)if(foe.Error==null&&Hostile(r.Owner,foe.K.id))
                foreach(var town in foe.K.cities){
                    var t=town.getTile();
                    if(t==null||!h.isSameIsland(t)||town.id==p.Avoid&&tick<p.AvoidUntil)continue;
                    int distance=(int)Math.Sqrt(D(h,t));
                    int score=Prize(e,foe,town,distance)+(r.Lineage.Family==3?Math.Min(24,town.countWarriors()):0)+Math.Min(48,force*2)+r.Store(own.id).Readiness(distance,65);
                    if(score<=best)continue;
                    best=score;start=own;goal=town;rival=foe;
                }
            }
            if(op==null&&tick>=r.NextExpedition&&r.Tech[5]>=3&&e.Ports.Count!=0){
                r.NextExpedition=tick+16+(int)(r.Owner%7);
                Landing route=PlanInvasion(e,best);
                if(route!=null){
                    r.Expedition=route;
                    p.Set(WarAim.Beachhead,Point(route.Shore).zone_city.id,route.Enemy,route.Target,tick);
                    p.Reason="选定可达滩头，等待护航编队";
                    Bulletin(e,route,"集结 "+route.Soldiers.Count+" 人 · 目标 "+TownName(states[route.Enemy],route.Target));
                    return;
                }
            }
            if(goal!=null){
                p.Set(WarAim.March,start.id,rival.K.id,goal.id,tick);
                p.Reason="按路程、守军、城防和港口价值选定目标";return;
            }
            if(danger!=null){
                p.Set(WarAim.Relief,danger.id,-1,danger.id,tick);p.Guard=-1;
                p.Reason="加强前沿警戒";return;
            }
            p.Set(WarAim.Standby,-1,-1,-1,tick);
            p.Reason=r.Depots.Exists(d=>d.Food>=2&&d.Ammo>=2)?"等待同岛兵力或合适的跨海航线":"军需短缺，等待粮弹入库";
        }
        static void Signal(Entry e,string note){
            Remember(e.R.Council.Diary,"第 "+e.R.Tick+" 轮    "+note,5);
        }
        void Confer(){
            IndexShoreUnits();
            admiral.FocusPort.Clear();
            foreach(var e in current)if(e.Error==null){
                var r=e.R;var p=r.Council;
                if(!e.War){
                    if(p.Aim!=WarAim.Standby)Signal(e,"战争结束 · 解除调令");
                    p.Peace(r.Tick);continue;
                }
                if(r.Tick>=p.Next||p.Aim==WarAim.March&&(!Hostile(r.Owner,p.Enemy)||CouncilCity(states[p.Enemy],p.Target)==null)){
                    e.CouncilTick=r.Tick;p.Next=r.Tick+5;
                    var before=p.Aim;long dest=p.Target;
                    CollectLevy(e);
                    ChooseFront(e);
                    if(before!=p.Aim||p.Target!=dest){
                        Entry owner;
                        string place=p.Target<0?"":TownName(states.TryGetValue(p.Enemy,out owner)?owner:e,p.Target);
                        Signal(e,p.Label+"  "+place);
                    }
                }
                if((p.Aim==WarAim.March||p.Aim==WarAim.Beachhead)&&states.TryGetValue(p.Enemy,out var enemy)){
                    foreach(var b in enemy.Ports)if(b.city!=null&&b.city.id==p.Target){
                        admiral.FocusPort[r.Owner]=b.getID();break;
                    }
                }
            }
        }
        void CountScreen(Entry e,Contact hull){
            var p=e.R.Council;p.Escorts=p.Hostiles=0;
            if(hull==null)return;
            foreach(var a in fleet){
                if(a.Sea!=hull.Sea||a.Job==Duty.Transport||a.Range<=0||a.Life<=45||a.Ship.Ammo<=0||
                    a.Ship.Retreat||hull.Distance(a)>20*20)continue;
                if(a.Nation==hull.Nation)p.Escorts++;
                else if(Hostile(hull.Nation,a.Nation))p.Hostiles++;
            }
        }
        WorldTile Approach(Entry foe,City town,WorldTile from,out WorldTile beyond){
            beyond=null;
            var center=town.getTile();
            Fort wall=null;
            foreach(var ring in foe.R.Forts)if(ring.City==town.id&&ring.Primary&&ring.Route!=null&&ring.Cells!=null&&ring.CountBuilt()>0
                    &&!InsideRing(ring,from)&&(wall==null||ring.Radius>wall.Radius))wall=ring;
            if(wall?.Doors==null||wall.Route==null||wall.Cells==null||wall.Terrain==null)return center;
            var gap=Opening(wall,from);
            WorldTile best=null;int cost=int.MaxValue;
            foreach(int i in wall.Doors)if(i>=0){
                var gate=Point(wall.Route[i]);if(!Land(gate)||!gate.isSameIsland(from))continue;
                int score=(int)Math.Sqrt(D(gate,from))+(wall.Intact(i)?36:0);
                if(score>=cost)continue;
                best=gate;cost=score;
            }
            // An open gate is a waypoint, not a destination. Send the
            // column through it, so it does not gather forever outside.
            if(gap!=null){beyond=center;return gap;}
            return best!=null&&Occupied(best)?best:center;
        }
        // Use ordinary paths to a walkable square, not the tile occupied by
        // the fort. In contact, local siege, motor and field orders take over.
        bool Send(Actor a,WorldTile t,int radius){
            if(t==null||siegeDetail.Contains(a)||D(a.current_tile,t)<=radius*radius||!a.current_tile.isSameIsland(t))return false;
            int dx=Math.Sign(a.current_tile.x-t.x),dy=Math.Sign(a.current_tile.y-t.y);
            for(int i=0;i<10;i++){
                int off=i==0?0:(i%2==1?1:-1)*((i+1)/2);
                var slot=Tile(t.x+dx*2-dy*off,t.y+dy*2+dx*off);
                if(!Land(slot)||slot.hasBuilding()||!slot.isSameIsland(t))continue;
                a.goTo(slot);return true;
            }
            return false;
        }
        void Dispatch(){
            foreach(var e in current)if(e.Error==null&&e.War){
                var r=e.R;var p=r.Council;
                if(e.CouncilTick!=r.Tick)continue;
                var home=CouncilCity(e,p.Base)?.getTile();
                var guard=CouncilCity(e,p.Guard)?.getTile();
                CollectLevy(e);
                p.Sent=p.Ready=p.Reserve=0;
                if(p.Aim==WarAim.Standby){p.Reserve=levy.Count;continue;}
                bool march=p.Aim==WarAim.March,naval=p.Aim==WarAim.Beachhead;
                WorldTile goal=home,beyond=null,secondGate=null;
                if(march){
                    if(!states.TryGetValue(p.Enemy,out var foe)||home==null)continue;
                    var city=CouncilCity(foe,p.Target);if(city?.getTile()==null)continue;
                    goal=Approach(foe,city,home,out beyond);
                    if(levy.Count>=32&&beyond!=null&&Occupied(goal)){
                        int gap=int.MaxValue;
                        foreach(var f in foe.R.Forts)if(f.City==city.id&&f.Primary&&f.Route!=null&&f.Doors!=null)
                        foreach(int index in f.Doors){
                            if(index<0||index>=f.Route.Length)continue;
                            var gate=Point(f.Route[index]);
                            if(gate==null||!gate.isSameIsland(home)||D(goal,gate)<49)continue;
                            int score=D(home,gate)+(Occupied(gate)?300:0);
                            if(score>=gap)continue;
                            gap=score;secondGate=gate;
                        }
                    }
                }
                if(home==null)continue;
                levy.RemoveAll(a=>!a.current_tile.isSameIsland(home)&&(guard==null||!a.current_tile.isSameIsland(guard)));
                if(!march||p.Column.Count==0){
                    p.Column.Clear();
                    if(!naval){
                        levy.Sort((a,b)=>D(a.current_tile,home).CompareTo(D(b.current_tile,home)));
                        int n=Strategy.Force(levy.FindAll(a=>a.current_tile.isSameIsland(home)).Count,!march,guard!=null);
                        foreach(var a in levy)if(p.Column.Count<n&&a.current_tile.isSameIsland(home))p.Column.Add(a.getID());
                    }
                }
                int alive=0,near=0,closest=int.MaxValue;
                var aliveColumn=new HashSet<long>(p.Column);
                foreach(var a in levy)if(aliveColumn.Contains(a.getID())){
                    alive++;int d=D(a.current_tile,goal);
                    if(D(a.current_tile,home)<=144||d<=144)near++;
                    closest=Math.Min(closest,d);
                }
                p.Reserve=levy.Count-alive;
                if(march){
                    bool moving=p.Advancing;
                    // Keep the casualty check before reinforcement so a rout is still possible.
                    p.Advance(r.Tick,alive,near,closest);
                    if(p.Aim==WarAim.March&&p.Advancing&&alive>=3){
                        var available=new HashSet<long>();
                        foreach(var u in levy)if(u.current_tile.isSameIsland(home))available.Add(u.getID());
                        int quota=Strategy.Force(available.Count,false,guard!=null);
                        if(quota>alive){
                            p.Column.RemoveAll(id=>!available.Contains(id));
                            int add=Math.Min(quota-alive,Math.Max(3,quota/6));
                            foreach(var u in levy){
                                if(add<=0||p.Column.Count>=288)break;
                                long id=u.getID();if(!available.Contains(id)||p.Column.Contains(id))continue;
                                p.Column.Add(id);add--;p.Reserve--;
                            }
                        }
                    }
                    if(p.Aim==WarAim.Regroup){
                        p.Reason="伤亡过重或推进停滞";Signal(e,p.Reason+" · 撤回");goal=home;
                    }else if(!moving&&p.Advancing)Signal(e,"集结结束 · "+alive+" 人向目标推进");
                }
                var dest=p.Advancing?goal:home;
                if(p.Aim==WarAim.Regroup&&p.Column.Count==0)p.Reserve=levy.Count;
                int rear=0,orders=Math.Min(82,24+p.Column.Count/4);
                var activeColumn=new HashSet<long>(p.Column);
                for(int row=0;row<levy.Count;row++){
                    var a=levy[(row+(int)((long)(r.Tick/5)*23%levy.Count))%levy.Count];
                    bool main=activeColumn.Contains(a.getID());
                    var t=main?dest:guard!=null&&a.current_tile.isSameIsland(guard)?guard:home;
                    if(D(a.current_tile,t)<=144&&main)p.Ready++;
                    if(!main&&guard==null&&p.Aim!=WarAim.Regroup&&D(a.current_tile,home)<=225)continue;
                    if(p.Sent>=orders)break;
                    if(spear.Contains(a.getID())||!main&&rear>=8||Around(e,a.current_tile,5,true)>0)continue;
                    if(a.is_moving&&p.Since!=r.Tick&&(clock/5+a.getID())%3!=0)continue;
                    if(main&&p.Advancing&&beyond!=null&&t==goal){
                        if(siegeDetail.Contains(a))continue;
                        var face=secondGate!=null&&a.getID()%3==0?secondGate:goal;
                        if(D(a.current_tile,beyond)<D(face,beyond)||D(a.current_tile,face)<=1)t=beyond;
                        else if(face.isSameIsland(a.current_tile)){a.goTo(face);p.Sent++;continue;}
                    }
                    if(Send(a,t,main&&p.Advancing?2:main?5:8)){p.Sent++;if(!main)rear++;}
                }
            }
        }
    }
}
