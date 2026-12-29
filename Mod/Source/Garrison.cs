using System;
using System.Collections.Generic;
using life.taxi;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly List<Actor> watchCandidates=new List<Actor>();
        readonly Dictionary<int,long> reliefWatch=new Dictionary<int,long>();
        readonly List<int> vacated=new List<int>();
        bool LocalGuard(Actor a,Entry e,Fort f){
            if(!Soldier(a,e.K)||a.city==null)return false;
            int dx=a.current_tile.x-f.ContactX,dy=a.current_tile.y-f.ContactY;
            return Fort.CanRelieve(a.city.id==f.City,f.ContactUntil>clock,a.current_tile.zone_city?.id==f.City,dx*dx+dy*dy)&&
                !dispatched.Contains(a.getID())&&
                !Assigned(e,a)&&!e.R.Council.Column.Contains(a.getID())&&TaxiManager.getRequestForActor(a)==null;
        }
        bool AlertAt(Entry e,WorldTile point){
            if(!e.War&&!e.UnderRaid)return false;
            IndexShoreUnits();
            for(int x=(point.x-12)>>4;x<=(point.x+12)>>4;x++)
            for(int y=(point.y-12)>>4;y<=(point.y+12)>>4;y++){
                if(!shoreUnits.TryGetValue(Site.Key(x,y),out var troops))continue;
                foreach(var a in troops)
                    if(Live(a)&&a.kingdom!=null&&a.kingdom!=e.K&&D(a.current_tile,point)<=144&&
                       (e.K.isEnemy(a.kingdom)||a.kingdom.isEnemy(e.K)))return true;
            }
            return false;
        }
        void Roster(Entry e,Fort f,City city){
            watchCandidates.Clear();reliefWatch.Clear();
            bool contact=f.ContactUntil>clock;
            bool alarm=city.isInDanger()||f.Rest>0||e.War||contact;
            foreach(var a in e.K.getUnits()){
                if(!LocalGuard(a,e,f)||!Land(a.current_tile))continue;
                if(!f.Posts.ContainsValue(a.getID())&&a.is_moving&&a.current_tile.zone_city!=city)continue;
                watchCandidates.Add(a);
            }
            int firstX=0,firstY=0;
            bool broken=contact&&f.Cells!=null&&Array.Exists(f.Cells,c=>c.X==f.ContactX&&c.Y==f.ContactY&&f.Hp[c.Part]==0);
            int limit=Fort.GuardLimit(watchCandidates.Count,alarm);
            if(contact&&watchCandidates.Count>0)limit=Math.Min(6,Math.Max(limit,Math.Min(broken?3:2,watchCandidates.Count)));
            while(reliefWatch.Count<limit&&watchCandidates.Count>0){
                int best=int.MinValue,post=-1,pick=-1;
                for(int i=0;i<f.Cells.Length;i++){
                    var c=f.Cells[i];
                    int dx=c.X-f.ContactX,dy=c.Y-f.ContactY;
                    int range=contact?dx*dx+dy*dy:int.MaxValue;
                    if((!c.Corner&&!c.Gate&&range>(broken?36:4))||!f.Intact(i)||reliefWatch.ContainsKey(i)||batteries.Contains(f.Route[i]))continue;
                    var site=Point(f.Route[i]);if(!Stone(site?.building))continue;
                    bool threat=range<=64||AlertAt(e,site);
                    f.Posts.TryGetValue(i,out long previous);
                    for(int j=0;j<watchCandidates.Count;j++){
                        var a=watchCandidates[j];
                        if(!a.current_tile.isSameIsland(site))continue;
                        int score=Fort.GuardPriority(c.Gate,threat,previous==a.getID(),D(a.current_tile,site));
                        if(range<=64)score+=3000-range*34+(c.Gate||c.Corner?600:0)+
                            Fort.Shoulder(dx,dy,firstX,firstY,broken);
                        if(score>best){best=score;post=i;pick=j;}
                    }
                }
                if(pick<0)break;
                if(reliefWatch.Count==0){firstX=f.Cells[post].X-f.ContactX;firstY=f.Cells[post].Y-f.ContactY;}
                reliefWatch.Add(post,watchCandidates[pick].getID());watchCandidates.RemoveAt(pick);
            }
            f.Posts.Clear();foreach(var kv in reliefWatch)f.Posts.Add(kv.Key,kv.Value);
            watchCandidates.Clear();
        }
        static WorldTile ApproachPost(WorldTile post,WorldTile centre){
            WorldTile best=null;int shortest=int.MaxValue;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var tile=Tile(post.x+i,post.y+j);
                if(!Land(tile)||tile.hasBuilding()||!tile.isSameIsland(post))continue;
                int d=D(tile,centre);
                if(d<shortest){shortest=d;best=tile;}
            }
            return best??post;
        }
        void GuardCurtains(){
            foreach(var e in current)if(e.Error==null)
            foreach(var f in e.R.Forts){
                if(!f.Primary||f.Cells==null)continue;
                var inner=e.R.Forts.Find(w=>w.City==f.City&&w.Layer==DefenceLine.Inner);
                var outer=e.R.Forts.Find(w=>w.City==f.City&&w.Layer==DefenceLine.Curtain);
                if(inner!=null&&outer!=null){
                    var active=inner.ContactUntil>clock?inner:outer.ContactUntil>clock?outer:
                        inner.Rest>0||outer.Rest==0&&!outer.CompleteLine()?inner:outer;
                    if(active!=f){f.Posts.Clear();f.Posted=f.Guards=0;continue;}
                }
                var city=CouncilCity(e,f.City);if(city==null)continue;
                bool engaged=f.ContactUntil>clock;
                bool rotate=engaged&&f.Posts.Count==0||(e.R.Tick+city.id)%(engaged?2:f.Rest>0?3:9)==0;
                if(rotate)Roster(e,f,city);
                f.Posted=0;vacated.Clear();
                foreach(var order in f.Posts){
                    int i=order.Key;
                    var a=World.world.units.get(order.Value);
                    if(i>=f.Cells.Length||!f.Intact(i)||!LocalGuard(a,e,f)){vacated.Add(i);continue;}
                    var site=Point(f.Route[i]);
                    if(!Stone(site?.building)||!site.isSameIsland(a.current_tile)){vacated.Add(i);continue;}
                    dispatched.Add(order.Value);
                    int dist=D(a.current_tile,site);
                    if(dist<=16){
                        f.Posted++;
                        if(!engaged)continue;
                        if(dist<=2){
                            if(a.is_moving)a.stopMovement();
                            continue;
                        }
                    }
                    if(rotate||!a.is_moving)a.goTo(ApproachPost(site,Tile(f.X,f.Y)??city.getTile()));
                }
                foreach(int i in vacated)f.Posts.Remove(i);
                f.Guards=f.Posts.Count;
            }
        }
    }
}
