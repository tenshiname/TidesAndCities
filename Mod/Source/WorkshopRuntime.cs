using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // A city annex occupies a two by two mod plot. Native construction always has priority.
        static bool Plot(City city,int x,int y,Fort f)
        {
            for(int i=0;i<4;i++)
            {
                var tile=Tile(x+i%2,y+i/2);
                if(!Land(tile)||tile.zone_city!=city||tile.building!=null||tile.road_island!=null)return false;
            }
            if(f!=null&&f.Cells!=null)foreach(var c in f.Cells)
                if(c.X>=x&&c.X<=x+1&&c.Y>=y&&c.Y<=y+1)return false;
            return true;
        }
        static bool SiteFor(City city,WorldTile center,Works b,Fort f)
        {
            for(int radius=2;radius<=15;radius++)
                for(int side=0;side<4;side++)for(int k=-radius;k<radius;k++)
                {
                    int x=center.x+(side==0?k:side==1?radius:side==2?-k:-radius);
                    int y=center.y+(side==0?-radius:side==1?k:side==2?radius:-k);
                    if(!Plot(city,x,y,f)||!center.isSameIsland(Tile(x,y)))continue;
                    b.X=x;b.Y=y;return true;
                }
            return false;
        }
        static void Care(Entry e,City city,Works b)
        {
            var r=e.R;
            if(b.Parts<(r.Law==0?1:4))return;
            Actor hurt=null;
            int need=0;
            foreach(var a in e.Local(city.id))
            {
                if(!Live(a)||a.city!=city||a.asset.is_boat||a.isInsideSomething())continue;
                int loss=a.getMaxHealth()-a.getHealth();
                if(loss<=need)continue;
                need=loss;hurt=a;
            }
            if(hurt==null||!b.Spend())return;
            hurt.restoreHealth(Math.Min(need,(r.Law==0?6:3)+(r.Has(Art.Clinic)?3:0)+(e.War&&r.Has(Art.Medic)?5:0)));
            if(r.Has(Art.Canopy))r.Lessons=Math.Min(12,r.Lessons+6);
            r.Lineage.Inspire(1);
            b.Status="救治伤员";
        }
        Works RunWorkshop(Entry e,City city,WorldTile center,Fort f,int offset)
        {
            var r=e.R;
            if(r.Tech[1]==0)return null;
            var b=r.Shops.Find(z=>z.City==city.id);
            if(b==null)
            {
                b=new Works{City=city.id};r.Shops.Add(b);
            }
            int day=r.Tick+offset;
            if(b.X>=0&&!Plot(city,b.X,b.Y,f))
            {
                b.Worker=0;b.X=b.Y=-1;b.Relocating=b.Tier>0;b.Survey=0;
            }
            if(b.X<0)
            {
                if(r.Tick<b.Survey)return b;
                b.Survey=r.Tick+35;
                if(!SiteFor(city,center,b,f)){b.Status="等候 2×2 空地";return b;}
            }
            if(!b.Relocating)
            {
                if(day%12==0)b.Patch(r,f);
                if(day%(r.Has(Art.Dew)?10:20)==0)Care(e,city,b);
                if(b.Parts>=2&&r.Invest(b,e.Ports.Count>0))b.Status="国家试制";
            }
            if(city.isInDanger()||!city.hasAnyFood()||city.getPopulationPeople()<4)
            {
                b.Worker=0;b.Status=city.isInDanger()?"避战停工":!city.hasAnyFood()?"缺粮停工":"至少 4 名居民";return b;
            }
            if(!b.Relocating)b.Renew(r,day);
            if(b.Next>r.Tick)return b;
            int wood=city.amount_wood;
            int need=b.Relocating?0:b.WoodNeed(r,wood);
            if(need<0)
            {
                b.Worker=0;b.Status=need==-2?"器件满仓":"存木需达 "+(1+b.Reserve(r));return b;
            }
            var site=Tile(b.X,b.Y);
            Actor a=b.Worker==0?null:World.world.units.get(b.Worker);
            if(!Live(a)||a.city!=city||a.isInsideSomething()||a.is_profession_warrior||a.is_unconscious||
               b.Lease<=0||(f!=null&&f.Employs(b.Worker)))
            {
                b.Worker=0;b.Status="等候工匠";
                if(day%3!=0)return b;
                a=Volunteer(e,city,site,f==null?0:f.Worker);
                if(a==null)return b;
                b.Worker=a.getID();b.Lease=22;
                if(D(a.current_tile,site)>9)a.goTo(site);
            }
            b.Lease--;
            string task=b.Relocating?"迁建":b.Tier<r.Tech[1]&&need==1?"修建工坊":need==1?"开料":"加工器件";
            marks.Add(new Mark(a.current_tile,task,Gold));
            if(D(a.current_tile,site)>9){b.Status=task+" · 赶路";return b;}
            b.Worker=0;
            if(b.Relocating){b.Relocating=false;b.Status="迁建完成";b.Next=r.Tick+5;return b;}
            int before=b.Timber;
            b.Visit(r,wood);
            var home=r.DistrictLife(city.id);home?.Residents.Labour(a.getID(),r.Tick);
            PayShift(home,city,a);
            if(b.Timber>before)city.takeResource("wood",1);
            return b;
        }
    }
}
