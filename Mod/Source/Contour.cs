using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public sealed partial class District
    {
        // The search operates on whole plots. A dock at the other end of the
        // map never changes the size of the raster used for a local circuit.
        struct Box : IEquatable<Box> {
            public int L,R,B,T;
            public Box(int k){L=R=k>>16;B=T=k&65535;}
            public void Add(int key){
                int x=key>>16,y=key&65535;
                L=Math.Min(x,L);R=Math.Max(x,R);B=Math.Min(y,B);T=Math.Max(y,T);
            }
            public Box Join(Box p){
                return new Box{L=Math.Min(L,p.L),R=Math.Max(R,p.R),B=Math.Min(B,p.B),T=Math.Max(T,p.T)};
            }
            public Box Pad(int n){return new Box{L=L-n,B=B-n,R=R+n,T=T+n};}
            public bool Has(Box p){return L<=p.L&&B<=p.B&&R>=p.R&&T>=p.T;}
            public int Minimum(){return 2*(R-L+T-B+4);}
            public bool Equals(Box p){return L==p.L&&B==p.B&&R==p.R&&T==p.T;}
            public override bool Equals(object obj){return obj is Box&&Equals((Box)obj);}
            public override int GetHashCode(){return unchecked(((L*397+R)*397+B)*397+T);}
            public int Compare(Box p){
                if(L!=p.L)return L.CompareTo(p.L);if(B!=p.B)return B.CompareTo(p.B);
                return R!=p.R?R.CompareTo(p.R):T.CompareTo(p.T);
            }
        }
        struct Target { public Box Area;public int Value; }
        // Reuse a bounded priority queue and raster for every candidate in one survey.
        sealed class CircuitSearch {
            readonly int[] cost,dist,prev,heap,place;
            int size;
            readonly int[] step=new int[4];
            public CircuitSearch(int limit){
                int n=(limit/4+18)*(limit/4+18);
                cost=new int[n];dist=new int[n];prev=new int[n];heap=new int[n+1];place=new int[n];
            }
            void Offer(int id,int value,int from){
                int pos=place[id];if(pos==0)pos=++size;
                dist[id]=value;prev[id]=from;
                while(pos>1&&dist[heap[pos/2]]>value){
                    heap[pos]=heap[pos/2];place[heap[pos]]=pos;pos/=2;
                }
                heap[pos]=id;place[id]=pos;
            }
            int Pop(){
                int id=heap[1],last=heap[size--],p=1;
                place[id]=-1;
                if(size==0)return id;
                while(2*p<=size){
                    int next=2*p;
                    if(next<size&&dist[heap[next+1]]<dist[heap[next]])next++;
                    if(dist[heap[next]]>=dist[last])break;
                    heap[p]=heap[next];place[heap[p]]=p;p=next;
                }
                heap[p]=last;place[last]=p;return id;
            }
            // Slit the band above the protected box. A 4-neighbour path from
            // one lip to the opposite lip at the SAME height closes around the
            // whole box; it cannot take a shortcut through the protected area.
            public List<int> Find(Box box,int budget,Func<int,int,int> ground,HashSet<int> existing){
                const int margin=6;
                int x0=box.L-margin-1,y0=box.B-margin-1;
                int w=box.R-x0+margin+2,h=box.T-y0+margin+2,n=w*h;
                int mid=(box.L+box.R)/2-x0,top=box.T-y0;
                step[0]=1;step[1]=-1;step[2]=w;step[3]=-w;
                Array.Clear(cost,0,n);
                for(int j=1;j<h-1;j++)for(int i=1;i<w-1;i++){
                    int x=x0+i,y=y0+j;
                    if(x<0||y<0)continue;
                    int gap=Math.Max(Math.Max(box.L-x,x-box.R),Math.Max(box.B-y,y-box.T));
                    if(gap<=0)continue;
                    int g=ground(x,y);
                    if(g!=1&&g!=2&&g!=5)continue;
                    int rate=existing!=null&&existing.Contains(Site.Key(x,y))?6:g==5?17:10;
                    cost[j*w+i]=rate+(gap==1?2:gap>3?1:0);
                }
                // Necessary condition: both ends of each protected scanline
                // must have a legal crossing. Reject coastal dead ends cheaply.
                for(int j=margin+1;j<h-margin-1;j++){
                    bool west=false,east=false;
                    for(int d=1;d<=margin;d++){
                        west|=cost[j*w+d]!=0;east|=cost[j*w+w-1-d]!=0;
                    }
                    if(!west||!east)return null;
                }
                for(int i=margin+1;i<w-margin-1;i++){
                    bool north=false,south=false;
                    for(int d=1;d<=margin;d++){
                        north|=cost[d*w+i]!=0;south|=cost[(h-1-d)*w+i]!=0;
                    }
                    if(!north||!south)return null;
                }
                int best=int.MaxValue;List<int> path=null;
                for(int row=top+1;row<h-1;row++){
                    if(box.Minimum()+2*(row-top-1)>budget)break;
                    int start=row*w+mid,finish=start+1;
                    if(cost[start]==0||cost[finish]==0)continue;
                    Array.Clear(place,0,n);size=0;Offer(start,cost[start],-1);
                    while(size>0){
                        int u=Pop();
                        if(dist[u]>=best)break;
                        if(u==finish){
                            var loop=new List<int>();
                            for(int p=u;p!=-1;p=prev[p])loop.Add(Site.Key(x0+p%w,y0+p/w));
                            if(loop.Count<=budget&&loop.Count>=16){best=dist[u];path=loop;}
                            break;
                        }
                        int straight=prev[u]==-1?0:u-prev[u];
                        for(int a=0;a<4;a++){
                            int delta=step[a],v=u+delta;
                            if(cost[v]==0||place[v]<0)continue;
                            if(u/w>top&&(delta==1&&u%w==mid||delta==-1&&u%w==mid+1))continue;
                            int price=dist[u]+cost[v]+(straight!=0&&straight!=delta?4:0);
                            if(place[v]==0||price<dist[v])Offer(v,price,u);
                        }
                    }
                    if(best<=box.Minimum()*10+16)break;
                }
                return path;
            }
        }
        // Classify the exact route, not its bounding rectangle. Gates and
        // outer-wall clearance must see every detour made by the pathfinder.
        static District FromLoop(List<int> path,List<Site> sites,Func<int,int,int> ground){
            var d=new District(path[0]>>16,path[0]&65535,sites,ground,0,path.ToArray());
            int w=d.Width,n=d.field.Length;
            var boundary=new bool[n];var queue=new Queue<int>();
            foreach(int k in path)boundary[d.Index(k>>16,k&65535)]=true;
            for(int i=0;i<n;i++)d.inside[i]=true;
            queue.Enqueue(0);d.inside[0]=false;
            while(queue.Count>0){
                int i=queue.Dequeue();
                for(int j=0;j<4;j++){
                    int t=i+(j==0?1:j==1?-1:j==2?w:-w);
                    if(t<0||t>=n||boundary[t]||!d.inside[t])continue;
                    d.inside[t]=false;queue.Enqueue(t);
                }
            }
            d.outline=path;
            return d;
        }
        // Reconnect the two shoulders of an interrupted stretch first. Keep
        // the rest of the surveyed circuit and its exact masonry IDs in place.
        public static District Detour(Fort line,List<Site> sites,Func<int,int,int> ground,Fort inner=null){
            // The new-project limit must not force replacement of a finished
            // 96-tile ring for a two-tile bypass. Only repairs use this reserve.
            int limit=line.Layer==DefenceLine.Inner?104:line.Belt>=3?line.Belt*128+8:264;
            var path=new List<int>(line.Route);
            if(path.Count<8||path.Count>limit)return null;
            District result=null;
            for(int count=0;count<=6;count++){
                int hole=path.FindIndex(k=>{
                    int g=ground(k>>16,k&65535);return g!=1&&g!=2&&g!=5;
                });
                if(hole<0)return result;
                if(count==6)return null;
                result=Bridge(path,hole,limit,sites,ground,inner);
                if(result==null)return null;
                path=result.Edge();
            }
            return null;
        }
        static District Bridge(List<int> path,int hole,int limit,List<Site> sites,Func<int,int,int> ground,Fort inner){
            int n=path.Count;
            var reserved=new HashSet<int>(path);
            if(reserved.Count!=n)return null;
            for(int i=0;i<n;i++)if(!Fort.Touch(path[i],path[(i+1)%n]))return null;
            var before=FromLoop(path,sites,ground);
            var old=before.Audit(reserved);
            // A tight corner occasionally requires dropping a shoulder too.
            for(int reach=1;reach<=6;reach++){
                int left=(hole+n-reach)%n,right=(hole+reach)%n;
                if(2*reach>=n-3)break;
                int a=path[left],b=path[right];
                int ga=ground(a>>16,a&65535),gb=ground(b>>16,b&65535);
                if(ga!=1&&ga!=2&&ga!=5||gb!=1&&gb!=2&&gb!=5)continue;
                var parents=new Dictionary<int,int>();parents.Add(a,a);
                var wave=new Queue<int>();wave.Enqueue(a);
                int[] steps={1,-1,65536,-65536};
                while(wave.Count>0&&!parents.ContainsKey(b)&&parents.Count<360){
                    int p=wave.Dequeue();
                    foreach(int delta in steps){
                        int q=p+delta;
                        if(parents.ContainsKey(q)||q!=b&&reserved.Contains(q))continue;
                        int x=q>>16,y=q&65535;
                        if(x<0||y>=65535||Math.Abs(x-(p>>16))+Math.Abs(y-(p&65535))!=1||Math.Abs(x-(a>>16))+Math.Abs(y-(a&65535))>2*reach+6)continue;
                        int g=ground(x,y);if(g!=1&&g!=2&&g!=5)continue;
                        parents.Add(q,p);wave.Enqueue(q);
                    }
                }
                if(!parents.ContainsKey(b))continue;
                var next=new List<int>();
                for(int p=b;p!=a;p=parents[p])next.Add(p);
                next.Reverse();
                for(int i=(right+1)%n;i!=(left+1)%n;i=(i+1)%n)next.Add(path[i]);
                if(next.Count>limit)continue;
                var d=FromLoop(next,sites,ground);
                if(!Array.Exists(d.Gates(next),g=>g>=0)||!d.Wraps(inner))continue;
                var cover=d.Audit(new HashSet<int>(next));
                if(cover.Safe>=Math.Max(1,old.Safe)&&cover.Housed>=old.Housed&&cover.Stock>=old.Stock)return d;
            }
            return null;
        }
        // Older districts can store an unordered set of paid fragments.
        // Cutting an ordered loop cannot fix those; survey a new circuit instead.
        public static bool Tangled(IList<int> path){
            if(path==null||path.Count<16)return false;
            var tiles=new HashSet<int>(path);int junctions=0,bends=0,breaks=0,n=path.Count;
            for(int i=0;i<n;i++){
                int k=path[i],sides=(tiles.Contains(k+1)?1:0)+(tiles.Contains(k-1)?1:0)
                    +(tiles.Contains(k+65536)?1:0)+(tiles.Contains(k-65536)?1:0);
                if(sides>2)junctions++;
                if(!Fort.Touch(k,path[(i+1)%n]))breaks++;
                if(path[(i+1)%n]-k!=k-path[(i+n-1)%n])bends++;
            }
            return junctions*10>n||bends*5>2*n||breaks>Math.Max(3,n/16);
        }
        // A hairpin encloses a lane too narrow to defend. Short-circuit its two
        // adjacent shoulders using only paid wall tiles, then audit the entire loop.
        public static District Straighten(Fort old,List<Site> sites,Func<int,int,int> ground,Fort inner){
            if(old.Route==null||old.Route.Length<18||old.Route.Length>640)return null;
            var p=new List<int>(old.Route);int n=p.Count;
            for(int i=0;i<n;i++)if(!Fort.Touch(p[i],p[(i+1)%n]))return null;
            var before=FromLoop(p,sites,ground).Audit(new HashSet<int>(p));
            for(int pass=0;pass<48;pass++){
                int start=-1,cut=0;
                for(int i=0;i<p.Count;i++)
                for(int len=3;len<=Math.Min(21,p.Count/4);len+=2){
                    if(len<=cut||!Fort.Touch(p[i],p[(i+len)%p.Count]))continue;
                    start=i;cut=len;
                }
                if(start<0)break;
                if(start+cut>=p.Count){
                    var head=p.GetRange(0,start);
                    p.RemoveRange(0,start);p.AddRange(head);start=0;
                }
                p.RemoveRange(start+1,cut-1);
            }
            if(n==p.Count||p.Count<16)return null;
            var d=FromLoop(p,sites,ground);
            if(!d.Wraps(inner)||!Array.Exists(d.Gates(p),x=>x>=0))return null;
            var after=d.Audit(new HashSet<int>(p));
            return after.Safe>=before.Safe&&after.Housed>=before.Housed&&after.Stock>=before.Stock?d:null;
        }
        static District Search(int cx,int cy,List<Site> sites,Func<int,int,int> terrain,Fort inner,Fort prior){
            int limit=inner==null?96:prior!=null&&prior.Belt>=3?prior.Belt*128:256;
            var plots=new List<Target>();
            var occupied=new HashSet<int>();
            Box keep=default(Box);
            if(inner!=null){
                keep=new Box(inner.Route[0]);foreach(int key in inner.Route)keep.Add(key);
                keep=keep.Pad(1);
            }
            foreach(var s in sites){
                if(s.Ground.Count==0)continue;
                var box=new Box(s.Ground[0]);
                foreach(int key in s.Ground){box.Add(key);occupied.Add(key);}
                if(inner!=null&&keep.Has(box))continue;
                if(box.Minimum()<=limit)plots.Add(new Target{Area=box,Value=2+(s.Home?5:0)+(s.Storage?4:0)});
            }
            plots.Sort((a,b)=>{
                int dx=Math.Abs(a.Area.L-cx)+Math.Abs(a.Area.B-cy),dy=Math.Abs(b.Area.L-cx)+Math.Abs(b.Area.B-cy);
                return dx==dy?a.Area.Compare(b.Area):dx.CompareTo(dy);
            });
            int cap=limit>256?100:48;
            if(plots.Count>cap)plots.RemoveRange(cap,plots.Count-cap);
            var seen=new HashSet<Box>();var boxes=new List<Box>();
            foreach(var p in plots){
                var b=inner==null?p.Area:p.Area.Join(keep);
                if(b.Minimum()<=limit&&seen.Add(b))boxes.Add(b);
            }
            // Grow unique envelopes, not permutations of the same houses.
            for(int i=0;i<boxes.Count&&boxes.Count<640;i++)foreach(var p in plots){
                var b=boxes[i].Join(p.Area);
                if(b.Minimum()<=limit&&seen.Add(b))boxes.Add(b);
            }
            var ranking=new List<Target>();
            foreach(var box in boxes){
                int weight=0;
                foreach(var p in plots)if(box.Has(p.Area))weight+=p.Value;
                int distance=Math.Abs(box.L+box.R-2*cx)+Math.Abs(box.T+box.B-2*cy);
                ranking.Add(new Target{Area=box,Value=weight*10000/(40+box.Minimum())-Math.Min(80,distance)});
            }
            ranking.Sort((a,b)=>a.Value!=b.Value?b.Value.CompareTo(a.Value):a.Area.Compare(b.Area));
            var cache=new Dictionary<int,int>();
            Func<int,int,int> ground=(x,y)=>{
                if(x<0||y<0)return 6;
                int k=Site.Key(x,y),g;
                if(occupied.Contains(k))return 3;
                if(cache.TryGetValue(k,out g))return g;
                return cache[k]=terrain(x,y);
            };
            var existing=prior?.Closed();
            var search=new CircuitSearch(limit);int bestScore=0,attempts=0;
            District best=null;
            foreach(var target in ranking){
                if(++attempts>(inner==null?160:28))break;
                var box=target.Area;
                while(box.Minimum()<16)box=box.Pad(1);
                var loop=search.Find(box,limit,ground,existing);
                if(loop==null||Tangled(loop))continue;
                var d=FromLoop(loop,sites,ground);
                if(!Array.Exists(d.Gates(loop),g=>g>=0)||!d.Wraps(inner))continue;
                var cover=d.Audit(new HashSet<int>(loop));
                var before=inner==null?d.Audit(null):inner.Report;
                if(cover.Safe<=before.Safe||cover.Housed<before.Housed||cover.Stock<before.Stock)continue;
                if(inner==null&&cover.Housed+cover.Stock<=before.Housed+before.Stock)continue;
                int trees=0,bends=0,reuse=0;
                for(int i=0;i<loop.Count;i++){
                    int k=loop[i];
                    if(ground(k>>16,k&65535)==5)trees++;
                    if(existing!=null&&existing.Contains(k))reuse++;
                    if(loop[(i+1)%loop.Count]-k!=k-loop[(i+loop.Count-1)%loop.Count])bends++;
                }
                int gain=4*(cover.Safe-before.Safe)+4*(cover.Housed-before.Housed)+3*(cover.Stock-before.Stock);
                // Penalize sawtooth corridors, even if they wrap one extra hut.
                if(bends>Math.Max(12,loop.Count/3))continue;
                int price=loop.Count+trees+5*(bends-4)-reuse/3;
                int score=gain*10000/(75+price)+gain*15;
                if(score<=bestScore)continue;
                bestScore=score;best=d;
            }
            return best;
        }
        public static District FirstRing(int cx,int cy,List<Site> assets,Func<int,int,int> ground,Fort prior=null){
            return Search(cx,cy,assets,ground,null,prior);
        }
        public static District NextRing(Fort inner,Fort outer,List<Site> assets,Func<int,int,int> ground){
            var d=Search(inner.X,inner.Y,assets,ground,inner,outer);
            if(d!=null&&outer.Route!=null)d.assessment=new District(outer.X,outer.Y,assets,ground,0,outer.Route);
            return d;
        }
    }
}
