using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly List<int[]> towerFire=new List<int[]>();
        readonly HashSet<Actor> gunCrews=new HashSet<Actor>();
        int towerShots;

        // A defender can serve one nearby platform. Never shoot through another
        // curtain of masonry, a mountain or an unrelated town's wall.
        bool TowerLane(Fort home,WallCell c,WorldTile t)
        {
            int dx=t.x-c.X,dy=t.y-c.Y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            bool parapet=true;
            for(int i=1;i<n;i++){
                var p=Tile(c.X+(int)Math.Round((double)dx*i/n),c.Y+(int)Math.Round((double)dy*i/n));
                if(p==null||p.Type.mountains)return false;
                if(!HighWall(p.building)){parapet=false;continue;}
                // Elevated archers can fire along their own parapet, not across
                // a second curtain, another tower or an independent ruin.
                Barrier wall;
                if(!parapet||!blocking.TryGetValue(p,out wall)||wall.Fort!=home||wall.Cell.Corner)return false;
            }
            return true;
        }
        void FireTowers()
        {
            towerFire.Clear();gunCrews.Clear();
            if(blocking==null)return;
            foreach(var e in current)if(e.Error==null&&(e.War||e.UnderRaid))
            foreach(var f in e.R.Forts){
                bool engaged=f.ContactUntil>clock||f.Rest>0;
                if(f.Cells==null||f.Earthwork||(clock+f.City)%(engaged?2:3)!=0)continue;
                IndexShoreUnits();
                int shots=0;
                for(int i=0;i<f.Cells.Length&&shots<3;i++){
                    var c=f.Cells[i];
                    if((!c.Corner&&!c.Gate)||!f.Intact(i)||batteries.Contains(f.Route[i]))continue;
                    Barrier b;var t=Point(f.Route[i]);
                    if(t==null||!blocking.TryGetValue(t,out b)||b.Fort!=f||!b.Standing(t))continue;
                    int tier=f.Tier[c.Part],range=Fort.TowerRange(tier),best=int.MaxValue,near=25;
                    Actor target=null,crew=null;
                    for(int x=(c.X-range)>>4;x<=(c.X+range)>>4;x++)
                    for(int y=(c.Y-range)>>4;y<=(c.Y+range)>>4;y++){
                        List<Actor> bucket;
                        if(!shoreUnits.TryGetValue(Site.Key(x,y),out bucket))continue;
                        foreach(var a in bucket){
                            if(!Live(a)||a.kingdom==null)continue;
                            int d=D(t,a.current_tile);
                            if(a.kingdom==e.K){
                                if(d<=near&&!Driving(a)&&!Assigned(e,a)&&!gunCrews.Contains(a)&&Soldier(a,e.K)){
                                    crew=a;near=d;
                                }
                            }else if(d<=range*range&&!a.is_invincible&&!shelled.Contains(a)&&b.Enemies.Contains(a.kingdom)&&TowerLane(f,c,a.current_tile)){
                                int priority=d-(siegeDetail.Contains(a)?256:0);
                                if(priority<best){target=a;best=priority;}
                            }
                        }
                    }
                    if(target==null||crew==null)continue;
                    int damage=Fort.Volley(tier,D(t,target.current_tile),c.Gate);
                    if(damage==0)continue;
                    var tile=target.current_tile;
                    gunCrews.Add(crew);shelled.Add(target);
                    towerFire.Add(new[]{c.X,c.Y,tile.x,tile.y,tier});
                    SoundAt(c.X,c.Y,tier>=7?Cue.Gun:tier>=4?Cue.Bolt:Cue.Bow);
                    HurtTroop(target,damage,false,e.K.id,"塔射");
                    shots++;towerShots++;f.ReturnFire(clock,tier);
                }
            }
            gunCrews.Clear();
        }
        void DrawTowerFire(float t)
        {
            foreach(var p in towerFire){
                if(!bounds.Contains(new Vector2(p[0],p[1]))&&!bounds.Contains(new Vector2(p[2],p[3])))continue;
                bool gun=p[4]>=7;
                float u=t*(gun?2.5f:1.6f);
                if(u<1){
                    if(u<.3f)Dot(p[0]+.5f,p[1]+1.8f,.47f,Gold);
                    for(int i=0;i<3;i++){
                        float v=Math.Max(0,u-.04f*i);
                        Dot(Mathf.Lerp(p[0],p[2],v)+.5f,Mathf.Lerp(p[1]+1.8f,p[3]+.6f,v)+(gun?1:4)*v*(1-v),
                            (.21f-.05f*i),gun?Gold:Paper);
                    }
                }else if(u<1.5f)Burst(p[2]+.5f,p[3]+.6f,(u-1)*2,gun,false,false);
            }
        }
    }
}
