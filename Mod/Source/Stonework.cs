using System;

namespace Tides.Naval
{
    public sealed partial class Fort
    {
        // A fort is a maintenance contract, not the lifetime of the buildings.
        // A missing previously commissioned building is damage, not free construction.
        // 0 = empty, -1 = work paid for, positive = persistent native ID.
        public long[] Stones;
        public void BindSites()
        {
            if(Route==null||Stones!=null&&Stones.Length==Route.Length)return;
            Stones=new long[Route.Length];
            for(int i=0;i<Stones.Length;i++)if(Hp[PartAt(i)]>0)Stones[i]=-1;
        }
        public bool Gap(int j)
        {
            if(Stones==null||Hp[j]<=0)return false;
            for(int i=First(j);i<End(j);i++)
                if(Stones[i]==0&&(Terrain==null||Terrain[i]))return true;
            return false;
        }
        void CommissionWork(int j)
        {
            if(Stones==null)return;
            for(int i=First(j);i<End(j);i++)
                if(Stones[i]==0&&Terrain[i])Stones[i]=-1;
        }
        public bool ReadStone(int i,long id,int life)
        {
            if(Stones[i]<=0)return false;
            int j=PartAt(i);
            if(Stones[i]!=id||life<=0)
            {
                Stones[i]=0;
                Recheck=true;RebuildDelay=System.Math.Max(84,RebuildDelay);
                if(Hp[j]>0){
                    Rest=8;
                    if(Suppressed==null)Suppressed=new int[Tier.Length];
                    Suppressed[j]=8;
                    if(Job==j)Defer(8);
                    Helpers.RemoveAll(h=>h.Part==j);
                }
                return true;
            }
            if(life<Hp[j]){Hp[j]=life;Rest=8;RebuildDelay=System.Math.Max(18,RebuildDelay);}
            return false;
        }
        public static int Frame(int tier,bool gate,bool tower,bool gun,bool vertical,bool damaged)
        {
            int material=tier<4?0:tier<8?1:2;
            int shape=gun?3:gate?1:tower?2:0;
            return ((material*4+shape)*2+(vertical?1:0))*2+(damaged?1:0);
        }
    }
}
