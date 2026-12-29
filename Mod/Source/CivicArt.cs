using UnityEngine;
namespace Tides.Naval {
    // Small, asymmetric gables, volumes shaded from the upper left. The two side
    // planes stay inside the three-tile footprint. Preserve the original anchor.
    internal sealed partial class TownArt {
        public static Sprite Hall(int kind,int family,int level){
            var a=new TownArt(24,36);
            a.District(kind,family,level);
            return a.Make("Tides/Civic/"+kind+"/"+family+"/"+level,9);
        }
        void District(int k,int family,int n){
            bool grove=family==1,forge=family==2,clan=family==3;
            bool barn=k==1,market=k==2,school=k==3,medical=k==4,modern=n>=8;
            int cap=grove?0x467256:forge?0x885045:clan?0x954336:0x415b79;
            int tile1=grove?0x619e59:forge?0xbb6039:clan?0xba553b:0x507fa1;
            int ridge=grove?0xb4d860:forge?0xf7a349:clan?0xf19754:0x87c1cd;
            if(n<=2){cap=0x875234;tile1=0xc8863f;ridge=0xffd268;}
            if(n>=7){cap=0x47475b;tile1=family==0?0x697e88:tile1;ridge=n>=9?0x8adddb:0xadc2be;}
            int facade=n<3?0xd39957:forge?0xc59573:clan?0xd0874f:grove?0xc2c580:0xeac787;
            int side=n<3?timber:forge?0x8e6358:clan?0x85533f:grove?0x6b8155:0xaf7653;
            if(modern){facade=0xc1cbd2;side=0x64718b;}
            int tall=school?3:market?-2:medical?1:0;
            int top=11+tall+(n>=4?2:0)+(n>=6?2:0)+(modern?3:0)+(n==10?2:0);
            int l=barn||school?5:3,r=21-l,cut=r-3;
            int lamp=n>=9?glow:window;
            // Ground contact, recessed alley and stone entrance.
            B(1,3,22,4,deep,80);B(3,2,18,5,line,70);B(6,1,11,1,timber,88);
            B(l-1,4,r-l+2,top-2,line);B(l,5,r-l,top-4,side);
            B(l,5,cut-l,top-5,facade);B(l,4,r-l,1,rock);B(l,5,cut-l,1,stone);
            B(cut,5,1,top-5,deep);B(l,5,1,top-5,cap);
            for(int j=7;j<top-1;j+=5){
                B(l+1,j-1,cut-l-1,1,side);B(cut+1,j,2,2,deep);B(cut+1,j+1,1,1,lamp);
                for(int i=l+2;i<=cut-2;i+=4){
                    B(i-1,j,3,3,deep);B(i,j+1,2,2,n>=6?lamp:blue);B(i,j+2,1,1,rim);
                    B(i-1,j-1,3,1,cap);
                }
            }
            B(l,top-1,r-l,2,deep);B(l,top-1,cut-l,1,cap);
            if(n>=6&&!grove){
                B(r-3,top+1,3,7,line);B(r-2,top+1,1,6,forge?clay:rock);B(r-4,top+7,5,1,steel);
            }
            int rise=modern?3:grove?8:forge?4:6;
            for(int j=0;j<rise;j++){
                int a=modern?j/2:j*(cut-l+1)/2/rise;
                int x=l-2+a,z=r+1-a;
                B(x,top+j,z-x+1,2,line);
                B(x+1,top+j,z-x-1,1,cap);
                B(x+1,top+j,System.Math.Max(1,cut-x-1-a),1,j%3==0?cap:tile1);
                B(x+1,top+j,2,1,ridge);
                if(!modern&&j%2==1)B(x+4,top+j,2,1,ridge);
            }
            int crown=top+rise;
            B(7,crown,9,1,cap);B(8,crown+1,7,1,ridge);
            if(modern){
                B(5,top,13,1,ridge);B(8,crown+1,6,2,steel);B(9,crown+2,4,1,ice);
                if(n>=9){B(15,crown,1,6,steel);B(14,crown+5,3,1,glow);}
                if(n==10){B(l+1,6,1,top-6,glow);B(l,top-1,r-l,1,glow);}
            }
            // The silhouette, not a colored badge, identifies the building.
            if(k==0){
                B(1,4,6,6,deep);B(2,5,4,4,facade);B(0,9,8,2,cap);B(1,11,6,1,tile1);
                B(2,12,4,1,ridge);B(3,6,2,2,side);B(3,7,2,1,lamp);
            }else if(barn){
                B(15,4,7,11,line);B(16,5,5,10,side);B(16,5,3,10,facade);
                B(14,13,9,1,deep);B(15,14,7,2,tile1);B(16,16,5,1,ridge);
                B(16,7,5,1,timber);B(16,11,5,1,timber);
            }else if(school){
                B(8,crown-2,7,7,line);B(9,crown-1,5,4,facade);B(10,crown,3,3,cap);
                B(11,crown,1,2,lamp);B(7,crown+4,9,1,deep);B(8,crown+5,7,1,tile1);
                B(10,crown+6,3,1,ridge);B(11,crown+7,1,2,straw);
            }else if(medical){
                B(7,top-2,8,7,line);B(8,top-1,6,5,rim);
                B(10,top-1,2,5,0x388056);B(8,top+1,6,1,0x388056);
            }
            B(8,4,5,6,deep);B(9,4,3,5,timber);B(9,5,1,4,board);
            B(11,6,1,1,straw);B(7,3,7,1,stone);B(8,2,5,1,rock);
            if(market){
                B(1,7,21,5,line);B(2,4,1,5,timber);B(20,4,1,5,timber);
                for(int j=0;j<6;j++){B(2+j*3,8,3,3,j%2==0?clay:rim);B(2+j*3,7,3,1,j%2==0?tile:board);}
                B(3,2,17,3,deep);B(4,3,15,1,board);
                for(int j=0;j<5;j++)B(4+j*3,4,2,2,j%2==0?straw:0x89ae51);
            }
            if(grove){B(2,7,2,10,0x426748);B(1,14,5,3,0x6f9e49);B(2,17,3,1,0xb8d85e);}
            if(forge){B(l-1,5,2,6,deep);B(l-1,10,2,2,stone);B(l,6,1,3,clay);}
            if(clan){B(1,top,1,4,rim);B(21,top,1,4,rim);B(2,top+2,1,1,rim);B(20,top+2,1,1,rim);}
            if(n>=4&&n<=6){B(6,top+1,3,2,deep);B(7,top+2,1,1,window);}
            if(n>=5&&!market){B(17,3,4,2,deep);B(17,4,3,2,0x649849);B(18,6,2,1,0x97bc49);}
        }
    }
}