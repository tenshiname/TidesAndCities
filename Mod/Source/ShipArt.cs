using System;
namespace Tides.Naval
{
    // Pure pixel compositor. Top-left origin, zero = transparent. No game textures required.
    public sealed class ShipArt
    {
        public const int W=160,H=72,Water=62;
        public readonly int[] Pixels=new int[W*H];
        public readonly int Length;
        // Shipyard hardpoints; MapShip supplies its own in-world emitters.
        public readonly int[] GunX=new int[4],GunY=new int[4];
        public int Mounts;
        void Mount(int x,int y){GunX[Mounts]=x;GunY[Mounts++]=y;}
        readonly Blueprint p;
        readonly int era,l,r,deck,flag,accent;
        readonly Duty job;
        const int ink=0x191927,dark=0x262634,shade=0x404356,steel=0x687688,
            face=0xabbcce,ice=0xd9eff0,light=0xffedbb,gold=0xffcf68,red=0xc95443,
            wood=0x864638,oak=0xc48146,teak=0xeaaf61,white=0xfff3d3,cloth=0xcfb085,cyan=0x67f6ee;
        public static readonly int[] Flags={0xeb6263,0x3cbcc1,0xf0ab46,0xa996ff,0x67bd7c,0x4599de,0xe485be,0xc5dc62};
        public static int NationColor(long id){return Flags[(int)((ulong)id%8)];}
        public ShipArt(Blueprint plan)
        {
            p=plan;job=p.Hull.Duty;era=p.Hull.Era;
            flag=NationColor(p.Nation);accent=era>=10?cyan:flag;
            int width=era<=4?26+era*12:Math.Min(144,54+p.Hull.Hp/2+p.Hull.Slots*2);
            if(era>=5)width=Math.Max(86,width);
            if(era==6)width=job==Duty.Line?126:job==Duty.Escort?106:job==Duty.Transport?97:89;
            if(era>=7&&! (job==Duty.Sub||job==Duty.Carrier))width=Math.Max(width,68+Math.Min(6,p.Hull.Slots)*7);
            if(job==Duty.Sub)width=era==8?96:116;
            if(job==Duty.Carrier)width=126+(era-8)*9;
            Length=width;l=80-width/2;r=80+width/2;
            deck=Water-(era<5?3+era:era<=6?11:job==Duty.Sub?8:job==Duty.Carrier?15:8+width/20);
            if(era<=6)Sail();
            else if(job==Duty.Sub)Submarine();
            else SteelHull();
            Fittings();
            Armour();
            Outline();
        }
        void Dot(int x,int y,int c){if((uint)x<W&&(uint)y<H)Pixels[y*W+x]=c;}
        void Box(int x,int y,int w,int h,int c)
        {
            int right=Math.Min(W,x+w),bottom=Math.Min(H,y+h);
            for(int j=Math.Max(0,y);j<bottom;j++)for(int i=Math.Max(0,x);i<right;i++)Pixels[j*W+i]=c;
        }
        void Line(int x,int y,int u,int v,int c)
        {
            int dx=Math.Abs(u-x),dy=Math.Abs(v-y),n=Math.Max(1,Math.Max(dx,dy));
            for(int i=0;i<=n;i++)Dot(x+(u-x)*i/n,y+(v-y)*i/n,c);
        }
        void Poly(int c,params int[] xy)
        {
            int low=H,high=0;
            for(int i=1;i<xy.Length;i+=2){low=Math.Min(low,xy[i]);high=Math.Max(high,xy[i]);}
            for(int y=low;y<=high;y++)
            {
                int a=W,b=-1;
                for(int i=0;i<xy.Length;i+=2)
                {
                    int j=(i+2)%xy.Length;
                    int x=xy[i],u=xy[j],t=xy[i+1],v=xy[j+1];
                    if(y<Math.Min(t,v)||y>Math.Max(t,v))continue;
                    if(t==v){a=Math.Min(a,Math.Min(x,u));b=Math.Max(b,Math.Max(x,u));continue;}
                    int hit=x+(u-x)*(y-t)/(v-t);a=Math.Min(a,hit);b=Math.Max(b,hit);
                }
                if(a<=b)Box(a,y,b-a+1,1,c);
            }
        }
        void Outline()
        {
            var source=(int[])Pixels.Clone();
            for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++)
            {
                int k=x+y*W;
                if(source[k]==0&&(source[k-1]|source[k+1]|source[k-W]|source[k+W])!=0)Pixels[k]=ink;
            }
        }
        void Pennant(int x,int y)
        {
            Line(x,y-1,x,y+8,ink);Dot(x,y-1,gold);
            for(int i=0;i<11;i++)
            {
                int t=y+(i>5?1:0),h=i>7?4:5;
                Box(x-i-1,t,1,h,flag);Dot(x-i-1,t,ice);
                if(i==3||i==4)Box(x-i-1,t+1,1,3,white);
            }
        }
        void Fittings()
        {
            int y=deck;
            if(era<=4)return;
            if(job==Duty.Sub){
                for(int x=r-26;x<r-10;x+=4){
                    Box(x,y+1,3,2,dark);Box(x,y+1,2,1,steel);
                }
                Box(70,y-8,1,6,face);
                for(int j=0;j<3;j++)Box(71,y-8+j*2,2,1,shade);
                return;
            }
            // A chain from the hawse down to the flukes. The early ships carry
            // bronze fittings and lanterns, later vessels use steel and signal lamps.
            int metal=era<=6?gold:ice,x0=r-12;
            for(int i=0;i<5;i++){
                Dot(x0-i/2,y+i,dark);Dot(x0+1-i/2,y+i,metal);
            }
            Line(x0-4,y+3,x0-2,y+5,dark);Line(x0-2,y+5,x0+1,y+3,dark);
            Dot(x0-3,y+3,metal);Dot(x0,y+3,metal);
            if(era<=6){
                for(int j=0;j<2;j++){
                    int a=l+2+j*10;
                    Box(a,y-10,3,4,dark);Box(a+1,y-9,1,2,light);Dot(a+1,y-11,teak);
                }
                for(int x=l+8;x<r-16;x+=8){
                    Dot(x,y+2,wood);Dot(x+1,y+2,gold);
                    Line(x,y+5,x+1,y+7,dark);
                }
                return;
            }
            if(job==Duty.Carrier){
                Box(l+6,y-3,Length-14,1,steel);
                for(int x=l+7;x<r-9;x+=7)Line(x,y-3,x+2,y-1,face);
            }
            int a0=l+12;
            Box(a0,y+1,12,4,dark);Box(a0+1,y+2,10,2,red);
            for(int i=0;i<2;i++)Box(a0+3+i*5,y+2,1,2,white);
            Box(a0+2,y+5,8,1,face);
            for(int x=r-32;x<r-20;x+=3)Dot(x,Water-4,face);
        }
        void Armour()
        {
            int y=Water-4;
            for(int i=0;i<p.Plate;i++)
            {
                int x=80+(i*2-p.Plate+1)*8;
                Box(x-7,y-1,15,5,ink);Box(x-6,y,13,3,steel);Box(x-6,y,13,1,ice);
                Dot(x-5,y+1,white);Dot(x+5,y+1,white);Box(x-1,y,2,3,face);
                Box(x-3,y+2,7,1,shade);
            }
        }
        void Crate(int x,int y,int i)
        {
            int c=i%3==0?gold:i%3==1?flag:0x79c1a0;
            Box(x-1,y-1,7,6,ink);Box(x,y,5,4,c);Box(x,y,5,1,light);
            Box(x+2,y,1,4,wood);Dot(x+4,y+3,shade);
        }
        void SailCloth(int x,int y,int w,int h,bool stripe)
        {
            for(int j=0;j<h;j++)
            {
                int curve=4*j*(h-j)*3/(h*h),a=x-w/2+curve,b=a+w-j/5;
                Box(a,y+j,b-a,1,cloth);Box(a+2,y+j,b-a-5,1,white);
                if(j==h-1)Box(a,y+j,b-a,1,teak);
                if(stripe||j==h-3)Box(stripe?x+curve-1:a+1,y+j,stripe?3:b-a-2,1,flag);
                Dot(b-3,y+j,teak);
            }
            Box(x-w/2-2,y-1,w+4,1,wood);
            for(int u=x-w/2+5;u<x+w/2-2;u+=6)Line(u,y,u+1,y+h-2,cloth);
        }
        void Sail()
        {
            int y=deck;
            if(era>=3)
            {
                int masts=era<5?1:job==Duty.Line?3:2;
                for(int i=0;i<masts;i++)
                {
                    int x=80+(i*2-masts+1)*(masts==3?16:17),top=era<5?23:8+Math.Abs(i-(masts-1)/2)*5;
                    Line(x,top+3,l+2,y-3,shade);Line(x,top+4,r,y-2,shade);
                    Box(x-1,top,2,y-top,wood);Box(x,top,1,y-top,teak);
                    if(era==5&&job==Duty.Scout)
                    {
                        Poly(white,x+2,top+4,x+24,y-6,x+2,y-3);
                        Line(x+3,top+5,x+23,y-6,teak);Line(x+3,y-6,x+19,y-8,flag);
                    }
                    else
                    {
                        int w=era<5?23:masts==3?21:25;
                        if(era>=5)SailCloth(x,top+7,w-6,10,false);
                        SailCloth(x,era>=5?top+20:top+6,w,era>=5?Math.Max(8,y-top-25):16,i==0);
                    }
                    if(i==0)Pennant(x,top);
                }
                if(era>=5&&p.Drive==0)Poly(cloth,r-14,y-3,r-14,y-19,r+3,y-6);
            }
            Poly(wood,l,y-3,l+8,y,r-8,y,r,y-4,r-6,Water-1,l+8,Water-1);
            for(int j=y+1;j<Water;j+=3)Box(l+7,j,Length-15,1,j==y+1?teak:oak);
            Box(l+7,y-1,Length-13,2,teak);Box(l+10,Water-1,Length-19,1,dark);
            Line(l,y-4,l+8,y-1,teak);Line(r-9,y,r+1,y-5,teak);
            if(era<=4)
            {
                if(era<=2){Pennant(l+9,y-8);Box(l+13,y-4,3,3,oak);Dot(l+14,y-5,light);}
                for(int i=l+12;i<r-9;i+=7)
                {
                    Line(i,y,i-5,Water+1,ink);Line(i+1,y,i-4,Water+1,teak);
                    if(era==4){Box(i-2,y-2,5,4,flag);Dot(i,y,gold);}
                }
                if(era==4)Poly(gold,r-7,y+4,r+9,y+4,r-6,y+7);
                for(int i=0;i<p.Drive;i++)Line(l+5+i*5,y,l+i*5,Water+2,accent);
                for(int i=0;i<p.Stores;i++)Crate(63+i*7,y-5,i);
                for(int i=0;i<p.Guns;i++)
                {
                    int u=r-14-i*7;
                    Mount(u,y-6);Box(u-2,y-4,4,4,wood);Line(u-1,y-3,u+4,y-7,steel);Dot(u+4,y-7,ice);
                }
                return;
            }
            Box(l+1,y-7,13,8,wood);Box(l,y-7,15,1,teak);
            for(int i=0;i<3;i++)Box(l+3+i*4,y-5,2,2,light);
            Box(l+8,y+3,Length-17,2,flag);
            Line(r-10,y,r+6,y-9,teak);
            for(int i=0;i<p.Guns;i++)
            {
                int x=80+(2*i-p.Guns+1)*7;
                Mount(x,y-4);
                Box(x-3,y-2,7,3,dark);Box(x-1,y-5,3,4,oak);
                Line(x-5,y-3,x+5,y-6,ink);Line(x-4,y-4,x+6,y-7,teak);
                Line(x+1,y-8,x+4,y-5,gold);Line(x+4,y-5,x+2,y-2,gold);
                Dot(x,y-4,steel);Dot(x+6,y-7,ice);Dot(x+7,y-7,white);
            }
            if(job==Duty.Escort||job==Duty.Line)
                for(int u=l+11;u<r-12;u+=4)Dot(u,y+6,light);
            if(job==Duty.Raider)Poly(gold,r-6,y+3,r+7,y+3,r-8,y+6);
            if(job==Duty.Transport)Box(l+5,y-9,11,2,flag);
            for(int i=0;i<p.Drive;i++){
                int x=r-15+i*6;
                Poly(flag,x,y-6,x,y-20+i*3,x+5,y-7);
                Line(x,y-19+i*3,x,y-6,white);
            }
            for(int i=0;i<p.Stores;i++)Crate(62+i%6*7,y-6-i/6*6,i);
        }
        void Submarine()
        {
            int y=deck;
            Poly(shade,l+1,y+3,l+12,y,l+24,y-2,r-14,y-2,r-4,y,r,y+4,r-6,y+7,l+12,y+7);
            Box(l+13,y,Length-21,1,steel);Box(l+19,y-2,Length-33,1,face);
            Poly(steel,66,y-2,70,y-12,81,y-12,86,y-2);
            Box(72,y-11,9,2,ink);Box(73,y-10,6,1,cyan);Box(74,y-18,2,6,face);Box(74,y-18,5,2,face);
            if(era>=9){Box(80,y-21,1,11,steel);Box(76,y-21,9,1,cyan);}
            for(int u=l+14;u<r-9;u+=5)Dot(u,y+4,dark);
            Line(r-15,y-2,r-6,y,face);Line(r-6,y,r-2,y+2,face);
            Pennant(70,y-20);Poly(steel,l+6,y+2,l+5,y-6,l+14,y+1);
            for(int i=0;i<p.Guns;i++){Mount(91+6*i,y-4);Box(89+6*i,y-4,5,3,ink);Box(90+6*i,y-4,4,1,gold);}
            for(int i=0;i<p.Drive;i++)Box(l+1,y+i*3,8,2,cyan);
            for(int i=0;i<p.Stores;i++)Box(l+18+i*4,y+1,3,2,gold);
            Box(r-13,y+1,8,2,flag);
        }
        void Bridge(int x,int y,int w,int h)
        {
            Poly(steel,x-w,y,x-w+3,y-h,x+w-3,y-h,x+w,y);
            Box(x-w+3,y-h,w*2-6,h,face);Box(x-w+3,y-h,3,h,steel);
            Box(x-w+1,y-h-3,2*w-2,6,dark);Box(x-w,y-h-3,2*w,1,ice);
            for(int j=2-w;j<w-2;j+=3)Box(x+j,y-h-1,2,2,era>=9?cyan:light);
            for(int j=5-w;j<w-3;j+=4)Box(x+j,y-h+5,2,2,shade);
            Box(x-1,y-h-14,2,12,steel);Box(x-6,y-h-8,12,1,face);
            Line(x-6,y-h-7,x,y-h-4,dark);Line(x+5,y-h-7,x,y-h-4,dark);
            if(h>=10){Box(x-w,y-h+3,w*2,1,ice);Box(x-w+1,y-h+4,w*2-2,1,steel);}
            if(era>=8){Box(x-5,y-h-14,11,3,shade);Box(x-4,y-h-14,9,1,ice);}
            if(era>=9){Line(x+5,y-h-3,x+7,y-h-19,face);Dot(x+7,y-h-19,red);}
            if(era==10){Box(x-4,y-h+4,8,2,cyan);Box(x-2,y-h-18,4,3,cyan);}
            Pennant(x-3,y-h-13);
        }
        void Turret(int x,int y,int sign)
        {
            bool heavy=job==Duty.Line;
            if(era>=9&&!(heavy&&era==10)){
                // Boxed vertical launch cells, not gun barrels.
                Mount(x,y-6);
                Box(x-5,y-5,11,6,dark);Box(x-4,y-6,9,3,face);
                for(int k=-3;k<=3;k+=3){
                    Box(x+k-1,y-6,2,2,ink);Dot(x+k,y-5,cyan);Dot(x+k,y-2,steel);
                }
                return;
            }
            int reach=heavy?13:8;
            Mount(x+reach*sign,y-7);
            Line(x,y-5,x+reach*sign,y-7,ink);Line(x,y-6,x+reach*sign,y-8,ice);
            if(heavy)Line(x,y-4,x+reach*sign,y-5,steel);
            if(heavy&&era==10){
                Line(x,y-6,x+reach*sign,y-8,cyan);
                Line(x,y-7,x+reach*sign,y-9,ice);
                for(int j=5;j<13;j+=3)Box(x+j*sign,y-7,1,3,dark);
            }
            Box(x-6,y-2,13,3,dark);
            Poly(steel,x-5,y-2,x-3,y-7,x+3,y-7,x+5,y-2);
            Box(x-3,y-7,7,1,ice);Box(x-3,y-5,4,2,face);Dot(x+3*sign,y-4,accent);
        }
        void Jet(int x,int y)
        {
            Mount(x,y-3);
            Box(x-5,y-3,11,2,ice);Box(x-1,y-4,4,1,cyan);Line(x-6,y-5,x-4,y-3,flag);
            Line(x-3,y-6,x+1,y-3,face);Line(x-3,y,x+1,y-3,face);Dot(x+6,y-2,white);
        }
        void SteelHull()
        {
            int y=deck;
            bool flight=job==Duty.Carrier,freight=job==Duty.Transport||job==Duty.Support;
            int upper=era==7?shade:era==10?0x38566e:steel;
            Poly(upper,l,y,l+10,y-2,r-18,y-2,r,y-5,r-11,Water-1,l+7,Water-1);
            Poly(shade,l+4,y+5,r-6,y+3,r-11,Water-1,l+7,Water-1);
            Box(l+9,Water-2,Length-20,2,era==10?cyan:red);Box(l+8,Water-3,Length-17,1,ink);
            Box(l+3,y-1,Length-12,1,ice);Line(r-22,y-1,r,y-5,ice);
            Poly(face,r-21,y,r-1,y-4,r-7,y+2,r-14,y+2);
            Line(r-15,y+4,r-4,y+1,dark);Dot(r-6,y-1,dark);
            if(!flight)
            {
                for(int i=0;i<4;i++){Box(l+3+i*3,y-4,1,3,face);Box(r-13+i*3,y-7,1,3,face);}
                Box(l+3,y-4,10,1,steel);Box(r-13,y-7,10,1,steel);
                Box(r-6,y-12,1,5,face);Box(r-10,y-12,4,2,flag);
            }
            for(int x=l+8;x<r-10;x+=5){Box(x,y+2,2,2,dark);Dot(x,y+2,x%3==0?light:face);}
            for(int x=l+11;x<r-12;x+=14){Line(x,y+5,x+2,Water-4,steel);Dot(x+3,y+6,steel);}
            if(era>=9)Line(l+5,y+4,r-17,y+4,era==10?cyan:face);
            Box(r-23,y,10,2,flag);Box(l+7,y+1,3,4,flag);
            if(flight)
            {
                Box(l-1,y-5,Length+1,5,dark);Box(l-1,y-6,Length+2,2,face);
                for(int x=l+3;x<r-4;x+=10)Box(x,y-5,5,1,light);
                Bridge(55,y-7,10,era==8?8:12);
                for(int i=0;i<p.Guns;i++)Jet(75+16*i,y-7);
                for(int i=0;i<3;i++){Box(r-44+i*9,y-1,6,3,ink);Box(r-43+i*9,y,4,1,light);}
            }
            else if(freight)
            {
                Bridge(l+26,y-2,10,11);
                if(job==Duty.Support)
                {
                    Box(90,y-22,2,21,steel);Box(76,y-22,30,2,gold);
                    Line(77,y-21,90,y-14,dark);Line(105,y-21,91,y-14,dark);
                    Box(104,y-20,1,7,steel);
                }
                else{Line(r-22,y-3,r-23,y-18,steel);Line(r-23,y-18,r-11,y-10,steel);}
            }
            else
            {
                if(era==7&&job==Duty.Line)
                {
                    Poly(shade,51,y-2,61,y-12,99,y-12,109,y-2);
                    Box(62,y-12,38,2,steel);
                }
                int rise=era==7&&job==Duty.Line?8:0;
                if(era>=9)Poly(steel,65,y-2,72,y-16,90,y-16,101,y-2);
                if(job==Duty.Line){
                    Box(61,y-8-rise,38,6,steel);Box(60,y-9-rise,40,1,ice);
                    Line(51,y-3-rise,85,y-24-rise,shade);
                    Box(52,y-17-rise,1,15,face);Box(48,y-14-rise,9,1,face);
                    Line(52,y-17-rise,85,y-24-rise,dark);
                }
                Bridge(86,y-2-rise,job==Duty.Line?12:8,job==Duty.Line?17:job==Duty.Scout?8:12);
                if(job==Duty.Scout){Box(78,y-24,16,2,cyan);Box(83,y-27,5,3,ice);}
                if(job==Duty.Raider){Box(61,y-7,13,5,shade);Line(60,y-7,72,y-7,ice);}
                for(int i=0;i<p.Guns;i++)
                {
                    int side=i%2==0?1:-1;
                    int x=side==1?r-16-i/2*15:l+12+i/2*15;
                    if(i>=2)Box(x-7,y-6,14,5,steel);
                    Turret(x,y-2-(i>=2?5:0),side);
                }
            }
            for(int i=0;i<p.Drive;i++)
            {
                int x=flight?24+i*8:freight?l+6+i*6:60+6*i;
                int baseY=y-(flight?6:2)-(era==7&&job==Duty.Line?10:0),h=era==7?18:era>=9?9:13;
                Poly(shade,x,baseY,x-2,baseY-h,x+3,baseY-h,x+5,baseY);
                Box(x-2,baseY-h,6,2,ink);Box(x-1,baseY-h+2,5,3,accent);Line(x+3,baseY-h+1,x+5,baseY-1,face);
            }
            for(int i=0;i<p.Stores;i++)
            {
                if(freight)Crate(l+40+i%5*8,y-7-(i/5)*6,i);
                else if(flight)Crate(l+15+i*8,y+1,i);
                else Crate(80-p.Stores*4+i*8,y+1,i);
            }
        }
    }
}
