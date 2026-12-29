using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // Sprite angles follow the simulated leg, not the direction of the victim.
        void Foam(float x,float y,float angle,float t,float length,bool torpedo)
        {
            float ux=Mathf.Cos(angle),uy=Mathf.Sin(angle);
            for(int i=0;i<3;i++)
            {
                float p=(i+t)/3,back=length*(.75f+p*1.75f),width=length*(.16f+p*.48f);
                var tint=new Color(.78f,.98f,1f,(torpedo?.98f:.64f)*(1-p));
                for(int side=-1;side<=1;side+=2)
                    Dot(x-ux*back-uy*side*width,y-uy*back+ux*side*width,.105f+.08f*p,tint,1.3f);
            }
        }
        void Burst(float x,float y,float t,bool hit,bool magazine,bool water)
        {
            float r=(.12f+t*.83f)*(magazine?2:1);
            if(hit&&t<.46f)Dot(x,y,(.52f-t)*(magazine?2:1),Color.white,1.3f);
            int count=magazine?14:7;
            for(int i=0;i<count;i++)
            {
                float a=6.2832f*i/count;
                float lift=(water||!hit?1.35f:.55f)*4*t*(1-t);
                var color=hit?(i%2==0?Gold:new Color(1f,.32f,.08f)):spray;
                if(water&&i%2==0)color=Color.white;
                color.a=1-t*t;
                Dot(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a)*.66f+lift*(1-i%3*.25f),(.21f-.1f*t)*(magazine?1.6f:1),color,water?.6f:1);
            }
            if(hit&&t>.32f)Dot(x-.21f*t,y+1.2f*t,.45f*t,new Color(.17f,.2f,.24f,1-t),1.35f);
        }
        void DrawFlights(float t)
        {
            foreach(var f in admiral.Fire.Active)
            {
                float x=Mathf.Lerp(f.X,f.NextX,t)+.5f,y=Mathf.Lerp(f.Y,f.NextY,t)+.5f;
                if(!bounds.Contains(new Vector2(x,y)))continue;
                float angle=Mathf.Atan2(f.NextY-f.Y,f.NextX-f.X);
                float progress=(f.Step+t)/f.Duration;
                bool air=f.Kind==Battery.Wing,torpedo=f.Kind==Battery.Torpedo;
                float altitude=torpedo?0:Mathf.Sin(progress*Mathf.PI)*(air?2.2f:.95f);
                if(torpedo)Foam(x,y,angle,t,.62f,true);
                else if(air)
                {
                    effects.Put(sceneRoot,"EffectsTop",Sign(5),x,y,0,new Color(.05f,.14f,.2f,.42f),1,1,angle*Mathf.Rad2Deg);
                }
                else for(int i=1;i<=8;i++)
                {
                    float d=.26f*i;
                    Dot(x-Mathf.Cos(angle)*d,y+altitude-Mathf.Sin(angle)*d,.15f+.018f*i,
                        i<3?Gold:new Color(.9f,.92f,.94f,1f-.11f*i));
                }
                if(air)for(int side=-1;side<=1;side+=2)
                {
                    float ox=x-Mathf.Cos(angle)*1.1f-side*Mathf.Sin(angle)*.8f,oy=y-Mathf.Sin(angle)*1.1f+side*Mathf.Cos(angle)*.8f;
                    effects.Put(sceneRoot,"EffectsTop",Sign(5),ox,oy+altitude,0,Color.white,.88f,.88f,angle*Mathf.Rad2Deg);
                }
                // One resolved salvo, fanned tracks for the launchers that fired.
                if(f.Kind==Battery.Missile&&f.Salvo>1){
                    float width=Mathf.Sin(progress*Mathf.PI)*.68f;
                    for(int j=1;j<f.Salvo;j++){
                        float side=(j%2==0?-1:1)*width*((j+1)/2);
                        float xx=x-Mathf.Sin(angle)*side,yy=y+altitude+Mathf.Cos(angle)*side;
                        effects.Put(sceneRoot,"EffectsTop",Sign(6),xx,yy,0,Color.white,.7f,.7f,angle*Mathf.Rad2Deg);
                        Dot(xx-.35f*Mathf.Cos(angle),yy-.35f*Mathf.Sin(angle),.16f,Gold);
                    }
                }
                float size=air?1.27f:torpedo?.8f:.94f;
                effects.Put(sceneRoot,"EffectsTop",Sign(air?5:torpedo?7:6),x,y+altitude,.08f,
                    Color.white,size,size,angle*Mathf.Rad2Deg);
            }
            foreach(var f in admiral.Fire.Resolved)
            {
                float x=f.X+.5f,y=f.Y+.5f;
                if(!bounds.Contains(new Vector2(x,y)))continue;
                if(f.End=="未中"){x+=1.1f;y-=.6f;}
                if(f.Defender!=0&&t<.44f)
                {
                    // Two bursts from the actual responding escort, even if it misses.
                    for(int j=0;j<4;j++)
                    {
                        float p=(t*4.5f+1-j*.07f)%1;
                        Dot(Mathf.Lerp(f.GuardX+.5f,x,p),Mathf.Lerp(f.GuardY+.85f,y+.4f,p),.13f,j==0?Color.white:Gold);
                    }
                }
                bool intercepted=f.End=="近防拦截";
                if(f.Kind==Battery.Torpedo||f.End=="未中")Splash(x,y,t,1.8f);
                Burst(x,y+(intercepted?.75f:0),t,f.Damage>0||intercepted,f.Result==5,f.Kind==Battery.Torpedo);
            }
        }
    }
}
