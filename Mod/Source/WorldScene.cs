using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // WorldBox uses CustomAxis (0,1,-1), sorting layer Objects, order 0.
        // Sort at the foot of a structure like draw_buildings, never at its roof.
        sealed class Batch
        {
            readonly List<SpriteRenderer> slots=new List<SpriteRenderer>();
            int previous;
            public int Count;
            public void Put(Transform root,string layer,Sprite image,float x,float y,float z,Color color,float width=1,float height=1,float angle=0,int order=0)
            {
                if(Count==slots.Count)
                {
                    var go=new GameObject("Tides/"+layer);
                    go.transform.SetParent(root,false);
                    var renderer=go.AddComponent<SpriteRenderer>();
                    renderer.sortingLayerName=layer;
                    renderer.spriteSortPoint=SpriteSortPoint.Pivot;
                    slots.Add(renderer);
                }
                var item=slots[Count++];
                if(order!=item.sortingOrder)item.sortingOrder=order;
                if(item.sprite!=image)item.sprite=image;
                item.transform.position=new Vector3(x,y,z);
                item.transform.localScale=new Vector3(width,height,1);
                if(layer=="EffectsTop")item.transform.localRotation=angle==0?Quaternion.identity:Quaternion.Euler(0,0,angle);
                item.color=color;
                if(!item.enabled)item.enabled=true;
            }
            public void End()
            {
                for(int i=Count;i<previous;i++)slots[i].enabled=false;
                previous=Count;
            }
            public void Hide(){Count=0;End();}
            public void Drop(){slots.Clear();Count=previous=0;}
        }
        readonly Batch structures=new Batch(),effects=new Batch();
        readonly Dictionary<int,Sprite> art=new Dictionary<int,Sprite>();
        Transform sceneRoot;
        int sceneClock=-1;
        Rect bounds;
        bool renderFault;
        bool WallGround(WorldTile t,Fort f)
        {
            return Land(t)&&!BuiltPlot(t)&&!WoodTree(t.building)&&(t.zone_city==null||t.zone_city.id==f.City);
        }
        void HideScene()
        {
            sceneClock=-1;
            if(sceneRoot!=null){structures.Hide();effects.Hide();overlayShips.Hide();}
        }
        void ReleaseScene()
        {
            if(sceneRoot!=null)Destroy(sceneRoot.gameObject);
            sceneRoot=null;structures.Drop();effects.Drop();overlayShips.Drop();
            foreach(var s in art.Values)if(s!=null){Destroy(s.texture);Destroy(s);}
            art.Clear();
        }
        Sprite Sign(int id)
        {
            Sprite s;
            if(!art.TryGetValue(id,out s))art[id]=s=id>=40&&id<45?TownArt.Errand(id-40):id<16?TownArt.Marker(id):TownArt.Shop(id-16);
            return s;
        }
        Sprite Masonry(int tier,int shape,bool damaged,bool vertical)
        {
            int material=tier<4?0:tier<8?1:2;
            int key=64+material*32+shape*4+(damaged?2:0)+(vertical?1:0);
            Sprite s;
            if(!art.TryGetValue(key,out s))art[key]=s=TownArt.Wall(material,shape,damaged,vertical);
            return s;
        }
        void RenderWorld(Camera camera)
        {
            if(camera!=Camera.main||!camera.orthographic||renderFault)return;
            try
            {
                if(Config.worldLoading||lastMap==null||World.world==null||fault!=null||current.Count==0)
                {HideScene();return;}
                if(sceneRoot==null)
                {
                    structures.Drop();effects.Drop();overlayShips.Drop();
                    sceneRoot=new GameObject("Tides/World").transform;
                    DontDestroyOnLoad(sceneRoot.gameObject);sceneClock=-1;
                }
                var p=camera.transform.position;
                float h=camera.orthographicSize,w=h*camera.aspect;
                // Keep an extra strip cached during panning. The camera clips geometry itself.
                if(clock!=sceneClock||p.x-w-3<bounds.xMin||p.x+w+3>bounds.xMax||
                    p.y-h-3<bounds.yMin||p.y+h+3>bounds.yMax||bounds.height>2*h+34)
                {
                    bounds=Rect.MinMaxRect(p.x-w-9,p.y-h-9,p.x+w+9,p.y+h+9);
                    BuildTown();sceneClock=clock;
                }
                effects.Count=0;
                if(h>0)PaintSeas(camera.pixelHeight/(2*h));
                if(h>0&&camera.pixelHeight/(2*h)>4)DrawEffects(camera.pixelHeight/(2*h));
                if(h>0&&camera.pixelHeight/(2*h)>1.6f)DrawOars(camera.pixelHeight/(2*h));
                effects.End();
            }
            catch(Exception e)
            {
                renderFault=true;HideScene();Debug.LogError("[Tides] world renderer stopped: "+e);
            }
        }
        readonly HashSet<int> occupied=new HashSet<int>();
        void BuildTown()
        {
            structures.Count=0;occupied.Clear();ParkedMotors();
            foreach(var e in current)if(e.Error==null)
            foreach(var b in e.R.Shops)
            {
                if(b.X<0||!bounds.Contains(new Vector2(b.X,b.Y)))continue;
                bool free=true;
                for(int i=0;i<4;i++)
                {
                    var t=Tile(b.X+i%2,b.Y+i/2);
                    if(!Land(t)||t.building!=null||t.zone_city==null||t.zone_city.id!=b.City||
                        t.road_island!=null||occupied.Contains(Site.Key(t.x,t.y))){free=false;break;}
                }
                if(!free)continue;
                for(int i=0;i<4;i++)occupied.Add(Site.Key(b.X+i%2,b.Y+i/2));
                structures.Put(sceneRoot,"Objects",Sign(16+(b.Relocating?0:b.Tier)),b.X+1,b.Y+.5f,-.2f,Color.white);
            }
            foreach(var e in current)if(e.Error==null)
            foreach(var f in e.R.Forts)
            {
                if(f.Cells==null||f.X+f.Radius<bounds.xMin||f.X-f.Radius>bounds.xMax||
                    f.Y+f.Radius<bounds.yMin||f.Y-f.Radius>bounds.yMax)continue;
                for(int i=0;i<f.Cells.Length;i++)
                {
                    var c=f.Cells[i];int j=c.Part;
                    if(!f.Terrain[i]||f.Intact(i)||f.Tier[j]==0&&!f.Claimed(j)||!bounds.Contains(new Vector2(c.X,c.Y)))continue;
                    var t=Tile(c.X,c.Y);
                    if(!WallGround(t,f)||t.building!=null||!occupied.Add(f.Route[i]))continue;
                    // Render only scaffolding or rubble. The actual structure belongs to the game.
                    var s=Masonry(f.Tier[j],f.Claimed(j)?4:3,false,false);
                    structures.Put(sceneRoot,"Objects",s,c.X+.5f,c.Y+.5f,-.2f,Color.white);
                }
            }
            structures.End();
        }
        void Dot(float x,float y,float size,Color color,float aspect=1,int order=0)
        {
            effects.Put(sceneRoot,"EffectsTop",Sign(0),x,y,order*.02f,color,size*aspect,size);
        }
        static readonly Color spray=new Color(.5f,.93f,1f);
        void DrawEffects(float scale)
        {
            float t=(float)Math.Max(0,Math.Min(.999,World.world.getCurWorldTime()/Interval-clock));
            DrawVisits(scale);DrawLife(scale,t);
            DrawFlights(t);
            DrawWrecks(t);
            DrawRecovery(t);
            DrawSiege(scale);
            DrawTowerFire(t);
            DrawArmyFire(t);
            DrawMotors(t,scale);
            foreach(var g in engines)
            {
                if(!bounds.Contains(new Vector2(g[0],g[1])))continue;
                int kind=g[6];bool gun=kind>=2;
                Sprite engine;
                if(!art.TryGetValue(720+kind,out engine))art[720+kind]=engine=TownArt.Engine(kind);
                float x=g[0]+.5f,y=g[1]+.5f;
                float kick=g[5]%3==0&&t<.3f?Mathf.Sin(t*10)*.32f:0;
                float facing=g[2]<g[0]?-1:1;
                effects.Put(sceneRoot,"Objects",engine,x+facing*kick*(gun?-1:1),y,-.2f,Color.white,facing,1);
                if(g[5]%3!=0)continue;
                if(kind==0){if(t<.48f)Burst(g[2]+.5f,g[3]+.65f,t*2,false,false,false);continue;}
                if(t<.5f)Dot(Mathf.Lerp(x,g[2]+.5f,t*2),Mathf.Lerp(y+1,g[3]+.65f,t*2)+(gun?1:3)*4*t*(1-2*t),gun?.32f:.4f,gun?Gold:Paper);
                else if(t>=.5f)Burst(g[2]+.5f,g[3]+.65f,t*2-1,gun,false,false);
            }
            if(overlay&&scale>8)foreach(var e in current){
                var op=e.R?.Expedition;
                if(op==null||op.Stage==BeachStage.Return)continue;
                var pos=Point(op.Stage==BeachStage.Muster?op.Shore:op.Beach);
                if(pos!=null&&bounds.Contains(new Vector2(pos.x,pos.y)))
                    effects.Put(sceneRoot,"EffectsTop",Sign(13),pos.x+.5f,pos.y+2.5f,0,Color.white);
            }
            foreach(var p in coastalFire)
            {
                float u=Mathf.Min(1,t*1.6f);
                if(u<1){Dot(p[0]+.5f,p[1]+1,.45f*(1-u),Gold);Dot(Mathf.Lerp(p[0],p[2],u)+.5f,Mathf.Lerp(p[1],p[3],u)+1+6*u*(1-u),.22f,Gold);}
                else Burst(p[2]+.5f,p[3]+.5f,(t-.625f)/.375f,true,false,false);
            }
            if(overlay&&scale>10)foreach(var m in marks)
            {
                if(!bounds.Contains(new Vector2(m.X,m.Y)))continue;
                int icon=m.Icon>0?m.Icon:m.Text=="伐木"?4:m.Text=="警戒"?2:m.Color.g>.97f&&m.Color.b>.5f?3:1;
                effects.Put(sceneRoot,"EffectsTop",Sign(icon),m.X+.5f,m.Y+2.3f,0,Color.white,.65f,.65f);
            }
            foreach(var c in fleet)
            {
                Actor a;
                if(!actors.TryGetValue(c.Ship.Id,out a)||!Live(a)||!a.isRendered())continue;
                float x=a.current_position.x,y=a.current_position.y;
                if(!bounds.Contains(new Vector2(x,y)))continue;
                var v=c.Ship;
                Skin skin;
                if(!skins.TryGetValue(c.Plan,out skin))continue;
                var layout=skin.Layout;
                float pixel=Math.Abs(a.current_scale.x)/layout.Density;
                float vertical=Math.Abs(a.current_scale.y)/layout.Density;
                if(scale>=8&&a.is_moving&&(c.VX!=0||c.VY!=0))
                    Foam(x,y,Mathf.Atan2(c.VY,c.VX),t,Mathf.Max(.35f,pixel*6),false);
                if(v.Fire>0||v.Engine>0||c.Life<25)Smoke(x,y,t,c.Life<25?.88f:.61f,v.Fire>0);
                if(v.Leak>0)Dot(x,y-.05f,.1f,spray,3);
                if(v.Jammed>0)Dot(x+.3f,y,.13f,Gold);
                if(overlay&&scale>9&&(c.Life<100||v.Retreat))
                {
                    float bar=Math.Max(.05f,1.4f/scale),level=y+vertical*(MapShip.Water-layout.Top)+.22f;
                    Dot(x,level,bar*2,Sea,1.8f/(bar*2));
                    Dot(x-.85f+.0085f*c.Life,level,bar,v.Retreat?Color.red:Mint,.017f*c.Life/bar,1);
                }
                if(c.Battery==Battery.Ram&&c.CloseAction&&c.Move&&a.is_moving&&v.Cooldown==0&&c.Target==0)
                    BowWash(x,y,c.FoeX-c.X,c.FoeY-c.Y,t);
                if(c.Target==0||c.InFlight||OarTrace.Early(c.Battery))continue;
                Actor foe;
                float dx=c.StrikeX+.5f,dy=c.StrikeY+.5f;
                if(actors.TryGetValue(c.Target,out foe)&&Live(foe)){dx=foe.current_position.x;dy=foe.current_position.y;}
                if(!c.Hit){dx+=2;dy-=1.3f;}
                int guns=c.Battery==Battery.Guns?Math.Max(1,layout.Mounts):1;
                for(int i=0;i<guns&&t>=i*.05f;i++)
                {
                    if(c.Battery==Battery.Guns&&layout.Mounts>0&&(c.Mask&(1<<i))==0)continue;
                    float sx=layout.Mounts==0?x:x+(layout.GunX[i]+.5f-MapShip.W*.5f)*pixel*(c.Flipped?-1:1);
                    float sy=layout.Mounts==0?y+.3f:y+(MapShip.Water-layout.GunY[i]-.5f)*vertical;
                    Volley(c,sx,sy,dx,dy,t-i*.05f);
                }
            }
        }
        void Volley(Contact c,float x,float y,float dx,float dy,float t)
        {
            bool gun=c.Battery==Battery.Guns;
            if(gun&&c.Plan.Hull.Era==10){
                float u=Mathf.Min(1,t*3.3f);
                if(t<.46f){
                    float angle=Mathf.Atan2(dy-y,dx-x);
                    float span=Mathf.Min(7,Vector2.Distance(new Vector2(dx,dy),new Vector2(x,y))*u);
                    float hx=Mathf.Lerp(x,dx,u),hy=Mathf.Lerp(y,dy,u);
                    for(int k=0;k<12;k++){
                        float d=k*span/12;
                        Dot(hx-d*Mathf.Cos(angle),hy-d*Mathf.Sin(angle),.15f,k<2?Color.white:new Color(.2f,.9f,1,(1-k/12f)*(1-t)),1.3f);
                    }
                    Dot(x,y,.48f*(1-u),Mint);
                }
                if(t>.31f)Burst(dx,dy,(t-.31f)/.69f,c.Hit,c.Result==5,!c.Hit);
                return;
            }
            float arc=gun?1.6f:.45f;
            if(gun&&t<.2f)
            {
                float u=t/.2f,angle=Mathf.Atan2(dy-y,dx-x),flash=(1-u)*(c.Job==Duty.Line?.59f:.36f);
                for(int k=0;k<3;k++)Dot(x+.32f*k*Mathf.Cos(angle),y+.32f*k*Mathf.Sin(angle),flash*(1-k*.18f),k==0?Color.white:k==1?Gold:new Color(1,.33f,.1f),1.3f,2);
            }
            if(gun&&t<.58f)Dot(x-.18f*t,y+t*.8f,.16f+.4f*t,new Color(.8f,.8f,.77f,.58f-t));
            if(t<.62f)for(int j=0;j<4;j++)
            {
                float u=Math.Max(0,t/.62f-j*.018f),w=.14f*(1-j*.16f);
                float px=x+(dx-x)*u,py=y+(dy-y)*u+arc*4*u*(1-u);
                Dot(px,py,w,j==0?Color.white:c.Battery==Battery.Depth?spray:Gold);
            }
            else
            {
                float u=(t-.62f)/.38f;
                Burst(dx,dy,u,c.Hit,c.Result==5,c.Battery==Battery.Depth);
                if(!c.Hit||c.Battery==Battery.Depth)Splash(dx,dy,u,c.Job==Duty.Line?2.3f:1.4f);
            }
        }
    }
}
