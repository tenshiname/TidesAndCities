using UnityEngine;
namespace Tides.Naval
{
    // Original 20-pixel emblems; north is up, coordinates start at the keel.
    internal sealed class AtlasArt
    {
        readonly Color32[] pixels=new Color32[400];
        const int ink=0x241f29,iron=0x56607b,white=0xfff3d3,silver=0xabbcce,gold=0xffd152,
            bronze=0xb56a32,wood=0x7a4436,blue=0x359ccd,sea=0x27547a,aqua=0x67f6ee,red=0xda4340,green=0x8ccc4f;
        void B(int x,int y,int w,int h,int rgb)
        {
            var c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)if(i>=0&&i<20&&j>=0&&j<20)pixels[j*20+i]=c;
        }
        void Gem(int x,int y,int c)
        {B(x-2,y-1,5,3,c);B(x-1,y-2,3,5,c);B(x-1,y,2,1,white);}
        void Flag(){B(9,8,1,9,silver);B(10,13,7,4,red);B(10,16,6,1,gold);B(15,14,2,1,wood);}
        void Paint(int id)
        {
            switch(id)
            {
                case 0: // Crown and sea
                    B(3,7,14,4,bronze);B(4,8,12,3,gold);
                    for(int i=0;i<3;i++){int x=4+i*5;B(x-1,10,3,3,gold);Gem(x,13+i%2*2,gold);}
                    B(9,8,2,2,red);B(3,6,14,1,white);Wave();break;
                case 1: // Tome
                    B(2,4,16,11,wood);B(3,5,14,10,red);B(4,7,12,9,white);
                    B(9,6,2,9,bronze);B(12,3,2,6,gold);
                    for(int i=0;i<3;i++){B(5,9+2*i,3,1,bronze);B(12,9+2*i,3,1,bronze);}break;
                case 2: // Sacred tree
                    B(9,4,2,9,bronze);B(6,3,8,2,wood);B(7,7,6,2,bronze);
                    Gem(5,10,green);Gem(14,10,green);Gem(9,15,gold);Gem(10,10,green);break;
                case 3: // Smithy
                    B(5,3,10,2,silver);B(7,5,6,3,iron);B(3,7,14,3,iron);B(2,9,16,2,silver);
                    for(int j=0;j<7;j++)B(8+j,11+j/2,3,2,bronze);
                    B(5,12,5,5,silver);B(4,15,6,2,white);B(6,12,4,1,iron);B(14,12,1,1,gold);break;
                case 4: // Bastion
                    Flag();B(3,3,14,7,iron);B(4,4,11,5,silver);
                    for(int i=0;i<3;i++){B(3+5*i,9,4,3,silver);B(3+5*i,11,4,1,white);}
                    B(8,3,4,5,ink);B(9,3,2,4,bronze);break;
                case 5: // Naval drawings
                    B(3,3,14,14,sea);B(4,4,12,12,blue);B(3,15,14,2,white);B(3,3,14,2,gold);
                    B(6,7,8,1,aqua);B(9,8,1,6,white);for(int i=0;i<4;i++)B(10,9+i,4-i,1,white);break;
                case 6: // Flagship
                    Flag();B(2,7,16,2,iron);B(4,5,12,3,silver);B(6,8,7,3,white);
                    B(13,9,5,1,gold);B(3,8,2,4,iron);Wave();break;
                case 7: // Spyglass
                    for(int i=0;i<12;i++)B(3+i,4+i*2/3,2,3+i/4,i<6?bronze:gold);
                    B(14,11,3,6,sea);B(15,12,2,4,aqua);B(5,4,2,2,white);break;
                case 8: // Hull integrity
                    B(4,9,12,7,iron);for(int j=0;j<6;j++)B(4+j,8-j,12-2*j,1,silver);
                    B(5,10,10,5,red);B(9,8,2,7,gold);B(7,11,6,2,white);break;
                case 9: // Gun
                    B(4,5,10,4,wood);for(int i=0;i<11;i++){B(5+i,8+i/2,2,4,iron);B(5+i,11+i/2,2,1,silver);}
                    B(14,12,3,5,bronze);B(14,16,3,1,gold);Gem(7,6,gold);B(7,6,1,1,iron);break;
                case 11: // Wheat sheaf
                    for(int i=0;i<3;i++)
                    {
                        int x=5+i*4,h=i==1?16:13;
                        B(x,4,1,h-4,bronze);B(x,h-7,1,7,gold);
                        for(int j=0;j<3;j++){B(x-1,h-j*2-1,1,1,white);B(x+1,h-j*2-2,1,1,gold);}
                    }
                    B(4,5,11,2,green);B(6,3,7,2,bronze);break;
                case 12: // Hearth
                    B(3,3,14,3,wood);B(4,5,12,1,bronze);B(5,6,10,4,red);B(6,10,3,4,red);B(11,9,3,6,red);
                    B(9,12,3,5,red);B(7,6,6,4,gold);B(10,10,2,3,gold);B(8,6,3,2,white);break;
                case 15: // Twin tiled roofs
                    B(2,3,16,2,bronze);B(4,5,7,7,white);B(11,5,6,5,silver);
                    for(int j=0;j<5;j++)B(2+j,11+j,11-j*2,1,j==0?wood:red);
                    for(int j=0;j<4;j++)B(10+j,9+j,9-j*2,1,j==0?sea:blue);
                    B(6,4,3,5,wood);B(12,6,2,2,gold);B(4,9,2,1,gold);B(6,15,3,1,gold);break;
                case 16: // Market stall
                    B(4,3,12,10,wood);B(6,5,8,7,ink);B(3,3,14,4,bronze);
                    for(int j=0;j<5;j++)B(3+3*j,11,3,4,j%2==0?red:white);
                    B(4,15,12,1,gold);B(7,7,3,3,green);B(11,7,2,2,gold);B(4,5,12,1,wood);break;
                case 17: // Sealed charter
                    B(4,4,12,12,gold);B(5,5,10,10,white);B(3,15,14,2,bronze);B(3,3,14,2,bronze);
                    B(6,12,8,1,wood);B(6,10,6,1,wood);B(6,8,4,1,wood);
                    B(12,2,3,4,red);Gem(13,6,red);B(13,6,1,1,gold);break;
                case 18: // Plumed helm
                    B(5,14,8,3,red);B(3,12,3,4,red);B(4,7,12,5,iron);B(6,12,8,2,silver);
                    B(5,9,10,3,silver);B(6,11,4,2,white);B(3,8,14,2,gold);
                    B(5,3,3,5,silver);B(12,3,3,5,silver);B(9,4,2,5,bronze);break;
                case 19: // Road sign
                    B(8,3,3,14,wood);B(8,3,1,14,bronze);B(4,11,11,4,gold);B(5,6,10,4,bronze);
                    B(15,11,1,4,gold);B(16,12,2,2,gold);B(3,7,2,2,bronze);
                    B(5,14,9,1,white);B(5,3,9,1,green);break;
                case 20: // folded land chart
                    B(2,4,16,11,bronze);B(3,5,14,10,white);B(7,4,1,12,gold);B(12,4,1,12,gold);
                    B(4,8,3,5,green);B(5,8,5,2,green);B(8,6,2,3,blue);B(10,8,4,1,blue);
                    B(14,9,1,7,wood);B(15,12,3,4,red);break;
                case 21: // crossed swords
                    for(int j=0;j<12;j++){B(3+j,3+j,3,2,silver);B(16-j,4+j,2,2,white);}
                    B(3,4,6,2,gold);B(11,4,6,2,gold);B(3,2,2,2,red);B(15,2,2,2,red);
                    B(8,12,4,4,red);B(9,10,2,6,red);break;
                default:
                    B(9,3,2,13,iron);B(4,8,12,2,iron);Gem(10,10,aqua);Gem(10,14,red);break;
            }
        }
        void Wave(){for(int j=0;j<3;j++){B(2+j*5,3,5,2,blue);B(3+j*5,4,3,1,aqua);}}
        internal Sprite Make(int id)
        {
            Paint(id);
            for(int y=1;y<19;y++)for(int x=1;x<19;x++)if(pixels[20*y+x].a==0)
            {
                int n=20*y+x;
                if(pixels[n-1].a==255||pixels[n+1].a==255||pixels[n-20].a==255||pixels[n+20].a==255)
                    pixels[n]=new Color32(36,31,41,254);
            }
            var tex=new Texture2D(20,20,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,20,20),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
        }
    }
}
