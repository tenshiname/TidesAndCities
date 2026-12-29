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
        public static int Road(int era,int side)=>Math.Min(side*2,48+era*era*9+side*era/55);
        public static int Layers(int pop,int tech)=>pop>=240&&tech>=8?4:pop>=100&&tech>=5?3:2;
        public static bool Within(int dx,int dy,int reach)=>dx*dx+dy*dy<=reach*reach;
    }
}