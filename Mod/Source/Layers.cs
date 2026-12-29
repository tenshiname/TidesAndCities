using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum DefenceLine { Curtain, Keep, Redoubt, Ditch, Inner }
    public sealed partial class Fort
    {
        public DefenceLine Layer;
        public int Belt;
        [Newtonsoft.Json.JsonIgnore] public bool Earthwork {get{return Layer==DefenceLine.Ditch;}}
        public string LineName(){
            if(Belt>=3)return "第"+Belt+"道城墙";
            return Layer==DefenceLine.Inner?"内城环墙":Layer==DefenceLine.Keep?"内城":Layer==DefenceLine.Redoubt?
                (Level>=8?"装甲堡":Level>=7?"棱堡":"前哨堡"):Earthwork?(Level>=8?"战壕":"干壕"):"外墙";
        }
        public static int Required(DefenceLine kind){
            return kind==DefenceLine.Keep?4:kind==DefenceLine.Redoubt?6:kind==DefenceLine.Ditch?5:2;
        }
        public static int Crossing(int tier){return tier>=8?3:1;}
        public static bool DelayCrossing(int tick,int admitted){return tick<admitted;}
        public static int DefenceFrame(int tier,bool vertical,bool damaged,bool ditch){
            return (ditch?(tier>=8?50:48)+(vertical?1:0):(tier>=8?56:52)+(vertical?2:0)+(damaged?1:0));
        }
        // A self-contained work still uses the same native stone IDs, crew jobs,
        // health and connected sections as the main curtain.
        Fort WorkLine(DefenceLine kind,List<int> route,int[] gates,int x,int y,int radius,Func<int,int,int> ground){
            var f=new Fort{City=City,Layer=kind,Route=route.ToArray(),Doors=gates,X=x,Y=y,Radius=radius};
            f.Starts=Sections(f.Route);int n=f.Starts.Length-1;
            f.Tier=new int[n];f.Hp=new int[n];f.Prepare(ground);f.BindSites();
            return f;
        }
        // A tower at each salient and a rear entrance. Keep lines instead
        // have up to four gates, aligned to existing streets where possible.
        Fort Ring(DefenceLine kind,int x,int y,int r,int rear,bool points,Func<int,int,int> ground,HashSet<int> busy){
            var path=new List<int>();int[] doors={-1,-1,-1,-1};
            int[] score={-999,-999,-999,-999};
            int trees=0;
            for(int i=-r-1;i<=r+1;i++)for(int j=-r-1;j<=r+1;j++){
                int k=Site.Key(x+i,y+j);
                if(busy.Contains(k))return null;
                if(kind!=DefenceLine.Redoubt)continue;
                int v=ground(x+i,y+j);
                if(v!=1&&v!=5&&(Math.Max(Math.Abs(i),Math.Abs(j))<=r||v!=2))return null;
            }
            for(int side=0;side<4;side++){
                int dx=side==0?-1:side==2?1:0,dy=side==1?1:side==3?-1:0;
                int face=dx<0?0:dx>0?1:dy<0?2:3;
                int prev=r;
                for(int t=-r;t<=r;t++){
                    int d=points&&Math.Abs(t)<r-1?r-1:r;
                    // Wind clockwise with shared corner cells. Insert a connector
                    // at each change in depth to avoid diagonal cracks.
                    int a=x+dy*t,b=y-dx*t;
                    if(t==-r&&side>0)continue;
                    if(t==r&&side==3)break;
                    bool bend=d!=prev;
                    for(int j=0;j<(bend?2:1);j++){
                        int z=bend&&j==0?prev:d;
                        int px=a+dx*z,py=b+dy*z,key=Site.Key(px,py);
                        int value=ground(px,py);
                        if(value!=1&&value!=2&&value!=5)return null;
                        if(value==5)trees++;
                        if(!bend&&Math.Abs(t)<r-1&&(rear<0||rear==face)){
                            int u=ground(px+dx,py+dy),v=ground(px-dx,py-dy);
                            if((u==1||u==2||u==5)&&(v==1||v==2||v==5)){
                                int s=(value==2?40:0)+(u==2?15:0)+(v==2?15:0)-Math.Abs(t);
                                if(s>score[face]){score[face]=s;doors[face]=path.Count;}
                            }
                        }
                        path.Add(key);
                    }
                    prev=d;
                }
            }
            if(trees*2>path.Count||Array.TrueForAll(doors,k=>k<0))return null;
            return WorkLine(kind,path,doors,x,y,r,ground);
        }
        public bool BacksWall(Fort outer){
            var wall=new HashSet<int>(outer.Route);int close=0;
            foreach(int k in Route)
                if(wall.Contains(k+2)||wall.Contains(k-2)||wall.Contains(k+131072)||wall.Contains(k-131072))close++;
            return close*2>=Route.Length;
        }
        public Fort PlanLayer(DefenceLine kind,int cx,int cy,int tech,Func<int,int,int> ground,HashSet<int> reserved){
            if(kind==DefenceLine.Curtain||Route==null||tech<Required(kind))return null;
            var busy=new HashSet<int>(reserved);busy.UnionWith(Route);
            if(kind==DefenceLine.Keep){
                foreach(int shift in new[]{0,1,-1,2,-2})
                for(int axis=0;axis<(shift==0?1:2);axis++)
                for(int r=5;r<=Math.Min(11,Radius-3);r++){
                    var f=Ring(kind,cx+(axis==0?shift:0),cy+(axis==1?shift:0),r,-1,false,ground,busy);
                    if(f!=null)return f;
                }
                return null;
            }
            Fort preferred=null;int best=int.MaxValue;
            var trench=new List<int>();var wall=new HashSet<int>(Route);
            for(int face=0;face<4;face++){
                int index=Doors[face];if(index<0)continue;
                int dx=face==0?-1:face==1?1:0,dy=face==2?-1:face==3?1:0;
                int gx=Route[index]>>16,gy=Route[index]&65535;
                if(kind==DefenceLine.Redoubt){
                    // Beside the road, not across it. Never build on another
                    // settlement or on a detached island across a channel.
                    for(int size=3;size>=2;size--)
                    foreach(int distance in new[]{8,11,14,6})
                    foreach(int offset in new[]{5,-5,3,-3,8,-8,0}){
                        int x=gx+dx*distance-dy*offset,y=gy+dy*distance+dx*offset;
                        bool open=true;
                        for(int n=1;n<=distance;n++){
                            int shift=n<=2?0:offset*(n-2)/(distance-2);
                            int p=gx+dx*n-dy*shift,q=gy+dy*n+dx*shift;
                            int v=ground(p,q);if(v==0||v==6||v==4||busy.Contains(Site.Key(p,q))){open=false;break;}
                        }
                        if(!open)continue;
                        var f=Ring(kind,x,y,size,face^1,size==3&&tech>=7,ground,busy);
                        if(f==null)continue;
                        int score=f.TreeCount*5+(3-size)*4;
                        if(score==0)return f;
                        if(score<best){preferred=f;best=score;}
                    }
                    continue;
                }
                // Leave a three-tile approach at the gate. Dig only connected
                // runs on the landward side and preserve streets and water.
                foreach(int sign in new[]{-1,1}){
                    var run=new List<int>();
                    for(int n=2;n<=10;n++){
                        int x=gx-dy*sign*n,y=gy+dx*sign*n;
                        int ax=x+2*dx,ay=y+2*dy,key=Site.Key(ax,ay);
                        if(!wall.Contains(Site.Key(x,y))||busy.Contains(key)||busy.Contains(Site.Key(x+dx,y+dy)))break;
                        int value=ground(ax,ay),between=ground(x+dx,y+dy);
                        if((value!=1&&value!=5)||(between!=1&&between!=5))break;
                        run.Add(key);
                    }
                    if(run.Count>=4){trench.AddRange(run);busy.UnionWith(run);}
                }
            }
            if(kind==DefenceLine.Redoubt)return preferred;
            if(kind!=DefenceLine.Ditch||trench.Count==0)return null;
            return WorkLine(kind,trench,new[]{-1,-1,-1,-1},X,Y,Radius+3,ground);
        }
    }
}
