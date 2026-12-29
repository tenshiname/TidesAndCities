using System;
using System.Collections.Generic;
namespace Tides.Naval {
    // Coordinates are fractions of map width/height. Negative elevation is sea.
    internal sealed class Seaways {
        readonly int mode;
        int seed;
        readonly float[] field=new float[256*256];
        public Seaways(int style,int key){
            mode=style;
            for(int attempt=0;attempt<12;attempt++){
                seed=unchecked(key+attempt*104729);
                var rng=new Random(seed);isles.Clear();
                if(style==2)Archipelago(rng);
                for(int i=0;i<field.Length;i++)field[i]=(float)(rng.NextDouble()*2-1);
                if(Navigable())break;
            }
        }
        // Reject overly enclosed layouts before allocating any full-size relief.
        bool Navigable(){
            const int n=128;
            int water=0,read=0,end=0;
            var wet=new bool[n*n];
            var queue=new int[n*n];
            for(int i=0;i<n*n;i++){
                wet[i]=At((i%n+.5f)/n,(i/n+.5f)/n)<0;
                if(wet[i])water++;
            }
            if(water<n*n*.32f||water>n*n*.691f)return false;
            void Add(int i){if(i<0||i>=wet.Length||!wet[i])return;wet[i]=false;queue[end++]=i;}
            Add(0);
            while(read<end){int i=queue[read++];Add(i-1);Add(i+1);Add(i-n);Add(i+n);}
            return end>=water*.977f;
        }
        static float Ease(float f)=>f*f*(3-2*f);
        float N(float x,float y){
            int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
            float u=Ease(x-i),v=Ease(y-j);
            int l=i&255,r=(i+1)&255,a=(j&255)*256,b=((j+1)&255)*256;
            float p=field[a+l]+(field[a+r]-field[a+l])*u;
            return p+(field[b+l]+(field[b+r]-field[b+l])*u-p)*v;
        }
        static float Abs(float x)=>Math.Abs(x);
        static float Min(float x,float y)=>Math.Min(x,y);
        static float Max(float x,float y)=>Math.Max(x,y);
        static float Lens(float x,float y,float w,float h){
            x/=w;y/=h;
            return (1-(float)Math.Sqrt(x*x+y*y))*Min(w,h);
        }
        readonly List<float[]> isles=new List<float[]>();
        void Archipelago(Random rng){
            // Poisson-like scatter with satellites, never a rectangular island grid.
            float J()=>((float)rng.NextDouble()-.5f);
            for(int tries=0;tries<320&&isles.Count<17;tries++){
                float x=J()*.86f,y=J()*.86f;
                float r=(tries<12?.149f:tries<65?.108f:.076f)*(1+J()*.54f);
                bool ok=true;
                foreach(var o in isles){
                    float dx=x-o[0],dy=y-o[1],dist=(r+o[2])*.91f;
                    if(dx*dx+dy*dy<dist*dist){ok=false;break;}
                }
                if(ok)isles.Add(new[]{x,y,r,r*(1+J()*.68f),J()*.8f});
            }
        }
        public float At(float s,float t){
            if((seed&1)!=0){float tmp=t;t=s;s=tmp;}
            if((seed&2)!=0)s=1-s;
            float edge=Min(Min(s,1-s),Min(t,1-t));
            if(edge<.008f)return -.115f;
            float a=N(s*3+31,t*3-14),b=N(s*3-41,t*3+18);
            float x=s-.5f+.077f*a+.026f*N(9*s+13,9*t);
            float y=t-.5f+.077f*b+.026f*N(9*s,9*t+41);
            float coast=.040f*N(6*x+41,6*y)+.025f*N(s*16,t*16)+.014f*N(s*36,t*36)
                +.008f*N(s*79,t*79)+.004f*N(s*168,t*168)+.002f*N(s*351,t*351);
            float height,cut=1;
            if(mode==1){
                float bend=.071f*N(t*3,75)+.017f*N(t*9,24)+.045f*(t-.5f);
                float spine=s-.5f+bend;
                float west=Max(Lens(x+.237f,y+.07f,.224f,.395f),Lens(x+.28f,y-.25f,.146f,.185f));
                float east=Max(Lens(x-.217f,y-.055f,.206f,.38f),Lens(x-.29f,y+.3f,.144f,.112f));
                height=Max(west,east)+coast;
                cut=Abs(spine)-.021f-.014f*N(t*4,3)-.008f*coast;
                cut+=Min(.004f,coast*.34f);
            }else if(mode==2){
                height=-1;
                foreach(var land in isles){
                    float dx=x-land[0],dy=y-land[1];
                    if(Abs(dx)>.32f||Abs(dy)>.3f)continue;
                    height=Max(height,Lens(dx+dy*land[4],dy,land[2],land[3]));
                }
                height+=coast*.93f;
                // A meandering deep passage. Off-axis islands may form land bridges.
                cut=Abs(s-.51f+.112f*N(t*2.6f,32)+.032f*N(8*t,10))-.019f+coast*.24f;
            }else{
                float dx=x+.04f,dy=y-.026f;
                float outer=Lens(x,y,.453f,.447f);
                float inlet=Max(Lens(dx,dy,.238f,.176f),Lens(x-.117f,y+.11f,.149f,.135f));
                height=Min(outer,-inlet)+coast;
                float arm=s-.49f+(t-.5f)*(.34f+N(64,42)*.36f)+.078f*N(t*4,34)+.02f*N(t*13,51);
                float arm2=t-.51f-(s-.5f)*.31f+.082f*N(s*3,65)+.028f*N(s*8,42);
                cut=Min(Abs(arm),Abs(arm2))-.021f+coast*.32f;
                float island=Lens(dx-.034f,dy+.014f,.072f,.049f)+coast*.5f;
                height=Max(island,Min(cut*1.7f,height));cut=1;
            }
            float shoals=.038f*N(18*s+8,18*t)-.034f+coast*.36f;
            if(height>-.091f)height=Max(height,Min(shoals,-.024f-height*.46f));
            float rim=(edge-.053f)*1.6f+.028f*N(s*8+43,t*8)+coast*.58f;
            return Min(Min(height,cut*1.55f),rim);
        }
        public int Band(float h,float s,float t){
            if(h<-.067f)return 0;
            if(h<-.026f)return 1;
            if(h<0)return 2;
            if(h<.0045f)return 3;
            float ridge=Abs(N(s*9+137,t*9+85)+N(s*26,t*26)*.29f);
            if(h>.027f&&ridge<.22f){
                float folds=N(s*17+82,t*17-77)+.55f*N(s*42,t*42)+.26f*N(s*106,t*106);
                if(h>.059f&&ridge<.052f+.06f*folds&&folds>-.16f)return 7;
                if(ridge<.123f+folds*.094f&&folds>-.58f)return 6;
            }
            return h>.028f+.015f*N(s*14,t*14)?5:4;
        }
    }
}
