using System;
namespace Tides.Naval {
    internal static class Reach {
        static readonly int[] distances={0,32,44,58,78,106,146,206,300,440,680};
        public static int Sea(int era,int supply,int drive,int side){
            int n=Math.Min(10,Math.Max(1,era));
            float scale=Math.Max(.68f,Math.Min(2.7f,(float)Math.Sqrt(side/320.0)));
            // Most early endurance is fixed; steam and resupply change the scale.
            float growth=1+(scale-1)*n*.1f;
            return Math.Max(22,(int)((distances[n]+Math.Min(6,supply)*(3+n*2)+drive*n)*growth));
        }
        static readonly int[] land={0,36,52,74,100,142,205,340,540,960,2304};
        static readonly int[] embassies={0,12,22,34,50,80,130,237,420,780,2200};
        public static int Road(int era,int side)=>Math.Min(side*2,land[Math.Max(1,Math.Min(10,era))]);
        public static int Mission(int era,int side)=>Math.Min(Sea(era,2,1,side),embassies[Math.Max(0,Math.Min(10,era))]);
        public static int Layers(int pop,int tech)=>pop>=240&&tech>=8?4:pop>=100&&tech>=5?3:2;
        public static bool Within(int dx,int dy,int reach)=>dx*dx+dy*dy<=reach*reach;
    }

    // Octile costs in tenths of a tile. The same solver handles islands and land corridors.
    internal sealed class EnvoyPath {
        struct Step {public int X,Y,G,F;}
        readonly System.Collections.Generic.List<Step> heap=new System.Collections.Generic.List<Step>();
        readonly System.Collections.Generic.Dictionary<int,int> best=new System.Collections.Generic.Dictionary<int,int>();
        static int Distance(int x,int y){x=Math.Abs(x);y=Math.Abs(y);return Math.Max(x,y)*10+Math.Min(x,y)*4;}
        void Push(Step v){
            int i=heap.Count;heap.Add(v);
            while(i>0){int p=(i-1)/2;if(heap[p].F<v.F||heap[p].F==v.F&&heap[p].G>=v.G)break;
                heap[i]=heap[p];i=p;}
            heap[i]=v;
        }
        Step Pop(){
            var first=heap[0];int last=heap.Count-1;var v=heap[last];heap.RemoveAt(last);
            if(last==0)return first;
            int i=0;
            while(i*2+1<last){
                int c=i*2+1;if(c+1<last&&heap[c+1].F<heap[c].F)c++;
                if(heap[c].F>=v.F)break;heap[i]=heap[c];i=c;
            }
            heap[i]=v;return first;
        }
        public int Cost(int x,int y,int tx,int ty,int radius,Func<int,int,int> toll,int budget=6144){
            int limit=10*radius,d=Distance(tx-x,ty-y);
            if(d>limit||radius<1||toll(x,y)<0||toll(tx,ty)<0)return -1;
            best.Clear();heap.Clear();best[(x<<16)|y]=0;Push(new Step{X=x,Y=y,F=d});
            while(heap.Count!=0&&budget-->0){
                var p=Pop();if(p.X==tx&&p.Y==ty)return (p.G+9)/10;
                if(best[(p.X<<16)|p.Y]<p.G)continue;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    if(i==0&&j==0)continue;
                    int a=p.X+i,b=p.Y+j;if(a<0||b<0)continue;
                    bool diag=i*j!=0;int g=p.G+(diag?14:10),key=(a<<16)|b;
                    if(best.TryGetValue(key,out int seen)&&seen<=g)continue;
                    int h=Distance(tx-a,ty-b);
                    if(g+h>limit)continue;
                    int extra=toll(a,b);if(extra<0||g+h+extra>limit)continue;
                    if(diag&&(toll(p.X,b)<0||toll(a,p.Y)<0))continue;
                    g+=extra;if(seen>0&&g>=seen)continue;
                    best[key]=g;Push(new Step{X=a,Y=b,G=g,F=g+h});
                }
            }
            return -1;
        }
    }
    internal static class OccupationPace {
        // Only soldiers actually in the objective count; 2:1 is contested, 4:1 is decisive.
        public static int Bonus(int present,int guards){
            if(present<3||present<3*guards)return 0;
            return Math.Min(18,(present-guards*2)/2+(guards==0?5:1));
        }
    }
}
