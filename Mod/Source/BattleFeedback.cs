using System;
namespace Tides.Naval
{
    // Root canvas units, not screen pixels. Keep both native edge toolbars free.
    internal struct ReportLayout
    {
        public const int Width=448,Height=212;
        public float Right,Top,Scale;
        public ReportLayout(float w,float h)
        {
            Right=Math.Min(80,w*.14f);
            Top=Math.Min(50,h*.14f);
            Scale=Math.Min(.54f,Math.Min((w-2*Right)/Width,(h*.47f-Top)/Height));
        }
    }

    // Display time is independent of the damage simulation. One trace for one
    // resolved order; multiple arrows never fire a second combat event.
    internal struct OarTrace
    {
        public const int Capacity=192;
        public Battery Kind;
        public long Target;
        public int Damage,Side;
        public bool Hit;
        public float X,Y,EndX,EndY,Age;
        public float ContactTime {get{return Kind==Battery.Ram?.16f:Kind==Battery.Ballista?.51f:.59f;}}
        public float Duration {get{return ContactTime+.8f;}}
        public int Count {get{return Kind==Battery.Ram?0:Kind==Battery.Bow?5:1;}}
        public float Progress(int index){return (Age-index*.067f)/ContactTime;}
        public bool Advance(float delta,bool paused){
            if(!paused)Age+=Math.Min(.1f,Math.Max(0,delta));
            return Age<Duration;
        }
        public static bool Early(Battery weapon){
            return weapon==Battery.Bow||weapon==Battery.Ballista||weapon==Battery.Ram;
        }
    }
}
