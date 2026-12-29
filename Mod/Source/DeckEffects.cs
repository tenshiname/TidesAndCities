using UnityEngine;
using System.Collections.Generic;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        sealed class Wreck
        {
            public Vector2 Point;
            public int Tick;
            public Skin Skin;
            public float Scale,Direction;
        }
        sealed class Recovery
        {
            public Vector2 Point;
            public long Carrier;
            public int Tick,Duration;
        }
        readonly List<Wreck> wrecks=new List<Wreck>();
        readonly List<Recovery> recovering=new List<Recovery>();
        void BreakApart(Contact c)
        {
            Skin s;Actor a;
            if(!skins.TryGetValue(c.Plan,out s)||!actors.TryGetValue(c.Ship.Id,out a))return;
            if(s.Bow==null)
            {
                var texture=s.Texture;
                int split=texture.width/2;
                float y=1f-MapShip.Water/(float)MapShip.H;
                s.Bow=Sprite.Create(texture,new Rect(split,0,split,texture.height),new Vector2(0,y),s.Image.pixelsPerUnit,0,SpriteMeshType.FullRect);
                s.Stern=Sprite.Create(texture,new Rect(0,0,split,texture.height),new Vector2(1,y),s.Image.pixelsPerUnit,0,SpriteMeshType.FullRect);
            }
            if(wrecks.Count>=48)wrecks.RemoveAt(0);
            wrecks.Add(new Wreck{Point=new Vector2(a.current_position.x,a.current_position.y),Skin=s,
                Scale=Mathf.Max(.1f,Mathf.Abs(a.current_scale.y)),Direction=c.Flipped?-1:1,Tick=clock});
        }
        void DrawWrecks(float t)
        {
            foreach(var debris in wrecks)
            {
                var p=debris.Point;var s=debris.Skin;
                float elapsed=clock-debris.Tick+t;
                if(elapsed<0||elapsed>=4||!bounds.Contains(p)||s.Bow==null)continue;
                float k=elapsed/4,dir=debris.Direction,scale=debris.Scale;
                var tint=Color.Lerp(Color.white,new Color(.15f,.35f,.49f,0),k*k);
                float depth=p.y-1.4f*k*k,tilt=k*k*49;
                effects.Put(sceneRoot,"EffectsTop",s.Bow,p.x+dir*k*.74f,depth,.015f,tint,dir*scale,scale*(1-k*.55f),dir*tilt);
                effects.Put(sceneRoot,"EffectsTop",s.Stern,p.x-dir*k*.56f,depth-.35f*k,.015f,tint,dir*scale,scale*(1-k*.6f),-dir*tilt*.75f);
                for(int i=0;i<3;i++)
                {
                    float u=(elapsed-i*.42f)/1.75f;if(u<0||u>=1)continue;
                    Burst(p.x+i-1,p.y+i*.38f,u,true,true,false);
                }
                Smoke(p.x,p.y,elapsed,.82f*(1-k),true);
                for(int j=0;j<20;j++)
                    Dot(p.x+Mathf.Cos(j*.314f)*elapsed,p.y+Mathf.Sin(j*.314f)*elapsed*.52f,.23f*(1-k),spray,1.8f,2);
            }
        }
        void Smoke(float x,float y,float t,float size,bool burning)
        {
            for(int i=0;i<9;i++)
            {
                float u=(t*.87f+i/9f)%1;
                bool fire=burning&&u<.37f;
                float side=Mathf.Sin(i*6.8f+u*7)*.37f;
                var color=fire?(i%2==0?new Color(1,.31f,.07f):Gold):
                    new Color(.14f+u*.23f,.15f+u*.24f,.21f+u*.23f,(1-u)*.88f);
                Dot(x+(side-u*.9f)*size,y+.4f+size*u*5,size*(.32f+.52f*u),color,fire?.84f:1.17f,2);
            }
        }
        void Recall(Flight f)
        {
            if(f.Kind!=Battery.Wing||f.End=="近防拦截"||recovering.Count>=48)return;
            recovering.Add(new Recovery{Point=new Vector2(f.X+.5f,f.Y+.5f),Carrier=f.Source,Tick=clock,Duration=f.Duration});
        }
        void DrawRecovery(float t)
        {
            foreach(var run in recovering)
            {
                Actor a;if(!actors.TryGetValue(run.Carrier,out a)||!Live(a))continue;
                float u=(clock-run.Tick+t)/run.Duration;
                if(u>=1||u<0)continue;
                float dx=a.current_position.x-run.Point.x,dy=a.current_position.y-run.Point.y;
                float angle=Mathf.Atan2(dy,dx);
                float lift=Mathf.Sin(Mathf.PI*u);
                float x=run.Point.x+dx*u-Mathf.Sin(angle)*lift*2,y=run.Point.y+dy*u+Mathf.Cos(angle)*lift*2;
                if(!bounds.Contains(new Vector2(x,y)))continue;
                for(int i=-1;i<=1;i++)
                {
                    float size=i==0?.96f:.72f,spread=i*lift;
                    effects.Put(sceneRoot,"EffectsTop",Sign(5),x-spread*Mathf.Sin(angle),y+2.5f*lift+spread*Mathf.Cos(angle),.1f,
                        new Color(.78f,.92f,1,1-u*u),size,size,angle*Mathf.Rad2Deg);
                }
            }
        }
        void Splash(float x,float y,float t,float size)
        {
            float peak=4*t*(1-t);
            for(int i=-2;i<=2;i++)
            {
                float h=(1-Mathf.Abs(i)*.3f)*peak*size;
                if(h<.02f)continue;
                float px=x+i*(.1f+t*.22f)*size;
                Dot(px,y+h*.5f,h,new Color(.55f,.89f,1,.85f*(1-t)),.13f*size/h,2);
                Dot(px,y+h,.15f*size,new Color(.92f,1,1,1-t),1,3);
            }
        }
    }
}
