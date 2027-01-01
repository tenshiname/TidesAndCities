using System;
using UnityEngine;

namespace Tides.Naval
{
    // Drawn from the foundations up. One map square = 8 texels. No GUI icons.
    internal sealed partial class TownArt
    {
        const int line=0x312836,deep=0x514349,timber=0x864638,board=0xc48146,straw=0xffcf68,
            rock=0x817777,stone=0xbbb09e,rim=0xffedbb,steel=0x56607b,ice=0xabbcce,
            clay=0xd26537,tile=0x8a3932,window=0xffe592,blue=0x36778c,glow=0x67f6ee;
        readonly int w,h;
        readonly Color32[] data;
        TownArt(int width,int height){w=width;h=height;data=new Color32[w*h];}
        void B(int x,int y,int width,int height,int color,int a=255)
        {
            var c=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)a);
            for(int j=Math.Max(0,y);j<Math.Min(h,y+height);j++)
                for(int i=Math.Max(0,x);i<Math.Min(w,x+width);i++)data[j*w+i]=c;
        }
        Sprite Make(string name,float baseY,float ppu=8)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name=name};
            t.SetPixels32(data);t.Apply(false,!name.StartsWith("Tides/Arms/")&&!name.StartsWith("Tides/Civic/")&&!name.StartsWith("Tides/Wall/")&&name!="Tides/Battery");
            var s=Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,baseY/h),ppu,0,SpriteMeshType.FullRect);
            s.name=name;return s;
        }
        public static Sprite Wall(int material,int shape,bool broken,bool vertical)
        {
            var art=new TownArt(8,20);
            art.Defence(material,shape,broken,vertical);
            return art.Make("Tides/Wall/"+material+"/"+shape,3);
        }
        void Defence(int m,int shape,bool broken,bool vertical)
        {
            // shape 1: gate; 2: watchtower; 3: breach; 4: construction.
            if(shape==3||shape==4)
            {
                B(0,1,8,2,deep,140);
                for(int i=0;i<3;i++){B(i*3,i==1?2:1,2,2,rock);B(i*3,2,2,1,stone);}
                if(shape==4){B(1,2,1,5,timber);B(6,2,1,5,timber);B(0,5,8,1,board);}
                return;
            }
            bool wood=m==0;
            int face=wood?board:m==1?stone:ice,shade=wood?timber:m==1?rock:steel;
            int top=shape==2?13:shape==1?11:vertical?12:9;
            B(0,0,8,top,line);B(0,1,8,top-2,shade);
            if(wood)
            {
                for(int i=0;i<8;i+=2){B(i,2,1,top-2,face);B(i,top,1,1,straw);}
                B(0,3,8,1,timber);B(0,6,8,1,deep);
            }
            else
            {
                for(int j=2;j<=top-2;j+=2)
                for(int i=-j%4;i<8;i+=4)B(i,j,3,1,face);
                B(0,top-2,8,1,deep);B(0,top-1,8,1,face);
                for(int i=0;i<8;i+=4){B(i,top,2,2,shade);B(i,top+1,2,1,rim);}
                B(0,1,8,1,deep);B(0,2,2,1,shade);B(4,4,2,1,shade);
                if(m==2){B(0,top-3,8,1,blue);B(1,top-3,2,1,glow);B(6,top-3,1,1,glow);}
            }
            if(vertical&&shape==0){B(0,2,1,top-1,line);B(7,2,1,top-1,face);}
            if(!wood){
                B(0,1,8,1,deep);B(0,2,8,1,shade);
                B(0,top-3,8,1,deep);B(0,top-2,8,1,face);
                B(1,3,2,1,m==1?0x988777:0x67758a);B(5,5,2,1,m==1?0xa99e8b:0x8691a8);
            }
            if(shape==1)
            {
                B(1,0,6,7,line);B(2,7,4,1,line);B(2,0,4,6,0,0);
                B(2,6,4,1,timber);B(3,8,2,2,straw);
                B(1,2,1,4,shade);B(6,2,1,4,shade);B(2,7,4,1,face);
                B(0,5,1,1,window);B(7,5,1,1,window);
            }
            if(shape==2)
            {
                B(0,8,8,5,deep);B(1,8,6,4,shade);B(3,9,2,3,line);B(3,9,1,2,window);
                for(int j=0;j<4;j++){B(j,12+j,8-2*j,1,tile);B(j,13+j,7-2*j,1,clay);}
                B(0,11,2,1,face);B(5,10,2,1,deep);
                if(m==2){
                    B(0,11,8,6,line);B(1,12,6,4,steel);B(1,15,6,1,ice);
                    B(2,13,4,1,deep);B(2,13,3,1,glow);
                    B(3,16,2,3,steel);B(1,18,6,1,ice);B(6,18,1,1,glow);
                }else{
                    B(4,16,1,4,timber);B(5,18,3,2,straw);B(5,18,2,1,clay);
                }
            }
            if(broken){B(5,6,1,3,line);B(4,5,1,2,line);B(3,4,1,1,line);B(5,0,2,2,rock);}
        }
        public static Sprite Outwork(int frame)
        {
            var a=new TownArt(8,20);
            if(frame<52){
                bool vertical=(frame&1)!=0,wire=frame>=50;
                for(int u=0;u<8;u++)for(int v=0;v<8;v++){
                    int col=v==0||v==7?timber:v==6?board:v==1?rock:v==2?deep:line;
                    if(v==4&&u%4==0)col=timber;
                    if(wire&&(u%4==v-2||u%4==5-v))col=ice;
                    a.B(vertical?v:u,vertical?u:v,1,1,col);
                }
                if(wire){a.B(1,4,1,4,steel);a.B(6,4,1,4,steel);}
                return a.Make("Tides/Wall/field/"+frame,0);
            }
            bool bunker=frame>=56;
            a.B(0,0,8,9,line);a.B(1,1,6,7,bunker?steel:rock);
            a.B(0,7,8,2,bunker?ice:stone);a.B(1,9,6,1,rim);
            a.B(1,5,6,2,deep);a.B(2,5,4,1,line);
            if(bunker){
                a.B(1,10,6,2,steel);a.B(2,12,4,1,ice);
                a.B(1,2,6,1,rock);a.B(2,6,2,1,window);a.B(6,11,1,4,steel);
            }else{
                a.B(0,9,2,2,stone);a.B(6,9,2,2,stone);
                a.B(2,9,4,3,deep);a.B(3,11,2,3,steel);a.B(3,13,2,1,line);
                a.B(1,3,2,1,clay);a.B(5,2,2,1,stone);
            }
            if((frame&2)!=0)a.B(0,5,4,1,steel);
            if((frame&1)!=0){a.B(4,7,1,3,line);a.B(3,6,1,2,line);a.B(0,0,3,2,rock);}
            return a.Make("Tides/Wall/fort/"+frame,3);
        }
        public static Sprite Vehicle(RigKind kind,bool move,bool damaged,bool native)
        {
            var a=new TownArt(24,18);
            int sand=0xc7b783,olive=0x78865b,shade=0x43563d,khaki=0xaab77a;
            if((int)kind>=5){
                bool bow=kind==RigKind.Catapult,rail=kind==RigKind.Rail;
                int shell=damaged?clay:bow?board:rail?0x4b7690:kind==RigKind.Howitzer?olive:0x69647b;
                a.B(1,3,19,4,line);a.B(2,4,17,2,shell);a.B(2,6,15,1,damaged?timber:steel);
                for(int x=3;x<=14;x+=11){
                    a.B(x,0,6,6,line);a.B(x+1,1,4,4,bow?board:shade);
                    a.B(x+2,move?2:1,2,move?2:3,steel);
                }
                if(bow){
                    for(int i=0;i<8;i++){
                        a.B(5+i/2,6+i,3,1,timber);a.B(14-i/2,6+i,2,1,board);
                        a.B(3+i*2,15-i,3,2,line);a.B(3+i*2,16-i,2,1,straw);
                    }
                    a.B(1,13,6,2,board);a.B(2,15,4,3,steel);a.B(10,11,2,2,ice);
                }else{
                    a.B(4,6,11,5,line);a.B(5,7,9,3,shell);
                    for(int i=0;i<12;i++){
                        int dy=kind==RigKind.Howitzer?i/2:i/4;
                        a.B(11+i,8+dy,1,4,line);a.B(11+i,9+dy,1,2,i%4==0?steel:shell);
                        if(rail)a.B(11+i,10+dy,1,1,0x7be9ff);
                    }
                    a.B(3,7,2,6,line);a.B(4,8,1,5,steel);
                }
                if(native){a.B(6,10,4,4,line);a.B(7,11,2,2,sand);a.B(6,13,4,1,blue);}
            }else if(kind==RigKind.Ram){
                a.B(1,3,19,4,line);a.B(2,4,17,2,board);
                for(int x=3;x<=15;x+=12){
                    a.B(x,4,2,9,timber);a.B(x,6,1,7,straw);
                    a.B(x-1,0,5,5,line);a.B(x,1,3,3,clay);a.B(x+1,move?1:2,1,1,ice);
                }
                a.B(1,11,19,2,line);a.B(3,13,15,2,timber);a.B(5,15,11,1,straw);
                for(int x=2;x<19;x+=3)a.B(x,12,2,2,damaged?clay:steel);
                a.B(7,8,1,4,steel);a.B(13,8,1,4,steel);
                int ram=move?3:1;a.B(ram,6,19,3,line);a.B(ram+1,7,17,1,board);
                a.B(ram+17,6,4,4,steel);a.B(ram+19,7,2,3,ice);
                if(native){a.B(8,14,4,4,line);a.B(9,15,2,2,sand);a.B(8,17,5,1,blue);}
            }else if(kind==RigKind.Rider){
                // Four hooves, articulated gait, saddle, small rider and lance.
                for(int i=0;i<4;i++){
                    int x=5+(i/2)*9+(i%2)*2;
                    int step=move?(i%2==0?-1:1):0;
                    a.B(x,3,2,4,i%2==0?timber:clay);
                    a.B(x+step,1,2,3,i%2==0?timber:board);a.B(x+step,0,2,1,line);
                }
                a.B(3,5,15,5,line);a.B(4,6,13,4,timber);a.B(5,7,11,3,board);
                a.B(2,7,3,3,deep);a.B(1,4,2,4,timber);a.B(0,3,2,2,deep);
                a.B(15,8,4,5,timber);a.B(16,8,3,4,board);a.B(17,11,5,3,line);
                a.B(17,12,4,1,straw);a.B(17,14,1,1,timber);a.B(20,10,2,2,board);
                a.B(8,6,5,5,tile);a.B(8,7,5,1,straw);
                if(native){
                a.B(9,9,4,7,line);a.B(10,10,3,3,steel);a.B(11,13,2,2,sand);
                a.B(9,15,5,1,ice);a.B(10,16,3,1,stone);
                a.B(11,11,5,1,timber);a.B(14,11,1,6,stone);a.B(15,15,4,2,damaged?tile:blue);
                }
            }else{
                bool gun=kind==RigKind.Gun,car=kind==RigKind.Car;
                if(!car){
                    a.B(2,1,18,4,line);a.B(3,0,16,1,deep);
                    for(int x=3+(move?1:0);x<18;x+=3)a.B(x,0,2,1,rock);
                }
                for(int x=3;x<=17;x+=car?7:3){
                    a.B(x,0,car?4:3,4,line);a.B(x+1,1,car?2:1,2,steel);
                    a.B(x+1,move?1:2,1,1,ice);
                }
                a.B(1,4,20,4,line);a.B(2,5,18,3,shade);a.B(2,6,17,2,olive);
                a.B(3,7,15,1,khaki);a.B(2,4,4,1,tile);a.B(18,5,2,1,window);
                a.B(4,5,3,1,deep);a.B(9,5,2,1,sand);
                if(car){
                    a.B(4,8,12,3,line);a.B(5,8,10,2,olive);
                    a.B(6,9,3,1,deep);a.B(11,9,4,1,blue);a.B(13,9,2,1,glow);
                    a.B(7,11,5,2,steel);a.B(10,12,7,1,deep);a.B(5,11,1,4,line);
                }else{
                    a.B(5,8,11,4,line);a.B(6,8,9,3,olive);
                    a.B(7,11,7,1,khaki);a.B(8,12,4,1,shade);
                    a.B(7,9,3,1,stone);a.B(8,8,1,3,stone);
                    a.B(5,11,1,5,steel);a.B(5,15,1,1,window);
                    if(gun){
                        a.B(11,9,4,4,steel);
                        for(int i=0;i<10;i++){a.B(13+i,10+i/2,2,2,deep);a.B(13+i,11+i/2,1,1,ice);}
                        a.B(21,14,3,3,steel);a.B(23,15,1,1,line);
                    }else{
                        a.B(14,9,10,2,deep);a.B(15,10,8,1,steel);a.B(21,10,2,1,ice);
                    }
                }
            }
            if(damaged){a.B(7,6,3,2,deep);a.B(8,7,1,2,clay);a.B(6,10,2,2,rock);a.B(5,13,3,2,steel,185);}
            // ActorManager applies the native body's ~0.1 transform. Parked
            // equipment is in tile units and must not receive that scale twice.
            float density=kind==RigKind.Rider?12:kind==RigKind.Car?11:10;
            return a.Make("Tides/Motor/"+kind,2,native?density*.1f:density);
        }
        public static Sprite Engine(int kind)
        {
            var a=new TownArt(20,16);bool metal=kind>=3;
            a.B(1,0,17,2,deep,130);
            a.B(2,2,15,4,line);a.B(3,3,13,2,metal?steel:board);
            for(int i=3;i<=13;i+=5){
                a.B(i,1,4,4,deep);a.B(i+1,2,2,2,metal?ice:timber);a.B(i+1,3,1,1,rim);
            }
            if(kind==0){
                a.B(4,5,2,5,timber);a.B(12,5,2,5,timber);
                a.B(1,6,18,3,line);a.B(2,7,15,1,board);a.B(17,7,3,2,ice);
                for(int j=0;j<4;j++){a.B(1+j,9+j,16-j*2,1,tile);a.B(2+j,10+j,14-j*2,1,clay);}
            }else if(kind==1){
                for(int i=0;i<7;i++){a.B(5+i/2,5+i,2,1,timber);a.B(13-i/2,5+i,2,1,board);}
                for(int i=0;i<10;i++)a.B(14-i,5+i,3,1,i%2==0?timber:board);
                a.B(3,12,4,4,rock);a.B(4,14,2,1,ice);a.B(9,9,2,2,rim);
            }else{
                a.B(3,5,10,4,line);a.B(4,6,8,2,metal?steel:rock);
                a.B(5,8,6,1,ice);a.B(9,7,10,3,deep);a.B(9,9,10,1,metal?ice:stone);
                a.B(17,7,2,3,steel);a.B(6,6,2,1,window);
                if(metal){a.B(3,9,2,3,steel);a.B(3,11,2,1,ice);a.B(2,1,15,1,steel);}
                if(kind==4){a.B(9,8,11,1,glow);a.B(13,10,6,1,blue);a.B(4,6,3,1,glow);}
            }
            return a.Make("Tides/Engine/"+kind,3);
        }
        public static Sprite Shop(int n)
        {
            var a=new TownArt(16,22);a.Workshop(n);return a.Make("Tides/Workshop/"+n,2);
        }
        void Workshop(int n)
        {
            B(0,0,16,3,line,108);B(1,1,14,2,rock);B(1,2,14,1,stone);
            if(n==0)
            {
                for(int i=1;i<=14;i+=6){B(i,2,2,8,timber);B(i,3,1,7,board);}
                B(0,7,16,2,timber);B(0,8,16,1,straw);B(5,2,6,3,board);B(5,3,6,1,timber);return;
            }
            bool mill=n>=7;
            int light=n<9?window:glow;
            if(n>=3&&n<9)
            {
                int top=n>=7?20:16;
                B(10,9,4,top-9,deep);B(11,10,2,top-10,mill?rock:clay);
                B(9,top-2,6,2,line);B(10,top-1,4,1,stone);
                if(n>=7){B(4,11,3,7,deep);B(5,11,1,7,stone);B(3,16,5,2,steel);}
            }
            if(n>=9)
                for(int i=0;i<3;i++){
                    int top=i==1&&n==10?21:17;
                    B(1+i*5,6,4,top-6,steel);B(2+i*5,7,2,top-7,ice);B(2+i*5,10,1,top-10,glow);
                    B(1+i*5,top-1,4,1,glow);
                }
            B(1,2,14,8,deep);B(2,3,12,6,mill?steel:n<3?board:rim);
            B(2,3,1,6,timber);B(13,3,1,6,timber);
            B(6,2,4,6,line);B(7,2,2,4,n==3||n==4?clay:timber);
            for(int i=3;i<=11;i+=8){B(i,4,2,3,deep);B(i,5,2,2,light);}
            B(0,8,16,2,deep);
            int roof=n<=2?straw:n<5?clay:n<7?blue:n==7?tile:steel;
            for(int j=0;j<(mill?2:5);j++){
                B(j,9+j,16-2*j,1,mill?steel:n<3?timber:tile);
                B(j+1,9+j,13-2*j,1,roof);
                if(j%2==0)B(3+j,9+j,2,1,n<3?window:n<5?board:ice);
            }
            B(mill?0:4,mill?11:14,mill?16:8,1,n>=9?glow:rim);
            // A recessed return wall, stepped verge and slatted skylight.
            B(12,3,3,5,mill?0x495162:0x966043);
            B(12,4,1,3,deep);B(12,5,1,1,light);B(14,3,1,5,line);
            if(!mill){
                for(int i=0;i<4;i++){B(11-i,9+i,3,1,n<3?timber:tile);B(i+1,9+i,2,1,n<3?straw:0xf69c5a);}
                B(6,10,3,3,deep);B(7,11,1,1,light);
            }else{
                B(2,10,6,2,deep);B(3,11,2,1,ice);B(6,11,1,1,ice);
                B(1,4,2,3,rock);B(0,6,3,1,ice);
            }
            B(1,7,14,1,mill?deep:timber);B(7,6,2,1,light);
            B(5,2,1,5,mill?ice:board);B(10,2,1,5,mill?steel:timber);
            B(6,1,4,1,rock);B(6,2,4,1,stone);B(8,4,1,1,straw);
            if(n==2||n==4||n==6){B(1,10,1,7,line);B(2,15,4,2,n==6?blue:clay);B(2,16,3,1,straw);}
            if(n>=7){B(1,9,14,1,deep);for(int i=2;i<15;i+=3)B(i,9,2,1,light);}
            if(n==4||n==6||n==8){B(11,1,5,3,deep);B(12,2,3,2,board);B(11,4,5,1,stone);}
            if(n==1||n==5){B(0,1,4,2,timber);B(0,3,4,1,straw);}
            if(n==10){B(4,14,8,2,blue);B(5,15,6,1,glow);}
        }
        // Small outlined map glyphs. Cached by damage, independent of the UI font.
        static readonly string[] digits={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717"};
        public static Sprite HullLoss(int loss)
        {
            var value="-"+loss+"%";
            var text=new TownArt(value.Length*4+1,7);
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<value.Length;i++){
                char c=value[i];
                string rows=c=='-'?"00700":c=='%'?"51245":digits[c-'0'];
                for(int r=0;r<5;r++)for(int j=0;j<3;j++)
                    if(((rows[r]-'0')&(4>>j))!=0){
                        int x=1+4*i+j,y=5-r;
                        if(pass==0)text.B(x-1,y-1,3,3,line);
                        else text.B(x,y,1,1,r<2?0xfff5c7:0xff984f);
                    }
            }
            return text.Make("Tides/Loss/"+loss,3.5f,10);
        }
        public static Sprite Marker(int kind)
        {
            if(kind==14||kind==15)
            {
                // Pale shaft, dark outline and swept fletching on both water and sails.
                bool bolt=kind==15;
                var arrow=new TownArt(18,7);
                arrow.B(1,2,16,3,line);
                for(int j=0;j<3;j++){
                    arrow.B(12+j, j, 3,7-2*j,line);
                    arrow.B(13+j,1+j,2,5-2*j,0xffffff);
                }
                arrow.B(2,3,11,1,bolt?straw:rim);arrow.B(15,3,2,1,0xffffff);
                arrow.B(1,1,3,1,line);arrow.B(1,5,3,1,line);
                arrow.B(1,2,3,3,bolt?0xe46a36:0xffc542);arrow.B(4,3,2,1,straw);
                return arrow.Make("Tides/Arrow/"+kind,3.5f,18);
            }
            if(kind==8)
            {
                var tower=new TownArt(8,20);tower.Defence(2,0,false,false);
                tower.B(0,9,8,4,line);tower.B(1,10,6,3,steel);tower.B(2,12,4,2,ice);
                tower.B(3,12,2,6,line);tower.B(3,13,1,4,rock);tower.B(3,17,2,1,straw);
                tower.B(1,9,6,1,clay);return tower.Make("Tides/Battery",3);
            }
            if(kind==11||kind==12)
            {
                var rig=new TownArt(16,12);
                rig.B(1,3,12,3,line);rig.B(2,4,10,1,board);
                if(kind==11){
                    rig.B(2,5,2,4,timber);rig.B(9,5,2,4,timber);
                    rig.B(1,8,11,2,tile);rig.B(2,10,9,1,straw);
                    rig.B(3,6,13,2,line);rig.B(4,7,10,1,board);rig.B(13,6,2,2,ice);
                }else{
                    for(int x=4;x<15;x++){int y=5+(x-4)/4;
                        rig.B(x,y,1,4,line);rig.B(x,y+2,1,1,steel);rig.B(x,y+3,1,1,ice);}
                    rig.B(13,7,2,4,line);rig.B(13,10,2,1,straw);
                }
                for(int x=2;x<=9;x+=7){rig.B(x,1,4,4,line);rig.B(x+1,2,2,2,rock);rig.B(x+1,3,1,1,rim);}
                return rig.Make("Tides/Siege/"+kind,2);
            }
            var a=new TownArt(9,9);
            if(kind==13){
                a.B(3,6,3,3,line);a.B(3,0,3,7,line);a.B(1,1,7,2,line);
                a.B(4,1,1,7,rim);a.B(2,5,5,1,rim);a.B(2,2,5,1,ice);
                a.B(1,3,2,1,rim);a.B(6,3,2,1,rim);return a.Make("Tides/Beach",4,6);
            }
            if(kind==0){a.B(0,0,9,9,0xffffff);return a.Make("Tides/FX",4.5f,9);}
            if(kind==9)
            {
                a.B(0,0,2,9,line);a.B(1,1,1,8,ice);
                for(int i=0;i<7;i++)a.B(i+2,3+i/3,1,6-2*(i/3),0xffffff);
                return a.Make("Tides/Pennant",4.5f,9);
            }
            if(kind==10)
            {
                for(int i=0;i<9;i++){a.B(i,i,1,1,i<3?straw:0xffffff);a.B(8-i,i,1,1,i<3?straw:ice);}
                a.B(1,2,3,1,clay);a.B(5,2,3,1,clay);
                return a.Make("Tides/Clash",4.5f,9);
            }
            if(kind==5) 
            {
                a.B(0,2,3,5,steel);a.B(1,3,8,3,line);a.B(3,0,2,9,steel);a.B(5,1,1,7,steel);
                a.B(4,1,1,7,ice);a.B(1,4,7,1,0xffffff);a.B(5,4,2,1,glow);a.B(0,4,1,1,clay);
                return a.Make("Tides/Squadron",4.5f,9);
            }
            if(kind==6||kind==7)
            {
                a.B(0,2,2,5,steel);a.B(1,3,7,3,kind==6?steel:blue);a.B(1,4,7,1,kind==6?0xffffff:ice);
                a.B(8,4,1,1,kind==6?clay:glow);return a.Make("Tides/Ordnance",4.5f,9);
            }
            a.B(1,0,7,9,line,210);a.B(0,1,9,7,line,210);
            if(kind==1){a.B(4,1,1,6,board);a.B(2,5,5,2,rim);}
            if(kind==2){a.B(4,4,1,4,straw);a.B(4,2,1,1,straw);}
            if(kind==4){a.B(3,1,1,7,board);a.B(4,5,2,2,rim);a.B(6,4,2,4,ice);}
            if(kind==3){a.B(2,3,5,3,glow);a.B(3,2,3,5,glow);}
            return a.Make("Tides/Mark/"+kind,4.5f,9);
        }
    }
}
