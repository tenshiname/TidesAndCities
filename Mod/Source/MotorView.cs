using System;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        int motorPage;
        Sprite MotorSprite(Rig v,bool move,bool native=true){
            int key=(native?3100:3200)+(int)v.Kind*4+(move?1:0)+(v.HP*2<v.Life()?2:0);
            Sprite image;
            if(!art.TryGetValue(key,out image))art[key]=image=TownArt.Vehicle(v.Kind,move,v.HP*2<v.Life(),native);
            return image;
        }
        void ParkedMotors(){
            foreach(var e in current)if(e.Error==null)
            foreach(var v in e.R.Motors){
                if(v.Driver>=0||v.HP<=0||!bounds.Contains(new Vector2(v.X,v.Y)))continue;
                var t=Tile(v.X,v.Y);if(!Land(t)||t.hasBuilding())continue;
                structures.Put(sceneRoot,"Objects",MotorSprite(v,false,false),v.X+.5f,v.Y+.45f,-.15f,
                    v.Build==0?Color.white:new Color(.55f,.49f,.4f),v.Left?-1:1);
            }
        }
        void DrawMotors(float t,float scale){
            foreach(var p in gunFire){
                if(!bounds.Contains(new Vector2(p[0],p[1]))&&!bounds.Contains(new Vector2(p[2],p[3])))continue;
                int kind=p[4];bool stone=kind==(int)RigKind.Catapult,rail=kind==(int)RigKind.Rail;
                bool gun=kind==3||kind>=5&&!rail;
                float u=kind==4?t:Math.Min(1,t*(gun?1.65f:3.3f));
                if(kind==4||kind==0){Burst(p[2]+.5f,p[3]+.8f,t,kind==4,false,false);continue;}
                if(u<1){
                    if(!stone&&u<.32f)Dot(p[0]+.5f,p[1]+1.2f,.66f,rail?spray:Gold);
                    for(int i=0;i<(stone?2:rail?9:4);i++){
                        float z=Math.Max(0,u-i*(rail?.06f:.022f));
                        Dot(Mathf.Lerp(p[0],p[2],z)+.5f,Mathf.Lerp(p[1]+1.25f,p[3]+.6f,z)+(gun?(stone?17:12)*z*(1-z):0),
                            stone?.44f-i*.16f:.32f-.03f*i,stone?(i==0?Ink:Muted):i==0?Paper:rail?spray:Gold);
                    }
                }else Burst(p[2]+.5f,p[3]+.6f,gun?(t-.606f)*2.52f:(t-.303f)*1.43f,!stone,false,false);
            }
            if(!overlay||scale<7)return;
            foreach(var pair in mounted){
                var v=pair.Value;
                if(v.HP<=0||v.HP==v.Life()||!bounds.Contains(new Vector2(v.X,v.Y)))continue;
                var a=World.world.units.get(pair.Key);if(!Live(a))continue;
                float x=a.current_position.x,y=a.current_position.y+1.9f;
                float q=(float)v.HP/v.Life();
                Stroke(new Vector2(x,y),2.3f,.25f,0,Ink,3);
                Stroke(new Vector2(x-(1-q),y),2*q,.13f,0,q<.35f?Color.red:Mint,4);
            }
        }
        void GaragePanel(Entry e){
            var r=e.R;int pagesCount=Math.Max(1,(r.Motors.Count+5)/6);
            motorPage=Mathf.Clamp(motorPage,0,pagesCount-1);
            Emblem(30,7,42,3);
            PrintAt(84,7,247,40,"载具 "+r.Motors.Count+"   损失 "+r.MotorLosses,Gold,17);
            if(Chip(332,7,45,39,"◀",Slate,Paper))motorPage=(motorPage+pagesCount-1)%pagesCount;
            PrintAt(379,7,106,39,(motorPage+1)+" / "+pagesCount,Muted,15,true);
            if(Chip(489,7,45,39,"▶",Slate,Paper))motorPage=(motorPage+1)%pagesCount;
            for(int i=0;i<5;i++){
                var k=i==0?Rig.BatteryAt(e.Army.Age):(RigKind)(i-1);int x=18+i*221;
                Block(new Rect(x,59,212,68),Sea);
                PrintAt(x+8,63,202,29,Rig.Names[(int)k]+" · "+Knowledge.Ages[Rig.Need(k)-1],e.Army.Age>=Rig.Need(k)?Mint:Muted,16);
                PrintAt(x+8,94,202,26,"器件 "+Rig.Cost(k)+"   工期 "+Rig.Time(k)+" 轮",Paper,14);
            }
            if(r.Motors.Count==0){
                PrintAt(80,223,978,52,"尚无在册装备",Gold,22,true);
                PrintAt(80,290,978,52,"青铜时代可造冲车。工坊与陆军达到对应等级且有富余器件时自动投产。",Paper,17,true);
                PrintAt(80,341,978,46,"每 "+(e.War?4:7)+" 名可战士兵支持一个生产名额，另需留存至少 1 个器件。",Muted,16,true);
            }
            for(int i=0;i<6;i++){
                int n=motorPage*6+i;if(n>=r.Motors.Count)break;
                var v=r.Motors[n];int y=138+i*76;
                var a=v.Driver>=0?World.world.units.get(v.Driver):null;
                bool active=Live(a);
                Block(new Rect(18,y,1100,70),active&&armyFocus==v.Driver?Teal:Sea);
                Picture(new Rect(28,y+5,80,60),MotorSprite(v,false).texture);
                PrintAt(121,y+4,259,29,v.Name(),Gold,17);
                PrintAt(121,y+34,259,28,active?a.getName():v.Build>0?"组装中 · "+v.Build+" 轮":"待接收",Muted,14);
                PrintAt(383,y+5,188,27,"耐久 "+v.HP+"/"+v.Life(),Paper,15);
                Meter(385,y+42,164,v.HP,v.Life(),v.HP*3<v.Life()?Color.red:Mint);
                PrintAt(599,y+5,215,28,v.Kind==RigKind.Ram?"破门":v.Kind==RigKind.Rider?"近战冲击":"弹药 "+v.Ammo+"/"+v.Clip(),Paper,15);
                PrintAt(599,y+34,215,28,"攻击 "+v.Shots+"   击倒 "+v.Frags,Muted,14);
                PrintAt(806,y+5,142,28,v.Status,Mint,15);
                PrintAt(806,y+34,142,28,v.X+", "+v.Y,Muted,14);
                if(active&&Chip(958,y+15,68,40,"乘员",Slate,Gold)){armyFocus=v.Driver;Navigate(15);}
                if(active&&Chip(1030,y+15,76,40,"跟随",Teal,Mint)){
                    ScrollWindow.moveAllToRightAndRemove(false);
                    SelectedUnit.clear();SelectedUnit.select(a,true);World.world.followUnit(a);return;
                }
            }
            PrintAt(28,599,1084,43,"工坊整补每次消耗 1 器件。乘员离开后装备留在原地，等待同国战士接手。",Muted,15);
        }
    }
}
