using System;

namespace Tides.Naval
{
    public sealed partial class MapShip
    {
        public const int FW=W*2,FH=H*2;

        // Two texels per logical pixel. Keep the waterline, gun anchors and
        // footprint identical to the simulation, even on a mirrored sprite.
        public int[] FinePixels()
        {
            var p=new int[FW*FH];
            void Ink(int x,int y,int c)
            {
                if(x>=0&&x<FW&&y>=0&&y<Water*2)p[y*FW+x]=c;
            }
            void Strip(int x,int y,int width,int c)
            {
                for(int i=0;i<width;i++)Ink(x+i,y,c);
            }
            void Stay(int x,int y,int end,int bottom)
            {
                int n=Math.Max(Math.Abs(end-x),bottom-y);
                for(int i=0;i<n;i++){
                    int u=x+(end-x)*i/n,v=y+(bottom-y)*i/n;
                    if(p[v*FW+u]==0)Ink(u,v,0x583947);
                }
            }
            int l=left*2,r=right*2+1,h=deck*2;
            for(int y=0;y<Water;y++)for(int x=0;x<W;x++)
            {
                int i=y*W+x,c=Pixels[i];if(c==0)continue;
                int u=x*2,v=y*2;
                Strip(u,v,2,c);Strip(u,v+1,2,c);
                bool edge=x==0||Pixels[i-1]==0;
                if(y<deck&&era<7&&(c==white||c==canvas)){
                    if(edge)Ink(u,v+1,canvas);
                    if(x%3==0)Ink(u,v,0xffdfae);
                    if(Pixels[i+W]!=c&&c==white)Strip(u,v+1,2,0xeac999);
                }
                if(y<deck&&era>=7){
                    if(c==steel&&edge)Strip(u,v,1,day);
                    if(c==glow||c==shine)Ink(u+1,v,0xf7ffff);
                    if(c==coal)Ink(u+1,v+1,keel);
                }
                if(y>=deck&&y<Water-1&&x<W-1&&Pixels[i+1]==0&&Pixels[i+W]==0)
                    Ink(u+1,v+1,0);
            }
            if(era<=6){
                if(era>=5){
                    int mast=job==Duty.Line?18:job==Duty.Scout?20:22;
                    int top=job==Duty.Line?4:job==Duty.Transport?6:8;
                    Stay(mast,top+2,l+1,h-3);Stay(mast,top+4,l+6,h);
                    Stay(mast+(job==Duty.Line?10:0),top+5,r+1,h-4);
                    Strip(l+1,h-2,4,honey);
                    for(int x=l+2;x<r-3;x+=4){
                        Ink(x,h+2,shadow);Ink(x+1,h+2,oak);
                        if(era==6)Strip(x,h+3,2,keel);
                    }
                    Strip(r-3,h-1,5,wood);Ink(r+2,h-4,honey);
                }else{
                    for(int x=l+3;x<r-1;x+=4){
                        Ink(x+1,28,shadow);Ink(x,29,honey);Ink(x-1,30,oak);Ink(x-2,31,white);
                    }
                }
                Strip(l+2,h,r-l-4,era<=4?0xf4ac54:0xffe8a4);
                for(int x=l+5;x<r-3;x+=7)Ink(x,31,wood);
            }else if(job==Duty.Sub){
                Strip(l+4,h+1,r-l-8,0x8299b0);
                Strip(22,h-7,2,keel);Ink(25,h-8,shine);
                for(int i=0;i<b.Guns;i++)Strip(r-3-i*3,h+2,2,keel);
                for(int i=0;i<b.Drive;i++)Ink(l+i*2,29,shine);
            }else{
                int rail=era==7?0xfcc277:era==10?glow:shine;
                Strip(l+1,h+1,r-l-2,era==7?coal:0x38435a);
                for(int x=l+8;x<r-5;x+=5){
                    Strip(x,h+2,2,keel);Ink(x,h+3,era==7?honey:day);
                }
                if(b.Plate>0)for(int x=l+6;x<r-5;x+=6){
                    Ink(x,29,keel);Ink(x+1,29,steel);
                }
                if(job==Duty.Carrier){
                    for(int x=l+11;x<r-2;x+=5)Strip(x,h,3,honey);
                    for(int k=0;k<Mounts;k++){
                        int u=GunX[k]*2;
                        Strip(u-3,h-4,7,deep);Strip(u-2,h-5,5,rail);
                        Ink(u-2,h-6,flag);Ink(u,h-6,shine);Ink(u+1,h-4,glow);
                        Strip(u-1,h-3,2,day);
                    }
                }else if(job==Duty.Support||job==Duty.Transport){
                    for(int i=0;i<b.Stores&&l+14+i*4<r-1;i++){
                        int x=l+12+i*4;
                        Strip(x,h-3,4,coal);Strip(x,h-2,3,i%2==0?oak:flag);Ink(x,h-1,honey);
                    }
                }else{
                    for(int k=0;k<Mounts;k++){
                        int dir=k%2==0?1:-1,x=GunX[k]*2+(dir>0?1:0),y=GunY[k]*2;
                        if(era==10&&job==Duty.Line){
                            for(int j=0;j<6;j++){
                                Ink(x-dir*j,y-1,shine);Ink(x-dir*j,y,j%3==0?white:glow);
                                Ink(x-dir*j,y+1,keel);
                            }
                        }else if(era<=8){
                            for(int j=0;j<5;j++){
                                Ink(x-dir*j,y,j==0?keel:day);
                                Ink(x-dir*j,y+1,keel);
                                if(job==Duty.Line)Ink(x-dir*j,y+2,j==0?coal:steel);
                            }
                            Ink(x-dir*4,y-1,rail);
                        }else{
                            for(int j=0;j<4;j++){
                                Ink(x-dir*j,y,j%2==0?glow:keel);
                                Ink(x-dir*j,y+1,deep);
                            }
                        }
                    }
                }
                Strip(r-5,h,5,rail);Ink(r-3,h+1,keel);
                Ink(l+1,h,brick);Ink(r,h-2,shine);
            }
            return p;
        }
    }
}
