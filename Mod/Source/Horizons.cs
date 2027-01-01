using System;
using UnityEngine;
namespace Tides.Naval {
    // 4x pixel panorama. All palettes, silhouettes and masonry are drawn here.
    internal sealed partial class TownArt {
        void Pine(int x,int y,int h,int shade,int light){
            B(x,y,1,h,timber);
            for(int k=0;k<h;k++){
                int w=(h-k)/4;
                B(x-w,y+2+k,2*w+1,1,shade);B(x-w,y+2+k,w,1,light);
            }
        }
        void House(int x,int y,int w,int n,int family,bool keep){
            int wall=n>=8?0x7b909c:family==2?0xbf8c6f:0xeac589;
            int shade=n>=8?0x334566:0x79514a;
            int roof=family==1?0x367c6f:family==2?0x85617a:family==3?0xa64c3b:0xc3533f;
            int highlight=family==1?0x7fbe78:family==2?0xd99060:0xff9e54;
            int height=keep?13+n:4+w/4+(n>=8?n:0);
            B(x-1,y,w+2,height+1,line);B(x,y,w,height,shade);B(x,y,w*2/3,height,wall);
            for(int r=2;r<height-1;r+=4)for(int i=1;i<w-1;i+=3){
                B(x+i,y+r,1,2,n>=8?glow:deep);
                if((r+i)%3==0)B(x+i,y+r,1,1,window);
            }
            B(x+w/3,y,2,4,deep);int peak=y+height;
            if(n>=8){
                B(x-1,peak,w+2,2,line);B(x,peak+1,w,1,ice);B(x+2,peak+2,3,2,steel);
                B(x+3,peak+4,1,4,deep);B(x+3,peak+7,1,1,glow);
                if(keep)for(int i=0;i<3;i++)B(x+i,peak+2+i*2,w-2*i,2,i==2?glow:blue);
            }else{
                int rise=w/2+(keep?3:1);
                for(int j=0;j<rise;j++){
                    int a=j*(w/2+1)/rise;
                    B(x+a-2,peak+j,w+4-a*2,1,line);
                    B(x+a-1,peak+j,w+1-a*2,1,n<3?board:roof);
                    B(x+a-1,peak+j,2,1,n<3?straw:highlight);
                }
                if(keep){
                    B(x+w/2,peak+rise,1,7,deep);B(x+w/2+1,peak+rise+3,6,4,redFlag);
                    B(x+w/2+1,peak+rise+6,6,1,window);
                }
            }
        }
        const int redFlag=0xd94a38;
        internal static Texture2D Vista(int age,int style,bool war){
            var a=new TownArt(272,68);
            int sky=war?0x694860:age>=8?0x333e70:0x4386ad;
            int sun=war?0xff8557:age>=8?0xc7f7ec:0xffefae;
            a.B(0,0,272,68,sky);
            for(int j=0;j<6;j++){
                Color c=Color.Lerp(new Color32((byte)(sky>>16),(byte)(sky>>8),(byte)sky,255),
                    war?new Color32(246,132,77,255):new Color32(255,210,152,255),j/5f);
                a.B(0,60-7*j,272,7,((int)(c.r*255)<<16)+((int)(c.g*255)<<8)+(int)(c.b*255));
            }
            for(int j=-9;j<=9;j++){int width=(int)Math.Sqrt(82-j*j);a.B(206-width,48+j,2*width+1,1,sun);}
            for(int j=0;j<14;j++){
                int x=(j*93+12)%271,y=38+j*13%27;
                a.B(x,y,14+j%7,1,sun,180);a.B(x+4,y+1,8,1,sun,180);
            }
            for(int x=0;x<272;x++){
                int ridge=25+(int)(Math.Sin(.09*x)*5+Math.Sin(.19*x)*3+Math.Sin(.48*x)*1.4);
                a.B(x,0,1,ridge+7,war?0x995963:0x748ba1);
                a.B(x,0,1,ridge,war?0x583950:0x3c6877);
            }
            a.B(0,0,272,17,0x295577);a.B(0,13,272,4,0x528fa0);
            for(int j=0;j<140;j++){
                int x=(j*79+1)%272,y=j*23%15;
                a.B(x,y,2+j%7,1,Math.Abs(x-206)<12?sun:y<8?0x357899:0x78b3b8);
            }
            for(int x=0;x<272;x++){
                if(x>168&&x<221)continue;
                int h=7+(int)(Math.Sin(x*.06)*3)+Math.Max(0,(x-205)/6);
                a.B(x,15,1,h,0x34485b);a.B(x,13,1,3,0x273143);a.B(x,13+h,1,3,0x74894d);
            }
            for(int i=0;i<19;i++)a.Pine(8+i*8,15,9+i*13%14,0x25454a,0x346660);
            for(int i=0;i<13;i++)a.House(5+i*12,16+(i*7%4),7+i%5,age,style,false);
            a.House(110,18,15,age,style,true);a.House(126,16,11,age,style,true);
            a.House(95,16,10,age,style,true);
            for(int i=0;i<5;i++)a.Pine(226+i*10,19,16+i%3*5,0x183740,0x355d45);
            if(age>=6){
                for(int i=0;i<2;i++){
                    int x=150+i*6;int h=18+i*5;
                    a.B(x,15,4,h,deep);a.B(x,16,1,h-1,clay);a.B(x-1,15+h,6,2,line);
                    for(int k=0;k<7;k++)a.B(x+k*2,h+18+k,3+k/3,2,0x677282,190);
                }
            }
            for(int i=0;i<2;i++){
                int x=175+i*27,y=5+i*4;
                a.B(x,y,15,3,deep);a.B(x+1,y-1,13,1,line);a.B(x+2,y+2,10,1,rim);
                if(age>=7){a.B(x+2,y+3,9,3,steel);a.B(x+6,y+5,2,4,line);a.B(x+9,y+4,8,1,ice);}
                else{a.B(x+6,y+3,1,12,line);for(int j=0;j<9;j++)a.B(x+7,y+4+j,9-j,1,i==0?rim:clay);}
            }
            if(war)for(int i=0;i<5;i++){a.B(134+i*5,19,1,13,line);a.B(135+i*5,28,4,4,redFlag);}
            var tex=new Texture2D(272,68,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(a.data);tex.Apply(false,true);return tex;
        }
    }
    public sealed partial class TidesRuntime {
        Texture2D vista;
        int lastView=-1;
        void Panorama(Entry e,int y,int height,bool war){
            int age=e?.R.NationalEra()??3, style=e?.R.Lineage.Family??0;
            int key=(age*8+style+1)*2+(war?1:0);
            if(vista==null||lastView!=key){
                if(vista!=null)Destroy(vista);
                lastView=key;vista=TownArt.Vista(age,style,war);
            }
            Block(new Rect(18,y,1100,height),Ink);
            Picture(new Rect(24,y+6,1088,height-12),vista);
        }
        void Plaque(int x,int y,int width,string text,int icon,Color tint){
            Block(new Rect(x,y,width,48),new Color(.09f,.13f,.17f,.88f));Emblem(x+7,y+5,38,icon);
            PrintAt(x+49,y+1,width-56,46,text,tint,18);
        }
        bool MenuTile(int x,int y,int w,string name,string hint,int icon,string key,Color bg){
            bool click=Chip(x,y,w,97,"",bg,Paper,key);
            var item=pool[3][used[3]-1];item.Tip.Message=null;item.Rect.name="Tides/"+name;
            Emblem(x+14,y+15,65,icon);PrintAt(x+93,y+12,w-103,35,name,Gold,19);
            PrintAt(x+93,y+50,w-103,31,hint,Paper,15);
            return click;
        }
        long routeBook=-1;int routePage;
        void RealmPanel(Entry e){
            if(routeBook==e.K.id){
                PrintAt(42,23,990,55,e.Name+" · 外交范围     陆 "+RoadRange(e)+" 格    海 "+SailRange(e)+" 格",Gold,22);
                PrintAt(42,80,1060,49,"一方可派使节即可接触。陆路从领土边缘算起，绕开第三国，可借道盟友；海路按开放港口间的航线计算。",Muted,15);
                int n=0;
                foreach(var other in current)if(other!=e&&other.Error==null){
                    int i=n++-routePage*7;if(i<0||i>=7)continue;
                    var ok=itineraries.TryGetValue(Treaty(e.K.id,other.K.id),out string path);
                    PrintAt(46,142+i*54,451,47,other.Name,Paper,19);
                    PrintAt(510,142+i*54,557,47,ok?path:"超出范围或无通路",ok?Mint:Muted,18);
                }
                if(Chip(37,550,285,54,"返回国家",Slate,Gold,"routes:back")){routeBook=-1;dirty=true;}
                if(routePage>0&&Chip(362,550,285,54,"上一页",Slate,Paper,"routes:prev")){routePage--;dirty=true;}
                if(n>(routePage+1)*7&&Chip(690,550,285,54,"下一页",Slate,Paper,"routes:next")){routePage++;dirty=true;}
                return;
            }
            var r=e.R;Panorama(e,9,275,e.War);
            Plaque(37,27,353,e.Name+" · "+Knowledge.Ages[r.NationalEra()-1],0,Gold);
            Plaque(37,216,232,"人口 "+e.K.getPopulationPeople()+" / "+e.K.getPopulationTotalPossible(),15,Paper);
            Plaque(278,216,198,"城市 "+e.K.cities.Count+" 座",16,Paper);
            if(Chip(485,216,412,47,"外交   陆 "+RoadRange(e)+" 格   海 "+SailRange(e)+" 格   可达 "+Diplomats(e)+" 国",Teal,Paper,"home:routes")){
                routeBook=e.K.id;routePage=0;dirty=true;
            }
            if(Chip(907,215,188,48,"打开地图册",Teal,Mint,"home:atlas"))GoDesk(30);
            var town=r.DistrictLife(civicTown)??r.DistrictLife(e.Hub);
            var city=town==null?"等待建城":TownName(e,town.City);
            if(MenuTile(18,300,358,"城市演进",city+" · 查看发展",15,"home:town",Teal))GoDesk(19);
            if(MenuTile(389,300,358,"国家治理","国库 "+r.Fiscal.Cash+" 金 · "+r.Fiscal.Efficiency+"% 效率",17,"home:gov",Slate))GoDesk(27);
            if(MenuTile(760,300,358,"国家战略",e.War?"战争中 · 查看部署":"和平时期 · 查看驻军",4,"home:war",e.War?Teal:Slate))GoDesk(17);
            if(MenuTile(18,411,358,"经济贸易","查看粮食与商队",16,"home:trade",Slate))GoDesk(23);
            if(MenuTile(389,411,358,"海军图鉴",r.Plans.Count+" 个舰级 · 在役 "+r.Ships.Count+" 艘",6,"home:navy",Slate))GoDesk(10);
            if(MenuTile(760,411,358,CampaignLive?"远征战况":"入侵推演",CampaignLive?hostWar.Phase:"为强国引入一个对手",21,"home:host",Slate))GoDesk(31);
            Block(new Rect(18,525,1100,110),Sea);
            Emblem(39,544,66,1);
            PrintAt(122,541,755,38,r.Research>=0?"正在研究  ·  "+Knowledge.Topics[r.Research]+"    +"+r.Rate+" / 轮   国力与才智 "+(r.Scholarship>=0?"+":"")+r.Scholarship:"国情  ·  "+r.Note,Gold,18);
            if(r.Research>=0)Meter(123,589,724,r.Progress,Knowledge.Cost(r.Research),Mint);
            else PrintAt(122,584,716,30,"让时间继续流动，观察城市把知识变成生产力。",Muted,16);
            if(Chip(909,553,180,51,"科技树",Teal,Mint,"home:research"))GoDesk(1);
        }
    }
}
