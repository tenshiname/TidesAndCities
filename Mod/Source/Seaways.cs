using System;
namespace Tides.Naval {
    // Coordinates are fractions of map width/height. Negative elevation is sea.
    internal sealed class Seaways {
        readonly int mode;
        readonly int seed;
        readonly float[] field=new float[256*256];
        public Seaways(int style,int key){
            mode=style;seed=key;
            var rng=new Random(key);
            for(int i=0;i<field.Length;i++)field[i]=(float)(rng.NextDouble()*2-1);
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
        public float At(float s,float t){
            // Rotate and reflect the macro layout without changing the sea margin.
            if((seed&1)!=0){float tmp=t;t=s;s=tmp;}
            if((seed&2)!=0)s=1-s;
            float edge=Min(Min(s,1-s),Min(t,1-t));
            if(edge<.005f)return -.12f;
            float bends=N(s*3+18,t*3+22),turn=N(s*4-8,t*4-4);
            float x=s-.5f+.052f*bends,y=t-.5f+.051f*turn;
            float coast=.042f*N(s*8,t*8)+.026f*N(s*17,t*17)+.013f*N(s*40,t*40)+.006f*N(s*94,t*94);
            float height;
            if(mode==1){
                // Two temperate cores separated by a navigable strait.
                float dx=Abs(x)-.243f;
                float d=(float)Math.Sqrt(dx*dx+y*y*.31f);
                height=.212f-d+coast;
                float channel=Abs(s-.5f+.037f*N(t*4,11))-.017f;
                height=Min(height,channel*1.7f-.007f);
            }else if(mode==2){
                // Staggered islands; a pair of continuous channels between rows.
                float row=(y+.5f)*3;
                int j=(int)Math.Floor(row);
                float v=row-j-.5f;
                float u=(x+.5f)*4+(j==1?.42f:0);
                int i=(int)Math.Floor(u);u-=i+.5f;
                float radius=.397f+.092f*N(i+80,j+63);
                height=.26f*(radius-(float)Math.Sqrt(u*u+v*v))+coast*.68f;
                height=Min(height,(.42f-Abs(v))*.28f-.004f);
            }else{
                // An inland sea with four exits and an island in the middle.
                float d=(float)Math.Sqrt(x*x+y*y);
                height=.132f-Abs(d-.316f)+coast;
                float gate=Min(Abs(x),Abs(y))-.014f;
                height=Max(.06f-d+coast*.35f,Min(height,gate*1.7f-.006f));
            }
            return Min(height,(edge-.059f)*1.65f+coast*.76f+.018f*turn);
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
