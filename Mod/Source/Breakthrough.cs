using System;
using System.Collections.Generic;
using life.taxi;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        int gapOrders,screenOrders,engineSalvos,gearMade;
        readonly Dictionary<(Fort,int,int),WorldTile> openings=new Dictionary<(Fort,int,int),WorldTile>();
        readonly HashSet<long> spear=new HashSet<long>();
        readonly Dictionary<long,int> lastRush=new Dictionary<long,int>();
        // One coherent approach per ring; keep a reserve of orders for passing the lip.
        WorldTile Opening(Fort f,WorldTile from){
            var key=(f,from.x>>3,from.y>>3);
            if(openings.TryGetValue(key,out var way)&&(way==null||way.isSameIsland(from)))return way;
            return openings[key]=BreachExit(f,from,int.MaxValue,true);
        }
        // The native pathfinder does not see mod walls. For an oblique final
        // step align with the empty tile before aiming at the inner lip.
        WorldTile Through(Fort f,WorldTile t,WorldTile lip){
            int d=D(t,lip);if(d<=1||d>64)return lip;
            int best=d;WorldTile via=lip;
            foreach(var cell in f.Cells){
                if(Math.Abs(cell.X-lip.x)+Math.Abs(cell.Y-lip.y)!=1)continue;
                var p=Tile(cell.X,cell.Y);
                if(!Land(p)||p.hasBuilding()||D(t,p)>=best||!FieldLane(t,p))continue;
                var front=Tile(2*cell.X-lip.x,2*cell.Y-lip.y);
                if(!Land(front)||front.hasBuilding()||InsideRing(f,front))continue;
                via=p;best=D(t,p);
            }
            return via;
        }
        bool Divert(Actor a,Barrier face){
            var f=face.Fort;var t=a.current_tile;
            if(!states.TryGetValue(face.Owner,out var owner)||f.Route==null)return false;
            var target=CouncilCity(owner,f.City)?.getTile();
            if(target==null||!target.isSameIsland(t))return false;
            bool inside=InsideRing(f,t);
            var way=inside?target:Opening(f,t);
            if(way==null||!way.isSameIsland(t))return false;
            if(inside&&D(t,target)<=9)return true;
            if(!inside)way=D(t,way)<=1?target:Through(f,t,way);
            if(!spear.Add(a.getID()))return true;
            if(!lastRush.TryGetValue(a.getID(),out int issued)||clock-issued>=(a.is_moving?7:3)){
                a.goTo(way);lastRush[a.getID()]=clock;gapOrders++;
            }
            return true;
        }
        Actor EnemyInReach(Actor a,int radius){
            var t=a.current_tile;
            if(a.kingdom==null||t==null)return null;
            Actor target=null;int best=radius*radius;
            for(int x=(t.x-radius)>>4;x<=(t.x+radius)>>4;x++)
            for(int y=(t.y-radius)>>4;y<=(t.y+radius)>>4;y++){
                if(!shoreUnits.TryGetValue(Site.Key(x,y),out var units))continue;
                foreach(var b in units){
                    if(!Live(b)||b.kingdom==null||b.kingdom==a.kingdom||!b.is_profession_warrior)continue;
                    int d=D(t,b.current_tile);
                    if(d>best||!Hostile(a.kingdom.id,b.kingdom.id)||!t.isSameIsland(b.current_tile)||!FieldLane(t,b.current_tile))continue;
                    best=d;target=b;if(d<=2)return b;
                }
            }
            return target;
        }
        void PunchThrough(){
            // Local orders survive a change in the national objective. Only call up
            // fighters who have actually reached this gate, never the whole army.
            IndexShoreUnits();
            foreach(var foe in current)if(foe.Error==null&&foe.War)
            foreach(var f in foe.R.Forts){
                if(!f.Primary||f.RebuildDelay<=0||f.Cells==null||f.Route==null)continue;
                var goal=CouncilCity(foe,f.City)?.getTile();if(goal==null)continue;
                int left=24;
                for(int i=0;i<f.Cells.Length&&left>0;i++){
                    if(!f.Breached(i))continue;
                    var c=f.Cells[i];var gap=Point(f.Route[i]);
                    if(!Land(gap)||gap.hasBuilding()||!gap.isSameIsland(goal)||!NearArmy(foe,gap,22))continue;
                    for(int x=(c.X-22)>>4;x<=(c.X+22)>>4&&left>0;x++)
                    for(int y=(c.Y-22)>>4;y<=(c.Y+22)>>4&&left>0;y++){
                        int key=Site.Key(x,y);
                        if(!warCells.TryGetValue(key,out ulong ids)||(ids&foe.Opponents)==0||!shoreUnits.TryGetValue(key,out var group))continue;
                        foreach(var a in group){
                            if(left==0)break;
                            if(!Live(a)||a.kingdom==null||a.kingdom==foe.K||!a.is_profession_warrior||
                                !states.TryGetValue(a.kingdom.id,out var e)||e.Error!=null||!Hostile(e.K.id,foe.K.id)||
                                !Soldier(a,e.K)||spear.Contains(a.getID())||dispatched.Contains(a.getID())||
                                Assigned(e,a)||TaxiManager.getRequestForActor(a)!=null)continue;
                            var t=a.current_tile;
                            int d=D(t,gap);
                            if(d>484||!t.isSameIsland(gap)||D(t,goal)<=9)continue;
                            bool main=e.R.Council.Aim==WarAim.March&&e.R.Council.Target==f.City;
                            if(!main&&d>100)continue;
                            if(!Fort.PressGap(a.getID(),d,main,EnemyInReach(a,3)!=null,a.getHealth(),a.getMaxHealth()))continue;
                            var lip=Opening(f,t);
                            bool enter=InsideRing(f,t)||lip!=null&&D(t,lip)<=1;
                            if(!enter&&lip==null)continue;
                            long id=a.getID();spear.Add(id);
                            if(lastRush.TryGetValue(id,out int old)&&clock-old<(a.is_moving?6:d<=25?2:4))continue;
                            // At the lip give a short, concrete order through the opening.
                            // Leave wounded troops and the screen to fight the guard.
                            if(!enter&&d<=25&&a.is_moving)a.stopMovement();
                            a.goTo(enter?goal:Through(f,t,lip));lastRush[id]=clock;left--;gapOrders++;
                        }
                    }
                    // Adjacent cells of the same breach share the same recruitment area.
                    while(i+1<f.Cells.Length&&f.Breached(i+1)&&Math.Abs(f.Cells[i+1].X-c.X)+Math.Abs(f.Cells[i+1].Y-c.Y)<6)i++;
                }
            }
        }
        void InterceptField(){
            foreach(var e in current)if(e.Error==null&&e.War){
                bool orc=e.R.Lineage.Family==3;
                // Elves screen with archers; dwarves only sally a short
                // distance so their formation can still cover the gate.
                int family=e.R.Lineage.Family;
                int radius=orc?24:family==2?11:family==1?19:16;
                int allowance=orc?24:family==2?8:12;
                foreach(var a in e.Troops){
                    if(allowance==0)break;
                    if(!Soldier(a,e.K)||spear.Contains(a.getID())||dispatched.Contains(a.getID())||
                        Assigned(e,a)||(a.getID()+clock)%(orc?4:7)!=0||TaxiManager.getRequestForActor(a)!=null)continue;
                    if(!NearArmy(e,a.current_tile,radius))continue;
                    var foe=EnemyInReach(a,radius);
                    if(foe==null||D(a.current_tile,foe.current_tile)<=9)continue;
                    var arm=FieldDoctrine.Branch(a.getID(),e.Army.Age);
                    if(arm==Arm.Missile||arm==Arm.Sapper)continue;
                    if(Redirect(a,foe.current_tile.x,foe.current_tile.y)){
                        screenOrders++;allowance--;spear.Add(a.getID());
                    }
                }
            }
        }
    }
}
