using System;
using System.Collections.Generic;
using life.taxi;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        readonly List<Actor> leftLine=new List<Actor>(),rightLine=new List<Actor>();
        int lineOrders,flankOrders,retreatOrders,chaseOrders,commits;
        Front MainBattle(long id){
            Front best=null;
            foreach(var f in diary.Active)if(!f.Siege&&f.Orders>0&&(id==f.A||id==f.B)&&
                (best==null||f.Blows>best.Blows))best=f;
            return best;
        }
        struct Centre {
            public int X,Y,Fit;
            public void Add(Actor a){
                X+=a.current_tile.x;Y+=a.current_tile.y;
                Fit+=Math.Min(100,100*a.getHealth()/Math.Max(1,a.getMaxHealth()));
            }
        }
        void BattleLines(){
            // Both sides make decisions against the same snapshot. The nearest
            // sector can spend at most one order per man, even on overlapping fronts.
            int budget=176;
            foreach(var f in diary.Active){
                if(budget<=0)break;
                if(f.Siege||clock<f.NextPlan||clock-f.Last>5||!Hostile(f.A,f.B)||
                    !states.TryGetValue(f.A,out var a)||!states.TryGetValue(f.B,out var b)||
                    a.Error!=null||b.Error!=null)continue;
                f.NextPlan=clock+4;
                var site=Tile(f.X,f.Y);if(site==null)continue;
                leftLine.Clear();rightLine.Clear();Centre l=default,r=default;
                for(int x=(f.X-24)>>4;x<=(f.X+24)>>4;x++)
                for(int y=(f.Y-24)>>4;y<=(f.Y+24)>>4;y++){
                    if(!shoreUnits.TryGetValue(Site.Key(x,y),out var units))continue;
                    foreach(var u in units){
                        if(!Live(u)||u.kingdom!=a.K&&u.kingdom!=b.K||!Soldier(u,u.kingdom)||
                            D(u.current_tile,site)>576||!u.current_tile.isSameIsland(site)||
                            dispatched.Contains(u.getID())||spear.Contains(u.getID())||Assigned(u.kingdom==a.K?a:b,u)||
                            TaxiManager.getRequestForActor(u)!=null)continue;
                        if(u.kingdom==a.K){leftLine.Add(u);l.Add(u);}else{rightLine.Add(u);r.Add(u);}
                    }
                }
                int m=leftLine.Count,n=rightLine.Count;
                if(m+n<8||m==0||n==0)continue;
                f.Left.Assess(clock,m,n,l.Fit/m,a.R.Lineage.Family,a.R.Train.Starved());
                f.Right.Assess(clock,n,m,r.Fit/n,b.R.Lineage.Family,b.R.Train.Starved());
                f.Left.Chase(f.Right,clock);f.Right.Chase(f.Left,clock);
                int dx=r.X/n-l.X/m,dy=r.Y/n-l.Y/m;
                if(dx==0&&dy==0)dx=f.A<f.B?1:-1;
                double len=Math.Sqrt(dx*dx+dy*dy);
                f.Reserves=0;
                DeployLine(a,f,f.Left,leftLine,dx/len,dy/len,ref budget);
                DeployLine(b,f,f.Right,rightLine,-dx/len,-dy/len,ref budget);
            }
        }
        void DeployLine(Entry e,Front f,Wing w,List<Actor> troops,double x,double y,ref int budget){
            int width=Math.Min(10,2+troops.Count/5),reserve=w.Reserves;
            int cap=Math.Min(38,(budget+1)/2);
            for(int i=0;i<troops.Count&&cap>0;i++){
                var a=troops[(i+clock/4)%troops.Count];var t=a.current_tile;
                long id=a.getID();var role=FieldDoctrine.Branch(id,e.Army.Age);
                int across=(int)(id%(width*2+1))-width,depth=-1;
                bool flee=w.Order==Stance.Withdraw,flank=false;
                int d=(t.x-f.X)*(t.x-f.X)+(t.y-f.Y)*(t.y-f.Y);
                if(flee)depth=-(11+(int)(id%4));
                else if(d<=9)continue;
                else if(role==Arm.Missile)depth=-Math.Max(3,FieldDoctrine.Range(e.Army.Age)-2);
                else if(w.Order==Stance.Pursue)depth=role==Arm.Wing?8:4;
                else if(w.Order==Stance.Envelop&&role==Arm.Wing){
                    flank=true;across=(id%2==0?1:-1)*(width+3);depth=d>130?0:4;
                }else if(reserve>0&&d>100&&role==Arm.Line){
                    depth=-8;reserve--;f.Reserves++;
                }else if(w.Order==Stance.Commit){across/=2;depth=1;}
                int tx=f.X+(int)Math.Round(x*depth-y*across),ty=f.Y+(int)Math.Round(y*depth+x*across);
                if((tx-t.x)*(tx-t.x)+(ty-t.y)*(ty-t.y)<=4||!Redirect(a,tx,ty))continue;
                spear.Add(id);lineOrders++;f.Orders++;cap--;budget--;
                if(flank){f.Flanks++;flankOrders++;}
                if(flee){f.Retreats++;retreatOrders++;}
                if(w.Order==Stance.Pursue)chaseOrders++;
                if(w.Order==Stance.Commit)commits++;
            }
        }
    }
}
