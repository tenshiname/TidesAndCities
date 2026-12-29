using System;
namespace Tides.Naval
{
    // Hand placed in the unit grid, not a reduction of the shipyard illustration.
    // Coordinates start at the upper left; the waterline is a pixel boundary.
    public sealed partial class MapShip
    {
        public const int W=24,H=18,Water=16;
        public const float PPU=1f;
        public readonly int[] Pixels=new int[W*H],GunX=new int[4],GunY=new int[4];
        public int Mounts,Top=Water;
        public float Density {get{return PPU/(job==Duty.Carrier?1.15f:job==Duty.Line&&era>=7?1.1f:
            job==Duty.Scout?.81f:era==3?.82f:era==4?.85f:job==Duty.Sub||job==Duty.Raider?.91f:1f);}}
        readonly Blueprint b;
        readonly int era,flag,left,right,deck;
        readonly Duty job;
        const int keel=0x262634,deep=0x404356,steel=0x687688,day=0xabbcce,
            white=0xfff3d3,canvas=0xcfb085,shine=0xd9eff0,glow=0x67f6ee,
            shadow=0x4a2c2f,wood=0x864638,oak=0xc48146,honey=0xffcf68,
            brick=0xbb4e38,coal=0x473c48,graphite=0x5f5a64;
        public MapShip(Blueprint plan)
        {
            b=plan;era=b.Hull.Era;job=b.Hull.Duty;
            flag=ShipArt.NationColor(b.Nation);
            int length=Length();
            left=(W-length)/2;right=left+length-1;
            deck=Water-(era<3?2:era<5?3:job==Duty.Sub?3:job==Duty.Line||job==Duty.Carrier?5:4);
            if(era<=6)Timber();
            else if(job==Duty.Sub)Diver();
            else Iron();
            if(b.Plate>0)
            {
                int span=Math.Min(length-5,1+b.Plate*2);
                Row((W-span)/2,Water-1,span,era<7?wood:era<9?graphite:steel);
            }
            Finish();
        }
        // Keep the native unit grid: a shaded lee side and isolated rim lights, never a scaled-down illustration.
        void Finish()
        {
            int l=left,r=right,y=deck;
            if(era>=5&&era<=6)
            {
                // Ratlines, raised stern rail and bow lantern.
                int mast=job==Duty.Line?9:job==Duty.Scout?10:11;
                for(int j=1;j<4;j++){
                    int x=mast-2-j;
                    if(Pixels[(y-j)*W+x]==0)Dot(x,y-j,shadow);
                }
                Dot(l+1,y-1,honey);Dot(r,y-2,white);
                for(int i=0;i<Mounts;i++){
                    int x=GunX[i];Dot(x,y,shadow);Dot(x+1,y-1,honey);Dot(x,y-1,oak);
                    GunY[i]=y-1;Dot(x,y+1,flag);
                }
            }
            else if(era>=7&&job!=Duty.Sub)
            {
                if(job==Duty.Carrier){
                    Row(l+2,y+1,3,flag);
                    for(int x=l+5;x<r-3;x+=3)Dot(x,y+2,era==10?glow:day);
                    Dot(r,y-1,white);Dot(l,y-1,brick);
                }
                if(job==Duty.Line||job==Duty.Escort){
                    int p=job==Duty.Line?13:12;
                    Dot(p+1,y-5,day);Dot(p+2,y-5,era>7?glow:honey);
                    if(era>=8){Dot(p+1,y-6,steel);Row(p+1,y-7,2,day);}
                }
                if(era==10){Dot(r-1,y+1,glow);Dot(l,y+1,glow);}
            }
            // One pixel of cool shadow along the lower-left silhouette. Never fill the gaps between masts.
            int[] src=(int[])Pixels.Clone();
            for(int j=1;j<Water;j++)for(int x=1;x<W-1;x++)
            {
                int i=j*W+x;
                if(src[i]!=0)continue;
                if(src[i+1]!=0&&(j>=y||src[i+1-W]!=0)&&src[i-1]==0)
                    Dot(x,j,era<7?0x362638:0x212c40);
                else if(src[i-W]!=0&&j>=y+1&&x>l&&x<r-1)Dot(x,j,keel);
            }
        }
        int Length()
        {
            if(era<=4)return 4+2*era;
            if(era==5)return job==Duty.Scout?10:14;
            if(era==6)return job==Duty.Line?18:job==Duty.Raider?12:job==Duty.Escort?14:16;
            switch(job)
            {
                case Duty.Carrier:return 18+2*(era-8);
                case Duty.Line:return era==7?16:era==10?22:20;
                case Duty.Raider:return era==7?16:era==9?18:10;
                case Duty.Escort:return 14+(era-8);
                case Duty.Scout:return era==7?12:10;
                case Duty.Sub:return era==8?12:16;
                case Duty.Support:return era==7?14:18;
                default:return 16;
            }
        }
        void Dot(int x,int y,int color)
        {
            Pixels[y*W+x]=color;
            Top=Math.Min(Top,y);
        }
        void Row(int x,int y,int n,int color){for(int i=0;i<n;i++)Dot(x+i,y,color);}
        void Box(int x,int y,int w,int h,int color){for(int j=0;j<h;j++)Row(x,y+j,w,color);}
        void Port(int x,int y,int color)
        {
            GunX[Mounts]=x;GunY[Mounts++]=y;Dot(x,y,color);
        }
        void Pennant(int x,int y,int baseY)
        {
            Box(x,y,1,baseY-y+1,era<7?wood:steel);
            Row(x-2,y,3,flag);Dot(x-2,y+1,flag);
            Dot(x-1,y+1,flag);Dot(x,y,white);
        }
        void Sail(int x,int y,int w,int h,bool square)
        {
            Box(x,y,1,deck-y,shadow);
            for(int j=0;j<h;j++)
            {
                int span=square?w-(j==0||j==h-1?1:0):1+(w-1)*j/(h-1);
                int start=square?x-w/2+(j==0||j==h-1?1:0):x;
                Row(start,y+j,span,j==h-1?canvas:white);
                if(span>2){Dot(start,y+j,canvas);if(j<h-1)Dot(start+span-1,y+j,0xfffdeb);}
                if(span>=5&&j>1)Dot(start+1,y+j,canvas);
                if(square&&span>=4&&j==1)Row(start+1,y+j,2,flag);
            }
        }
        void Timber()
        {
            int l=left,r=right,y=deck,n=r-l+1;
            Row(l+1,15,n-3,shadow);
            if(era<=2)
            {
                Row(l,14,n,wood);Row(l+1,14,n-2,oak);Dot(r,13,honey);Dot(l,13,wood);
                if(era==2){Sail(11,9,4,5,false);Dot(l,13,wood);}
                return;
            }
            Box(l+1,y+1,n-2,14-y,wood);
            Row(l,y,n,oak);Dot(l,y-1,wood);Dot(r,y-1,honey);
            if(era<=4)
            {
                Pennant(l+3,y-6,y-1);Sail(l+4,y-5,4,5,false);
                for(int x=l+2;x<r-1;x+=2){Dot(x,14,era==3?honey:flag);Dot(x-1,15,oak);}
                if(era==4){Dot(r,14,honey);Dot(r+1,14,honey);}
                return;
            }
            // Full canvas or lateen rig, with the drive module forming a coloured jib.
            int mast=job==Duty.Line?9:job==Duty.Scout?10:11;
            int top=job==Duty.Line?2:job==Duty.Transport?3:4;
            Pennant(mast,top,y-1);
            bool square=job!=Duty.Scout&&job!=Duty.Raider;
            if(square&&era==6){
                Sail(mast,top+2,4,3,true);Sail(mast,top+5,6,y-top-5,true);
            }else Sail(mast,top+2,square?6:5,y-top-2,square);
            if(job==Duty.Line||era==6&&job==Duty.Transport)Sail(mast+5,top+3,4,y-top-3,true);
            if(job==Duty.Raider)Sail(l+2,y-4,3,4,false);
            Row(l+1,y,n-2,honey);Box(l,y-2,2,2,wood);Row(l,y-2,2,flag);
            if(job==Duty.Line||job==Duty.Transport)Row(l+1,y-1,2,wood);
            Dot(r-1,14,0);Dot(r-2,14,shadow);Dot(l+1,14,shadow);
            Row(l+2,14,n-5,wood);Row(r-1,y-1,2,oak);
            Dot(r+1,y-2,honey);Dot(r,y-2,oak);
            for(int i=0;i<b.Drive;i++)Row(r-1,y-1-i,Math.Min(2,b.Drive-i),flag);
            if(b.Guns>0)for(int k=0;k<b.Guns;k++)Port(W/2-b.Guns+2*k,y+1,keel);
            if(b.Stores>0)Row(l+2,y-1,Math.Min(3,b.Stores),oak);
        }
        void Diver()
        {
            int l=left,r=right,y=deck;
            Row(l,y+1,r-l+1,deep);Row(l+1,y,r-l-1,steel);Row(l+2,15,r-l-3,keel);
            Dot(l,y,deep);Dot(r-1,y,day);Row(l+3,y,5,day);
            Box(10,y-2,3,2,deep);Row(10,y-2,3,day);Dot(11,y-3,keel);
            Row(11,y-4,2,steel);Row(10,y-1,2,flag);
            if(era>=9){Row(l+3,14,3,steel);Row(12,y-1,2,glow);Row(l+2,y,3,day);}
            Dot(l+1,y-1,steel);Dot(r-1,14,day);Dot(r-2,14,keel);
            Dot(12,y-4,era>=9?glow:honey);
            for(int i=0;i<b.Drive;i++)Dot(l+i,14,glow);
            for(int i=0;i<b.Guns;i++)Port(13+i,y,shine);
            Row(10,14,Math.Min(4,b.Stores),honey);
        }
        void Iron()
        {
            int l=left,r=right,y=deck,n=r-l+1;
            bool old=era==7,future=era==10;
            int side=old?graphite:future?0x416688:steel;
            int trim=old?oak:future?glow:day;
            int baseColor=old?coal:deep;
            Row(l+2,15,n-5,keel);
            for(int j=y+1;j<=14;j++)
            {
                int inset=j-y;
                Row(l+(inset>=2?1:0),j,n-(inset>=2?1:0)-inset,j==14?baseColor:side);
            }
            Row(l,y,n,trim);Row(r-2,y-1,3,trim);Dot(r,y-1,shine);
            Row(l+1,y+1,Math.Min(3,n/3),flag);
            for(int x=l+4;x<r-2;x+=3)Dot(x,y+1,x%2==0?deep:old?honey:shine);
            Row(r-4,y,3,shine);
            Dot(r-2,y+1,baseColor);
            if(job==Duty.Carrier)
            {
                Box(l,y-1,n,2,steel);Row(l,y-1,n,day);Row(l,y,n,baseColor);
                Row(l+1,y-1,n-2,future?glow:shine);
                for(int stripe=l+6;stripe<r-1;stripe+=3)Dot(stripe,y,old?day:honey);
                Bridge(l+3,y-1,3);
                for(int i=0;i<b.Guns;i++)
                {
                    int x=r-1-(era==8?3:4)*i;
                    Row(x-1,y-2,3,steel);Dot(x-1,y-3,day);Port(x,y-2,future?glow:white);
                    if(era>8)Dot(x,y-3,future?deep:shine);
                }
                for(int i=0;i<b.Drive;i++)Dot(l+1+i,y,brick);
            }
            else if(job==Duty.Transport||job==Duty.Support)
            {
                Bridge(l+3,y,3);
                for(int i=0;i<b.Drive;i++)Dot(l+1+i,y,brick);
                if(job==Duty.Support)
                {
                    Box(r-4,y-5,1,5,coal);Row(r-5,y-5,6,honey);Dot(r,y-4,coal);
                }
                for(int i=0;i<b.Stores;i++)
                {
                    int x=l+7+i%3*2,cy=y-2-i/3*2;
                    Box(x,cy,2,2,i%2==0?brick:wood);Row(x,cy,2,i%2==0?honey:oak);
                }
            }
            else
            {
                bool big=job==Duty.Line;
                int cx=job==Duty.Scout?11:big?13:12;
                if(old&&big){Row(l+3,y-1,n-6,baseColor);Row(l+4,y-2,n-8,side);}
                if(era>=9){Row(cx-3,y-1,7,side);Row(cx-2,y-2,5,trim);}
                Bridge(cx,y,big?4:job==Duty.Scout?2:3);
                Stack(cx-3,y,b.Drive);
                if(job==Duty.Scout){Row(cx-2,y-5,5,future?glow:honey);Dot(cx,y-4,deep);}
                for(int i=0;i<b.Guns;i++)
                {
                    int sign=i%2==0?1:-1;
                    int x=sign==1?r-2-i/2*3:l+2+i/2*3;
                    int cy=y-1-i/2;
                    if(i>=2)Row(x-1,y-1,3,side);
                    Row(x-1,cy,3,baseColor);Dot(x,cy-1,day);Dot(x-sign,cy-1,side);
                    if(era>=9)Port(x+sign,cy-1,glow);
                    else {
                        Dot(x+sign,cy-1,baseColor);
                        Port(x+sign*2,cy-1,old?coal:keel);
                    }
                }
            }
            if(b.Stores>0&&job!=Duty.Transport&&job!=Duty.Support)Row(10,y+1,Math.Min(b.Stores,4),honey);
            if(job==Duty.Line||job==Duty.Carrier)
            {
                Row(l+1,y+2,n-4,baseColor);
                for(int x=l+3;x<r-3;x+=4)Dot(x,y+2,old?honey:steel);
            }
            if(b.Plate>=2)
            {
                Row(l+2,14,n-5,old?steel:era>=9?0x328183:brick);
                for(int x=l+3;x<r-2;x+=5)Dot(x,14,old?day:era>=9?glow:oak);
            }
        }
        void Bridge(int x,int y,int height)
        {
            Box(x-1,y-height,3,height,era==7?graphite:steel);
            Row(x-1,y-height,4,era<9?shine:day);
            Row(x,y-height+1,2,era>=9?glow:keel);
            Dot(x-1,y-height+1,day);
            if(height>=3){Row(x-2,y-1,5,era==7?graphite:steel);Dot(x-1,y-1,day);}
            Pennant(x,y-height-3,y-height-1);
        }
        void Stack(int x,int y,int count)
        {
            for(int i=0;i<count;i++)
            {
                int u=x-i*2,top=y-(era==7?4:era>=9?2:3);
                if(u<left)u=left;
                Box(u,top,1,y-top,coal);Dot(u,top,era>=9?glow:brick);
                if(era<9)Dot(u,top+1,era==7?oak:day);
            }
        }
    }
}
