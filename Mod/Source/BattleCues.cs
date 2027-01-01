using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        enum Cue { Bow, Bolt, Gun, Ram, Stone, Collapse, Impact, Water, Launch, Sink }
        static readonly string[] soundPaths={
            "event:/SFX/WEAPONS/WeaponStartArrow","event:/SFX/WEAPONS/WeaponStartThrow",
            "event:/SFX/EXPLOSIONS/ExplosionSmall","event:/SFX/HIT/HitWood",
            "event:/SFX/HIT/HitStone","event:/SFX/BUILDINGS/DestroyBuildingStone",
            "event:/SFX/HIT/HitMetal","event:/SFX/DESTRUCTION/DropSimpleImpact",
            "event:/SFX/WEAPONS/WeaponShotgunStart","event:/SFX/EXPLOSIONS/ExplosionMiddle"};
        struct Echo{public int X,Y;public Cue Sound;public float Delay;}
        readonly List<Echo> echoes=new List<Echo>();
        readonly float[] audible=new float[soundPaths.Length];
        float soundTime;
        int soundsSent;
        bool mutedByError;
        void SoundAt(int x,int y,Cue sound,float delay=0)
        {
            if(mutedByError||echoes.Count>=64)return;
            var camera=Camera.main;if(camera==null)return;
            var pos=camera.transform.position;float h=camera.orthographicSize;
            if(Mathf.Abs(pos.x-x)>h*camera.aspect+1||Mathf.Abs(pos.y-y)>h+1)return;
            echoes.Add(new Echo{X=x,Y=y,Sound=sound,Delay=delay});
        }
        void SalvoSound(Contact a)
        {
            var k=a.Battery;
            if(k==Battery.Ram){SoundAt(a.X,a.Y,a.Hit?Cue.Ram:Cue.Water,.15f);return;}
            bool bow=k==Battery.Bow||k==Battery.Ballista;
            SoundAt(a.X,a.Y,bow?k==Battery.Bow?Cue.Bow:Cue.Bolt:a.InFlight?Cue.Launch:Cue.Gun);
            if(!a.InFlight)SoundAt(a.StrikeX,a.StrikeY,!a.Hit?Cue.Water:bow?Cue.Ram:Cue.Impact,bow?.55f:.37f);
        }
        struct StrikeMark
        {
            public int X,Y,Life,Max,Loss,Key;
            public float Age;
        }
        readonly List<StrikeMark> strikes=new List<StrikeMark>();
        void WallImpact(Fort f,WallCell c,int loss,bool ranged,long side)
        {
            if(loss<=0)return;
            int key=f.Route[f.First(c.Part)],hp=f.Hp[c.Part];
            NoteWall(f,c,loss,hp==0,side);
            var mark=new StrikeMark{X=c.X,Y=c.Y,Life=hp,Max=f.Strength(c.Part),Loss=loss,Key=key,Age=ranged?-.32f:0};
            SoundAt(c.X,c.Y,hp==0?Cue.Collapse:Cue.Stone,ranged?.32f:0);
            for(int i=0;i<strikes.Count;i++)if(strikes[i].Key==key){
                if(strikes[i].Age<.5f)mark.Loss+=strikes[i].Loss;
                strikes[i]=mark;return;
            }
            if(strikes.Count>=96)strikes.RemoveAt(0);
            strikes.Add(mark);
        }
        partial void CountSfx(bool value);
        void AdvanceCues()
        {
            if(Config.paused||Config.worldLoading)return;
            float dt=Math.Min(.1f,Time.unscaledDeltaTime);
            soundTime+=dt;
            for(int i=strikes.Count-1;i>=0;i--){
                var mark=strikes[i];mark.Age+=dt;
                if(mark.Age>1.45f)strikes.RemoveAt(i);else strikes[i]=mark;
            }
            int played=0;
            for(int i=echoes.Count-1;i>=0;i--){
                var cue=echoes[i];cue.Delay-=dt;
                if(cue.Delay>0){echoes[i]=cue;continue;}
                echoes.RemoveAt(i);
                int index=(int)cue.Sound;
                if(played>=3||audible[index]>soundTime||mutedByError)continue;
                var t=Tile(cue.X,cue.Y);if(t==null)continue;
                try{
                    // Native positional SFX bus respects the player's audio settings.
                    CountSfx(true);
                    MusicBox.playSoundVisibleOnly(soundPaths[index],t);
                    audible[index]=soundTime+.18f;played++;soundsSent++;
                }catch(Exception ex){
                    mutedByError=true;Debug.LogWarning("[Tides] SFX: "+ex.Message);
                }finally{CountSfx(false);}
            }
        }
        void DrawSiege(float scale)
        {
            float k=Mathf.Clamp(14/scale,1,2.5f);
            foreach(var m in strikes){
                var p=new Vector2(m.X+.5f,m.Y+1.2f);
                if(m.Age<0||!bounds.Contains(p))continue;
                bool breach=m.Life<=0;
                float u=m.Age/(breach?1.1f:.72f);
                if(u<1){
                    // First a low roll of dust along the fallen curtain, then a
                    // lighter plume above it. World effects only, never the HUD.
                    if(breach&&scale>=3){
                        float v=Mathf.Sqrt(u);
                        for(int n=-3;n<=3;n++){
                            float side=Mathf.Sin(m.Key%23+n*5.31f);
                            var dust=new Color(.77f+.10f*side,.65f+.09f*side,.49f+.08f*side,.76f*(1-u));
                            var foot=p+new Vector2(n*v*1.14f,-.6f+v*(1+side*.55f));
                            Stroke(foot,1.24f+v,.6f+v*.5f,0,dust,3);
                            dust.a*=.67f;dust.r+=.11f;dust.g+=.14f;dust.b+=.17f;
                            Stroke(foot+new Vector2(u*.75f,v*(1.4f+side)),.66f+v,.56f+v*.59f,0,dust,3);
                        }
                    }
                    if(u<.22f)Stroke(p,k*(breach?2:1),k*.56f,25,Gold,4);
                    for(int i=0;i<(breach?14:6);i++){
                        float spread=(breach?3.8f:1.7f)*u;
                        float lift=(breach?9:4)*u*(1-u);
                        var rock=p+new Vector2(Mathf.Cos(i*2.4f)*spread,lift*(1-(i%4)*.18f)-u);
                        var color=i%2==0?Muted:Paper;color.a=1-u*u;
                        Stroke(rock,k*(breach?.4f:.22f),k*.21f,i*70+240*u,color);
                    }
                }
                if(!overlay)continue;
                var center=p+Vector2.up*(1.65f*k);
                Stroke(center,3.5f*k,.42f*k,0,Ink,4);
                float level=Mathf.Clamp01((float)m.Life/m.Max);
                if(level>0)Stroke(center-Vector2.right*(1-level)*1.6f*k,3.2f*level*k,.23f*k,0,level>.4f?Gold:Color.red,5);
                else for(int j=-1;j<=1;j+=2)Stroke(center,k*1.3f,k*.25f,45*j,Color.red,6);
                if(scale<7)continue;
                int key=512+Mathf.Clamp(Mathf.RoundToInt(100f*m.Loss/m.Max),1,100);
                Sprite glyph;
                if(!art.TryGetValue(key,out glyph))art[key]=glyph=TownArt.HullLoss(key-512);
                effects.Put(sceneRoot,"EffectsTop",glyph,center.x,center.y+(.83f+m.Age*.63f)*k,0,Paper,k,k,0,6);
            }
        }
    }
}
