using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    // All tests use eight neighbours: two diagonal wall ends do not seal a path.
    public struct WallCell
    {
        public int X,Y,Part;
        public bool Gate,Corner;
        public WallCell(int x,int y,int part,bool gate,bool corner)
        {X=x;Y=y;Part=part;Gate=gate;Corner=corner;}
    }
    public sealed class Site
    {
        public int X,Y;public bool Home,Storage,Port;
        public List<int> Ground=new List<int>();
        public Site(int x,int y){X=x;Y=y;}
        public static int Key(int x,int y){return (x<<16)|(y&65535);}
        public void Add(int x,int y){Ground.Add(Key(x,y));}
    }
    public sealed class Coverage
    {
        public int Total,Safe,Natural,Home,Housed,Store,Stock,Port,Quay;
        public string Summary(){return Safe+"/"+Total+"  住宅 "+Housed+"/"+Home+"  仓储 "+Stock+"/"+Store+"  港 "+Quay+"/"+Port;}
    }
    public sealed partial class District
    {
        public int MinX,MaxX,MinY,MaxY,CenterX,CenterY;
        public int Width,Height;
        int minSum,maxSum,minDiff,maxDiff;
        readonly List<Site> sites;
        readonly byte[] field;
        readonly bool[] inside;
        // Ground codes: 0 coast/mountain; 1 free; 2 road; 3 city building; 4 other town; 5 tree to fell; 6 sea.
        // Keep a city-wide assessment even if the chosen perimeter is a compact core.
        // Otherwise a smaller candidate makes an existing outer line look useless.
        District assessment;
        public Coverage Protection(HashSet<int> wall){
            if(assessment==null)return Audit(wall);
            if(wall!=null){
                bool local=true;
                foreach(int key in wall)if(!In(key>>16,key&65535)){local=false;break;}
                // A 12-tile core can extend past the original 8-tile outer
                // buffer. Clipping that edge produces a false breach.
                if(local)return Audit(wall);
            }
            return assessment.Audit(wall);
        }
        static int Value(Coverage c){return c.Safe+3*c.Housed+2*c.Stock;}
        public static District ForTown(int cx,int cy,List<Site> assets,Func<int,int,int> ground){
            var full=new District(cx,cy,assets,ground);
            if(!full.Available())return full;
            int perimeter=full.Edge().Count;
            if(perimeter<=160)return full;
            var wide=full.Audit(new HashSet<int>(full.Edge()));
            int weight=Value(wide);
            // A remote outpost should not dictate the city's walls. Sample a bounded
            // set of housing clusters, not a bounding rectangle around every farm.
            int px=cx,py=cy,most=0;
            int step=Math.Max(1,(assets.Count+47)/48);
            for(int i=0;i<assets.Count;i+=step){
                var p=assets[i];if(!p.Home&&!p.Storage)continue;
                int nearby=0;
                foreach(var q in assets)if(Math.Abs(p.X-q.X)<=15&&Math.Abs(p.Y-q.Y)<=15)
                    nearby+=q.Home?4:q.Storage?3:1;
                if(nearby<=most)continue;
                px=p.X;py=p.Y;most=nearby;
            }
            District best=full;int bestScore=int.MinValue;
            foreach(int radius in new[]{9,15,23,32}){
                for(int n=0;n<2;n++){
                    if(n==1&&Math.Abs(px-cx)+Math.Abs(py-cy)<5)continue;
                    var core=new District(n==0?cx:px,n==0?cy:py,assets,ground,radius);
                    var wall=core.Edge();
                    if(wall.Count<4||wall.Count*4>perimeter*3)continue;
                    var c=core.Audit(new HashSet<int>(wall));
                    if(c.Safe==0||wide.Housed>0&&c.Housed==0)continue;
                    int value=Value(c);
                    bool dense=perimeter>240&&wall.Count*2<=perimeter&&
                        c.Housed>=Math.Min(3,wide.Housed)&&value*(perimeter>400?5:3)>=weight;
                    if(value*4<weight*3&&!dense)continue;
                    int trees=0;
                    foreach(int key in wall)if(core.field[core.Index(key>>16,key&65535)]==5)trees++;
                    int score=1000*value/(60+wall.Count+trees)+value;
                    if(score<=bestScore)continue;
                    core.assessment=full;best=core;bestScore=score;
                }
            }
            return best;
        }
        // A first ring must be one walkable masonry circuit, not a collection
        // of detached shore segments. Check the actual protected plots as well.
        public bool Circuit(List<int> edge){
            if(edge.Count<16||edge.Count>96||!Array.Exists(Gates(edge),i=>i>=0))return false;
            var remaining=new HashSet<int>(edge);
            var open=new Stack<int>();open.Push(edge[0]);remaining.Remove(edge[0]);
            while(open.Count>0){
                int k=open.Pop();
                if(remaining.Remove(k-1))open.Push(k-1);
                if(remaining.Remove(k+1))open.Push(k+1);
                if(remaining.Remove(k-65536))open.Push(k-65536);
                if(remaining.Remove(k+65536))open.Push(k+65536);
            }
            return remaining.Count==0;
        }
        public bool Wraps(Fort inner){
            if(inner==null)return true;
            if(!Available()||inner.Route==null)return false;
            // Treat the whole inner wall as a single footprint. Even its melee
            // buffer must be inside, not merely within the outer bounding box.
            var edge=new HashSet<int>(Edge());
            var shell=new Site(inner.X,inner.Y);
            foreach(int k in inner.Route){
                int x=k>>16,y=k&65535;
                if(!In(x,y)||!inside[Index(x,y)])return false;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    if(edge.Contains(k+(dx<<16)+dy))return false;
                shell.Ground.Add(k);
            }
            return Audit(edge,new[]{shell}).Safe==1;
        }
        public District(int cx,int cy,List<Site> assets,Func<int,int,int> ground,int radiusLimit=int.MaxValue,int[] footprint=null)
        {
            sites=assets;
            MinX=cx-12;MaxX=cx+12;MinY=cy-12;MaxY=cy+12;
            minSum=cx+cy-18;maxSum=cx+cy+18;minDiff=cx-cy-18;maxDiff=cx-cy+18;
            foreach(var a in assets)
            {
                if(Math.Max(Math.Abs(a.X-cx),Math.Abs(a.Y-cy))>radiusLimit)continue;
                int buffer=radiusLimit<=15?4:a.Home||a.Storage||a.Port?8:6;
                Include(a.X,a.Y,buffer);
                foreach(var k in a.Ground)Include(k>>16,k&65535,buffer);
            }
            if(footprint!=null&&footprint.Length>0){
                // A new city plot occupying one tile may require a local detour.
                // Re-trace the existing bounds instead of moving the entire wall.
                MinX=MaxX=footprint[0]>>16;MinY=MaxY=footprint[0]&65535;
                foreach(int key in footprint)Include(key>>16,key&65535,0);
                cx=(MinX+MaxX)/2;cy=(MinY+MaxY)/2;
            }
            CenterX=(MinX+MaxX)/2;CenterY=(MinY+MaxY)/2;
            MinX-=2;MinY-=2;MaxX+=2;MaxY+=2;
            Width=MaxX-MinX+1;Height=MaxY-MinY+1;
            if((long)Width*Height>1048576)return;
            // Short diagonal bevels cost as much masonry as a square corner,
            // but create alternating double-depth teeth with 8-way movement.
            int ease=Math.Max(Width,Height); // Straight outer faces instead of double-row diagonal stairs.
            minSum-=ease;maxSum+=ease;minDiff-=ease;maxDiff+=ease;
            field=new byte[Width*Height];inside=new bool[field.Length];
            for(int y=MinY;y<=MaxY;y++)for(int x=MinX;x<=MaxX;x++)
            {
                int i=Index(x,y);
                field[i]=(byte)ground(x,y);
                inside[i]=field[i]!=4&&field[i]!=6&&x>=MinX+2&&y>=MinY+2&&x<=MaxX-2&&y<=MaxY-2
                       &&x+y>=minSum&&x+y<=maxSum&&x-y>=minDiff&&x-y<=maxDiff;
            }
            // A bounding box can include small islands and thin peninsulas.
            // Keep the continuous city landmass, not a wall around every sandbar.
            int seed=-1,nearest=int.MaxValue;
            for(int i=0;i<inside.Length;i++)if(inside[i]&&field[i]!=0){
                int dist=Math.Abs(MinX+i%Width-cx)+Math.Abs(MinY+i/Width-cy);
                if(dist<nearest){nearest=dist;seed=i;}
            }
            if(seed<0){Array.Clear(inside,0,inside.Length);return;}
            var land=new bool[inside.Length];var spread=new Queue<int>();
            spread.Enqueue(seed);land[seed]=true;
            while(spread.Count>0){
                int i=spread.Dequeue();
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
                    int k=i+x+y*Width;
                    if(land[k]||!inside[k]||field[k]==0)continue;
                    spread.Enqueue(k);land[k]=true;
                }
            }
            for(int i=0;i<inside.Length;i++)inside[i]=land[i];
            // Open narrow spits with a 5x5 footprint. Keep buildings and the
            // surrounding melee buffer, not a single-file trail to an empty cape.
            var solid=new bool[inside.Length];
            for(int i=0;i<inside.Length;i++)if(inside[i]){
                bool core=true;
                for(int dy=-2;dy<=2&&core;dy++)for(int dx=-2;dx<=2;dx++)
                    if(!inside[i+dy*Width+dx])core=false;
                if(!core&&field[i]!=3)continue;
                const int radius=2;
                for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++)
                    solid[i+dy*Width+dx]=true;
            }
            if(solid[seed])for(int i=0;i<inside.Length;i++)inside[i]&=solid[i];
            // Trim unoccupied cul-de-sacs without cutting around individual houses.
            for(int pass=0;pass<3;pass++){
                var tips=new List<int>();
                for(int i=0;i<inside.Length;i++)if(inside[i]&&field[i]!=3&&field[i]!=2){
                    if((!inside[i-1]&&!inside[i+1])||(!inside[i-Width]&&!inside[i+Width]))tips.Add(i);
                }
                if(tips.Count==0)break;
                foreach(int i in tips)inside[i]=false;
            }
            // Pruning a neck can leave an isolated lobe. Flood again from town.
            if(inside[seed]){
                Array.Clear(land,0,land.Length);land[seed]=true;spread.Enqueue(seed);
                while(spread.Count>0){
                    int i=spread.Dequeue();
                    for(int j=0;j<4;j++){
                        int k=i+(j<2?1:-1)*(j%2==0?1:Width);
                        if(!land[k]&&inside[k]){land[k]=true;spread.Enqueue(k);}
                    }
                }
                Array.Copy(land,inside,land.Length);
            }
            // Trace around occupied plots touching the perimeter, never across a roof.
            // Interior houses are not holes in the district.
            var q=new Queue<int>();
            for(int i=0;i<field.Length;i++)if(inside[i]&&field[i]==3&&Boundary(i))
            {inside[i]=false;q.Enqueue(i);}
            while(q.Count>0)
            {
                int i=q.Dequeue();
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                {
                    int k=i+x+y*Width;
                    if(inside[k]&&field[k]==3){inside[k]=false;q.Enqueue(k);}
                }
            }
        }
        bool Boundary(int i)
        {
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
            {
                int k=i+x+y*Width;
                if(!inside[k]&&field[k]!=0)return true;
            }
            return false;
        }
        void Include(int x,int y,int b)
        {
            MinX=Math.Min(MinX,x-b);MaxX=Math.Max(MaxX,x+b);
            MinY=Math.Min(MinY,y-b);MaxY=Math.Max(MaxY,y+b);
            b=b*3/2;
            minSum=Math.Min(minSum,x+y-b);maxSum=Math.Max(maxSum,x+y+b);
            minDiff=Math.Min(minDiff,x-y-b);maxDiff=Math.Max(maxDiff,x-y+b);
        }
        int Index(int x,int y){return (y-MinY)*Width+x-MinX;}
        bool In(int x,int y){return x>=MinX&&x<=MaxX&&y>=MinY&&y<=MaxY;}
        public bool Available(){return field!=null;}
        List<int> outline;
        public List<int> Edge()
        {
            if(outline==null)outline=Trace();
            return new List<int>(outline);
        }
        List<int> Trace()
        {
            var wall=new List<int>();
            if(field==null)return wall;
            for(int i=0;i<field.Length;i++)
            {
                if(inside[i]&&(field[i]==1||field[i]==2||field[i]==5)&&Boundary(i))
                    wall.Add(Site.Key(MinX+i%Width,MinY+i/Width));
            }
            wall.Sort((a,b)=>{
                int angle=Math.Atan2((a&65535)-CenterY,(a>>16)-CenterX).CompareTo(Math.Atan2((b&65535)-CenterY,(b>>16)-CenterX));
                return angle!=0?angle:a.CompareTo(b);
            });
            // A bay or a row of houses can intersect the same radial line many times.
            // Keep contiguous tiles together so one breach does not punch holes across town.
            var remaining=new HashSet<int>(wall);var ordered=new List<int>(wall.Count);
            foreach(int start in wall)
            {
                int k=start;
                while(remaining.Remove(k))
                {
                    ordered.Add(k);int near=k,score=int.MinValue;
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {
                        int next=k+(dx<<16)+dy;if(!remaining.Contains(next))continue;
                        int priority=dx==0||dy==0?10:0;
                        if(ordered.Count>1&&next-k==k-ordered[ordered.Count-2])priority+=3;
                        if(priority>score){near=next;score=priority;}
                    }
                    if(near==k)break;
                    k=near;
                }
            }
            return ordered;
        }
        public int[] Gates(List<int> path)
        {
            int[] chosen={-1,-1,-1,-1},scores={-99999,-99999,-99999,-99999};
            for(int i=0;i<path.Count;i++)
            {
                int x=path[i]>>16,y=path[i]&65535;
                int sx=x-CenterX,sy=y-CenterY;
                int side=Math.Abs(sx)*Height>Math.Abs(sy)*Width?(sx<0?0:1):(sy<0?2:3);
                int step=side<2?1:Width,k=Index(x,y);
                int outward=(side%2==0?-step:step),outer=k+outward,inner=k-outward;
                if(inside[outer]||!inside[inner]||Boundary(inner))continue;
                if(field[outer]==0||field[outer]==6||field[outer]==3||field[inner]==3)continue;
                int along=side<2?Width:1;
                // Two wall shoulders and an actual through road beat a road
                // running parallel to the rampart. Never open a gate to water.
                int roads=(field[k]==2?2:0)+(field[inner]==2?1:0)+(field[outer]==2?1:0);
                int score=roads*100-Math.Abs(side<2?sy:sx);
                if(inside[k-along]&&inside[k+along]&&Boundary(k-along)&&Boundary(k+along))score+=45;
                if(field[outer]==5||field[inner]==5)score-=28;
                if(score>scores[side]){scores[side]=score;chosen[side]=i;}
            }
            return chosen;
        }
        // Flood from land outside the district, not from walls or water. Count a building
        // as exposed if any land cell of its footprint, or a melee neighbour, can be reached.
        public Coverage Audit(HashSet<int> closed,IEnumerable<Site> plots=null)
        {
            var c=new Coverage();
            if(field==null)return c;
            bool[] blocked=new bool[field.Length],visited=new bool[field.Length];
            if(closed!=null)foreach(int k in closed)
            {
                int x=k>>16,y=k&65535;
                if(In(x,y))blocked[Index(x,y)]=true;
            }
            var q=new Queue<int>();
            for(int i=0;i<field.Length;i++)
            {
                if(field[i]==0||blocked[i])continue;
                if(i<Width||i>=field.Length-Width||i%Width==0||i%Width==Width-1||field[i]==4)
                {visited[i]=true;q.Enqueue(i);}
            }
            while(q.Count>0)
            {
                int i=q.Dequeue(),x=i%Width,y=i/Width;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    if(x+dx<0||y+dy<0||x+dx>=Width||y+dy>=Height)continue;
                    int n=i+dy*Width+dx;
                    if(visited[n]||blocked[n]||field[n]==0)continue;
                    visited[n]=true;q.Enqueue(n);
                }
            }
            foreach(var a in plots??sites)
            {
                bool safe=a.Ground.Count>0;
                foreach(int k in a.Ground)
                {
                    int px=k>>16,py=k&65535;
                    if(px<=MinX||px>=MaxX||py<=MinY||py>=MaxY){safe=false;break;}
                    int i=Index(px,py);
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)if(visited[i+dy*Width+dx])safe=false;
                }
                c.Total++;if(safe)c.Safe++;
                if(a.Home){c.Home++;if(safe)c.Housed++;}
                if(a.Storage){c.Store++;if(safe)c.Stock++;}
                if(a.Port){c.Port++;if(safe)c.Quay++;}
            }
            return c;
        }
    }

    public sealed partial class Fort
    {
        // Starts includes the end sentinel. Legacy saves omit it until surveyed.
        public int[] Starts;
        public int First(int part){return Starts==null?part*6:Starts[part];}
        public int End(int part){return Starts==null?Math.Min(Route.Length,part*6+6):Starts[part+1];}
        public int PartAt(int i){return Cells!=null?Cells[i].Part:Locate(Starts,i);}
        static int Locate(int[] starts,int i){
            if(starts==null)return i/6;
            int j=Array.BinarySearch(starts,i);return j>=0?j:~j-1;
        }
        public static bool Touch(int a,int b){
            return Math.Abs((a>>16)-(b>>16))+Math.Abs((a&65535)-(b&65535))==1;
        }
        static int[] Sections(int[] route){
            var cuts=new List<int>{0};
            for(int i=1;i<route.Length;i++)
                if(i-cuts[cuts.Count-1]>=6||!Touch(route[i-1],route[i]))cuts.Add(i);
            cuts.Add(route.Length);
            return cuts.ToArray();
        }
        void PlaceTowers(){
            var wall=new HashSet<int>(Route);
            var reserved=new HashSet<int>();
            foreach(int door in Doors)if(door>=0)reserved.Add(Route[door]);
            // First guard structural corners, then flank gates and cover long straights.
            for(int pass=0;pass<3;pass++)for(int i=0;i<Route.Length;i++){
                int k=Route[i];if(Cells[i].Gate||Cells[i].Corner)continue;
                bool horizontal=wall.Contains(k-65536)||wall.Contains(k+65536);
                bool vertical=wall.Contains(k-1)||wall.Contains(k+1);
                if(pass==0&&!(horizontal&&vertical))continue;
                if(pass==1&&!Array.Exists(Doors,j=>j>=0&&Math.Abs((k>>16)-(Route[j]>>16))+Math.Abs((k&65535)-(Route[j]&65535))==3))continue;
                if(!horizontal&&!vertical)continue;
                int space=pass==2?8:3;
                bool near=false;
                for(int dy=1-space;dy<space&&!near;dy++)
                    for(int dx=1-space;dx<space;dx++)if(reserved.Contains(k+(dx<<16)+dy)){near=true;break;}
                if(near)continue;
                reserved.Add(k);Cells[i].Corner=true;
            }
        }
        public int Radius,Job=-1,Rest,RebuildDelay;
        public int[] Tier,Hp,Route,Doors;
        public Dictionary<int,long> Superseded;
        [JsonIgnore] public WallCell[] Cells;
        [JsonIgnore] public bool[] Terrain;
        [JsonIgnore] public int[] Stations,Trees;
        [JsonIgnore] public int TreeCount;
        [JsonIgnore] public Coverage Report,Original,NoWalls,Potential;
        [JsonIgnore] public int Wide,Tall,SurveyAt,Cursor;
        [JsonIgnore] public bool Recheck;
        public int CountBuilt()
        {
            if(Tier==null)return 0;
            int total=0;
            for(int i=0;i<Tier.Length;i++)if(Hp[i]>0&&(Stations==null||Stations[i]>=0))total++;
            return total;
        }
        // Negative scores favour an open breach, then a battered gate.
        // Do not entice a squad away from a wall that is about to fall.
        public static int ApproachCost(int d2,int hp,int maximum,bool gate){
            if(hp<=0)return d2-200;
            return d2*3+(gate?0:15)+24*hp/Math.Max(1,maximum);
        }
        public static int TowerRange(int tier){return tier<2?0:tier<4?5:tier<7?7:tier<9?9:11;}
        public static int TowerHit(int tier,int distance2,bool staffed,bool hostile){
            int r=TowerRange(tier);
            return !staffed||!hostile||r==0||distance2>r*r?0:tier<4?3:tier<7?6:tier<9?10:14;
        }
        public int Strength(int p){return Tier[p]==0?0:18+Tier[p]*12;}
        public bool Intact(int i){return Terrain[i]&&Hp[Cells[i].Part]>0&&(Stones==null||Stones[i]>0);}
        public bool Valid()
        {
            if((int)Layer<0||(int)Layer>(int)DefenceLine.Inner||Layer!=DefenceLine.Curtain&&Route==null)return false;
            if(Radius==0)return Hp==null&&Tier==null&&Route==null;
            if(Starts!=null){
                if(Route==null||Starts.Length<2||Starts.Length>Route.Length+1||Starts[0]!=0||Starts[Starts.Length-1]!=Route.Length)return false;
                for(int i=1;i<Starts.Length;i++){
                    int prev=Starts[i-1],end=Starts[i];
                    if(end<=prev||end>Route.Length||end-prev>6)return false;
                    for(int k=prev+1;k<end;k++)if(!Touch(Route[k-1],Route[k]))return false;
                }
            }
            int parts=Route==null?12:Starts==null?(Route.Length+5)/6:Starts.Length-1;
            if(Radius<1||Radius>2048||Job< -1||Job>=parts||Tier==null||Hp==null||Tier.Length!=parts||Hp.Length!=parts)return false;
            if(Route==null&&(Radius<4||Radius>10))return false;
            if(Route!=null&&(Route.Length<4||Route.Length>16384||Doors==null||Doors.Length!=4))return false;
            if(Stones!=null&&(Route==null||Stones.Length!=Route.Length))return false;
            if(Route!=null)foreach(int i in Doors)if(i< -1||i>=Route.Length)return false;
            for(int i=0;i<parts;i++)if(Tier[i]<0||Tier[i]>10||Hp[i]<0||Hp[i]>Strength(i))return false;
            return true;
        }
        public HashSet<int> Closed()
        {
            var keys=new HashSet<int>();
            if(Route!=null)
            {
                for(int i=0;i<Route.Length;i++)if(Hp[PartAt(i)]>0&&(Terrain==null||Terrain[i])&&(Stones==null||Stones[i]>0))keys.Add(Route[i]);
            }
            else if(Radius>0)
            {
                for(int side=0;side<4;side++)for(int t=-Radius;t<Radius;t++)
                {
                    int x=X+(side==0?t:side==1?Radius:side==2?-t:-Radius);
                    int y=Y+(side==0?Radius:side==1?-t:side==2?-Radius:t);
                    if(Hp[side*3+(t< -1?0:t>1?2:1)]>0)keys.Add(Site.Key(x,y));
                }
            }
            else for(int i=-4;i<=4;i++)if(Segment(X+i)>0)keys.Add(Site.Key(X+i,Y));
            return keys;
        }
        // Split an existing contract without moving, repairing or adding buildings.
        // Keep all former six-cell boundaries so unlike grades never merge on load.
        void SplitLegacy(){
            var cuts=new List<int>{0};
            for(int i=1;i<Route.Length;i++)if(i%6==0||!Touch(Route[i-1],Route[i]))cuts.Add(i);
            cuts.Add(Route.Length);Starts=cuts.ToArray();
            if(cuts.Count-1==Tier.Length)return;
            int n=cuts.Count-1;
            var levels=new int[n];var health=new int[n];
            for(int j=0;j<n;j++){levels[j]=Tier[cuts[j]/6];health[j]=Hp[cuts[j]/6];}
            Tier=levels;Hp=health;Job=-1;Worker=0;Lease=Work=Cursor=0;
            Coast=null;Suppressed=retry=null;
        }
        public void Prepare(Func<int,int,int> terrain)
        {
            if(Route==null)return;
            if(Cells==null)
            {
                if(Starts==null)SplitLegacy();
                Cells=new WallCell[Route.Length];Terrain=new bool[Cells.Length];Stations=new int[Tier.Length];Trees=new int[Tier.Length];
                for(int i=0;i<Route.Length;i++)
                    Cells[i]=new WallCell(Route[i]>>16,Route[i]&65535,Locate(Starts,i),Array.IndexOf(Doors,i)>=0,false);
                if(!Earthwork)PlaceTowers();
            }
            TreeCount=0;
            for(int i=0;i<Tier.Length;i++)Stations[i]=Trees[i]=-1;
            for(int i=0;i<Cells.Length;i++)
            {
                var cell=Cells[i];int ground=terrain(cell.X,cell.Y);
                bool free=ground==1||ground==2;
                if(Terrain[i]!=free)Recheck=true;
                Terrain[i]=free;
                if(ground==5)
                {
                    TreeCount++;
                    if(Trees[cell.Part]<0)Trees[cell.Part]=i;
                    if(Stations[cell.Part]<0)Stations[cell.Part]=i;
                }
                if(!Terrain[i])continue;
                int previous=Stations[cell.Part];
                bool gap=Stones!=null&&Hp[cell.Part]>0&&Stones[i]==0;
                bool priorGap=previous>=0&&Stones!=null&&Hp[cell.Part]>0&&Stones[previous]==0;
                if(previous<0||!Terrain[previous]||gap&&!priorGap||gap==priorGap&&cell.Gate)Stations[cell.Part]=i;
            }
        }
        // Reuse at most the existing amount of masonry. Never fill a larger wall for free.
        public bool Plan(District d,Func<int,int,int> terrain)
        {
            var path=d.Edge();
            // One admission rule for every new wall, expansion and local repair.
            // An invalid survey must leave the current wall and every paid tile untouched.
            if(path.Count<4||path.Count>16384||Primary&&District.Tangled(path))return false;
            var next=path.ToArray();
            if(Starts!=null&&Route!=null&&Route.Length==next.Length&&new HashSet<int>(Route).SetEquals(next)){
                Doors=d.Gates(new List<int>(Route));Cells=null;Prepare(terrain);Measure(d);return true;
            }
            var old=Closed();
            var salvaged=new List<int[]>();
            if(Tier!=null)
            {
                for(int i=0;i<Tier.Length;i++)if(Tier[i]>0)salvaged.Add(new[]{Tier[i],Hp[i]});
            }
            else if(Level>0)
            {
                foreach(int val in new[]{Gate,Left,Right})if(val>0)salvaged.Add(new[]{Level,Math.Min(val,Max())});
            }
            if(Original==null)Original=d.Audit(old);
            var doors=d.Gates(path);
            var cuts=Sections(next);
            int parts=cuts.Length-1;
            int[] grade=new int[parts],life=new int[parts];
            for(int j=0;Stones==null&&j<salvaged.Count&&j<parts;j++)
            {
                int p=-1,score=-1;
                for(int i=0;i<next.Length;i++)
                {
                    int slot=Locate(cuts,i);if(grade[slot]>0)continue;
                    int priority=old.Contains(next[i])?3:Array.IndexOf(doors,i)>=0?2:1;
                    if(priority>score){score=priority;p=slot;}
                }
                if(p>=0){grade[p]=salvaged[j][0];life[p]=salvaged[j][1];}
            }
            if(Stones!=null&&Route!=null&&Stones.Length==Route.Length){
                // Existing masonry stays on its tile. Expansions must be built
                // by workers, not by moving or duplicating the old city wall.
                var inPlace=new Dictionary<int,int>();
                for(int i=0;i<Route.Length;i++)if(Stones[i]>0&&Hp[PartAt(i)]>0)inPlace[Route[i]]=i;
                // Only the exact paid masonry of this town is eligible for later
                // retirement. No automatic cleanup of ruins from other towns.
                var newKeys=new HashSet<int>(next);
                foreach(var kv in inPlace)if(!newKeys.Contains(kv.Key)){
                    if(Superseded==null)Superseded=new Dictionary<int,long>();
                    Superseded[kv.Key]=Stones[kv.Value];
                }
                var kept=new long[next.Length];
                Array.Clear(grade,0,parts);Array.Clear(life,0,parts);
                for(int i=0;i<next.Length;i++){
                    int oldIndex;
                    if(!inPlace.TryGetValue(next[i],out oldIndex))continue;
                    kept[i]=Stones[oldIndex];
                    int j=Locate(cuts,i),k=PartAt(oldIndex);
                    if(grade[j]==0||Tier[k]<grade[j])grade[j]=Tier[k];
                    if(life[j]==0||Hp[k]<life[j])life[j]=Hp[k];
                }
                Stones=kept;
            }
            Starts=cuts;Tier=grade;Hp=life;Route=next;Doors=doors;retry=Suppressed=null;Coast=null;
            X=d.CenterX;Y=d.CenterY;Radius=Math.Max(d.Height,d.Width)/2;
            if(Worker!=0||Stones!=null)Work=0;
            wearTick=wearSpent=null;ContactUntil=0;Quiet=0;
            Helpers.Clear();Posts.Clear();Worker=0;Lease=0;Job=-1;Cells=null;
            Prepare(terrain);Measure(d);return true;
        }
        public void Measure(District d)
        {
            Wide=d.Width-4;Tall=d.Height-4;Report=d.Protection(Closed());NoWalls=d.Protection(null);
            Potential=d.Protection(new HashSet<int>(d.Edge()));Recheck=false;
        }
        [JsonIgnore] public bool[] Coast;
        [JsonIgnore] int[] retry;
        [JsonIgnore] public int[] Suppressed;
        public sealed class Crew {
            public int Part=-1,Lease,Progress;
            public long Worker;
        }
        // Extra builders only hold a reservation. No material or finished
        // masonry is credited until the worker is present and work completes.
        [JsonIgnore] public readonly List<Crew> Helpers=new List<Crew>();
        [JsonIgnore] public int Guards,Posted;
        [JsonIgnore] public readonly Dictionary<int,long> Posts=new Dictionary<int,long>();
        public static int GuardPriority(bool gate,bool threat,bool occupied,int distance2){
            return (threat?10000:0)+(gate?90:60)+(occupied?180:0)-Math.Min(160,distance2/10);
        }
        public static int CrewLimit(int people,int length){
            return Math.Min(1+Math.Max(0,people)/18,Math.Min(5,1+length/48));
        }
        public int Builders(int people){
            int crews=CrewLimit(people,Cells.Length);
            return Layer==DefenceLine.Inner&&people>=18?Math.Max(people>=36&&Cells.Length>=60?3:2,crews):crews;
        }
        public static int GuardLimit(int troops,bool alarm){
            return troops<2?0:Math.Min(alarm?6:4,Math.Max(1,troops/(alarm?3:5)));
        }
        public bool Employs(long id){
            if(id<=0)return false;
            if(Worker==id)return true;
            foreach(var h in Helpers)if(h.Worker==id)return true;
            return false;
        }
        public int Working(){
            int n=Worker>0?1:0;
            foreach(var h in Helpers)if(h.Worker>0)n++;
            return n;
        }
        public bool Claimed(int part){
            if(Job==part)return true;
            foreach(var h in Helpers)if(h.Part==part)return true;
            return false;
        }
        public void Postpone(int part,int rounds){
            if(part<0||part>=Tier.Length)return;
            if(retry==null||retry.Length!=Tier.Length)retry=new int[Tier.Length];
            retry[part]=rounds;Cursor=(part+1)%Tier.Length;
        }
        public void Defer(int rounds){
            Postpone(Job,rounds);
            Worker=0;Lease=Work=0;Job=-1;
        }
        public void AdvanceWork()
        {
            if(Rest>0)Rest--;
            if(RebuildDelay>0)RebuildDelay--;
            if(retry!=null)for(int i=0;i<retry.Length;i++)if(retry[i]>0)retry[i]--;
            if(Suppressed!=null)for(int i=0;i<Suppressed.Length;i++)if(Suppressed[i]>0)Suppressed[i]--;
        }
        bool Unsafe(int part){return Rest>0&&(Suppressed==null||Suppressed[part]>0);}
        [JsonIgnore] public bool Primary {get{return Layer==DefenceLine.Curtain||Layer==DefenceLine.Inner;}}
        [JsonIgnore] public int Quiet;
        public bool ExpansionReady(int people,bool supplied,bool danger){
            if(Layer!=DefenceLine.Inner||danger||Rest>0||Stones==null||!CompleteLine()||
                Report==null||NoWalls==null||Report.Safe<=NoWalls.Safe){
                Quiet=0;return false;
            }
            Quiet=Math.Min(12,Quiet+1);
            return Quiet>=12&&people>=16&&supplied&&Report.Safe<Report.Total;
        }
        public void StandDown(){
            Worker=0;Lease=0;Helpers.Clear();AdvanceWork();
        }
        public bool CompleteLine(){
            if(Cells==null||Cells.Length==0)return false;
            for(int i=0;i<Cells.Length;i++)if(!Intact(i))return false;
            return true;
        }
        // Geometry, not the planner's traversal order, defines a join.
        // A bay can split two physically adjacent walls into distant array slices.
        public int Links(int part,HashSet<int> standing){
            int ends=0;
            for(int k=First(part);k<End(part);k++){
                int p=Route[k];
                int near=(standing.Contains(p-1)?1:0)+(standing.Contains(p+1)?1:0)+
                    (standing.Contains(p-65536)?1:0)+(standing.Contains(p+65536)?1:0);
                if(near==0)continue;
                if(k==First(part)||k==End(part)-1)ends+=near;
            }
            return Math.Min(2,ends);
        }
        public int ChooseWork(int tech,bool crew=false,bool treesOnly=false)
        {
            if(tech<2||Stations==null||RebuildDelay>0)return -1;
            int best=-1,top=0;
            var standing=Closed();
            for(int n=0;n<Tier.Length;n++)
            {
                int i=(Cursor+n)%Tier.Length;
                if(Stations[i]<0||Unsafe(i)||retry!=null&&retry[i]>0||Claimed(i)||treesOnly&&Trees[i]<0)continue;
                if(crew&&Tier[i]>0&&Hp[i]>0&&!Gap(i)&&Trees[i]<0)continue;
                int score=Tier[i]>0&&(Hp[i]==0||Gap(i))?500:Trees[i]>=0&&Hp[i]>0?450:Tier[i]==0?400:Hp[i]<Strength(i)?300:Tier[i]<tech?200-Tier[i]*10:0;
                if(score==0)continue;
                if(Tier[i]==0)
                {
                    int links=Links(i,standing);
                    if(crew&&links==0&&!treesOnly)continue;
                    score+=links==2?85:links==1?60:0;
                }
                if(Cells[Stations[i]].Gate)score+=8;
                if(tech>=7&&Coast!=null&&Coast[i]&&Tier[i]<7)score+=Tier[i]==0?6:35;
                if(score>top){top=score;best=i;}
            }
            return best;
        }
        public bool WorkAt(int part,int tech){
            if(!BuildPart(part,tech,ref Work))return false;
            Job=-1;return true;
        }
        public bool BuildPart(int part,int tech,ref int progress)
        {
            if(RebuildDelay>0||part<0||part>=Tier.Length||Stations[part]<0||Trees[part]>=0||tech<2||Unsafe(part))return false;
            if(Hp[part]==Strength(part)&&Tier[part]>=tech&&!Gap(part))return false;
            if(++progress<3)return false;
            progress=0;
            bool patch=Gap(part);
            if(Hp[part]==0||patch)Recheck=true;
            CommissionWork(part);
            if(Tier[part]==0)Tier[part]=Math.Min(tech,Layer==DefenceLine.Redoubt?6:Earthwork?5:2);
            else if(!patch&&Hp[part]==Strength(part)&&Tier[part]<tech)Tier[part]++;
            Hp[part]=Strength(part);Level=Math.Max(Level,Tier[part]);
            return true;
        }
        public void Assault(int part,bool gate,int force)
        {
            if(part<0||part>=Tier.Length||Hp[part]<=0)return;
            if(Layer==DefenceLine.Redoubt&&!gate&&Tier[part]>=7)force=Math.Max(1,force*(Tier[part]>=8?65:80)/100);
            Hp[part]=Math.Max(0,Hp[part]-force*(gate?2:1));
            Rest=8;
            RebuildDelay=Math.Max(RebuildDelay,Hp[part]==0?84:18);
            if(Suppressed==null||Suppressed.Length!=Tier.Length)Suppressed=new int[Tier.Length];
            Suppressed[part]=8;
            if(Job==part)Defer(8);
            Helpers.RemoveAll(h=>h.Part==part);
            if(Hp[part]==0)Recheck=true;
        }
    }
}

