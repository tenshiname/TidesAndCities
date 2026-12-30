using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        Texture2D harbor;
        // Fixed pixel horizon shared by the ledger, the fitting room and the vessel record.
        Texture2D Harbor()
        {
            if(harbor!=null)return harbor;
            const int w=160,h=72;
            var data=new Color32[w*h];
            Action<int,int,int,int,int> box=(x,y,width,height,c)=>{
                var color=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                for(int j=Math.Max(0,y);j<Math.Min(h,y+height);j++)
                    for(int i=Math.Max(0,x);i<Math.Min(w,x+width);i++)data[j*w+i]=color;
            };
            int[] sky={0xffbe76,0xea9369,0xbe7370,0x895b73,0x594f70,0x404660,0x313b50};
            for(int i=0;i<7;i++)box(0,10+i*9,w,9,sky[i]);
            for(int i=-10;i<=10;i++)
            {
                int r=(int)Math.Sqrt(100-i*i);
                box(115-r,30+i,2*r+1,1,i>0?0xffefaf:0xffda89);
            }
            for(int i=0;i<29;i++)
            {
                int x=(i*53+9)%154,y=25+(i*31)%29;
                box(x,y,5+i%18,1,y>39?0xa07080:0xffbd8a);
                if(i%3==0)box(x+4,y+1,6,2,y>39?0xa07080:0xffbd8a);
            }
            for(int x=0;x<w;x++)
            {
                int m=(int)(7+3*Math.Sin(x*.17)+4*Math.Cos(x*.094));
                box(x,10,1,m,0x886379);
                box(x,10,1,(int)(4+3*Math.Cos(x*.14)),0x504660);
            }
            for(int i=0;i<10;i++)
            {
                int x=i<5?i*5:112+i*5,y=14+i*7%8;
                box(x,10,5,y-10,0x39394d);box(x-1,y,7,1,0x252b3d);box(x+1,y+1,3,1,0x252b3d);
                box(x+1,y-2,1,1,0xf8af67);
            }
            box(142,12,5,17,0x37374b);box(141,27,7,2,0x252b3d);box(142,29,5,4,0xffdd84);
            box(141,33,7,1,0x252b3d);box(143,34,3,2,0x252b3d);
            box(0,0,w,10,0x243c55);box(0,8,w,2,0x557184);
            for(int i=0;i<73;i++)box(i*59%160,i*7%10,1+i%7,1,i%4==0?0x978194:0x435f75);
            for(int i=0;i<8;i++)box(108+i%3*3,i,6+i%5,1,i<3?0xd67f60:0xffbc74);
            harbor=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            harbor.SetPixels32(data);harbor.Apply(false,true);return harbor;
        }
        void ShipLinks()
        {
            for(int i=0;i<4;i++)
            {
                int key=shortcuts[0][i];
                if(Chip(569+137*i,8,128,38,pages[key],section==key?Teal:Slate,section==key?Gold:Paper))InspectShip(viewShip,key);
            }
        }
        void ShipImage(Blueprint b,bool small)
        {
            Picture(new Rect(42,157,640,288),Harbor());
            if(drawing==null||!drawing.SameFit(b)||small!=lastSmall)
            {
                if(previewArt!=null)Destroy(previewArt);
                previewArt=Paint(b,small?new MapShip(b):null);drawing=b;lastSmall=small;
            }
            if(small)Picture(new Rect(194,405-MapShip.Water*14,MapShip.W*14,MapShip.H*14),previewArt);
            else Picture(new Rect(42,157,640,288),previewArt);
        }
        bool lastSmall,showMounts=true;
        Blueprint pinnedPlan;
        ShipArt detailed;
        MapShip mini;
        int pin=-1;
        void Hardpoints(Contact a)
        {
            if(pinnedPlan!=a.Plan)
            {
                pinnedPlan=a.Plan;pin=-1;detailed=new ShipArt(a.Plan);mini=new MapShip(a.Plan);
            }
            int n=mapPreview?mini.Mounts:detailed.Mounts;
            if(n==0)return;
            if(Chip(370,109,151,35,showMounts?"隐藏武器位置":"显示武器位置",Slate,Paper))showMounts=!showMounts;
            if(!showMounts)return;
            for(int i=0;i<n;i++)
            {
                int x=mapPreview?201+14*mini.GunX[i]:44+4*detailed.GunX[i];
                int y=mapPreview?412+(mini.GunY[i]-MapShip.Water)*14:159+4*detailed.GunY[i];
                // Preserve the module number but order labels by screen position.
                var xs=mapPreview?mini.GunX:detailed.GunX;
                int rank=0;
                for(int j=0;j<n;j++)if(xs[j]<xs[i]||xs[j]==xs[i]&&j<i)rank++;
                int cx=362+(2*rank-n+1)*76;
                var tint=i==pin?Mint:Gold;
                int line=215+i*9;
                Block(new Rect(cx-1,197,2,line-197),tint);
                Block(new Rect(Math.Min(x,cx),line,Math.Abs(cx-x)+2,2),tint);
                Block(new Rect(x-1,Math.Min(line,y),2,Math.Abs(y-line)+1),tint);
                Block(new Rect(x-5,y-5,10,10),Ink);Block(new Rect(x-3,y-3,6,6),tint);
                if(Chip(cx-36,166,72,32,"#"+(i+1),pin==i?Teal:Slate,tint))pin=pin==i?-1:i;
            }
        }
        void VesselPanel(Entry e)
        {
            var a=Tracked(viewShip);
            if(a==null||a.Nation!=owner)
            {
                PrintAt(130,218,880,60,"该舰已经离队，档案停止更新。",Gold,20,true);
                if(Chip(451,312,238,48,"返回本国舰队",Teal,Mint)){viewShip=-1;Navigate(6);}
                return;
            }
            var v=a.Ship;var b=a.Plan;bool weapons=section==9;
            Emblem(20,4,44,section);PrintAt(76,7,473,38,v.CallSign+"    "+b.Name,Gold,21);
            ShipLinks();
            PrintAt(28,57,1085,28,e.Name+"     /     "+Knowledge.Ages[b.Hull.Era-1]+"      "+Realm.Roles[(int)a.Job]+
                "      ·      "+(a.Group==null?"独立行动":a.Group.Flag==v.Id?"旗舰":"在编")+"      ·      "+v.Task,Paper,16);
            Block(new Rect(22,96,684,550),Sea);Block(new Rect(720,96,397,550),Sea);
            if(Chip(40,109,146,35,"跟随视角",Teal,Mint))Follow(v.Id);
            if(Chip(195,109,160,35,"最近战历",Slate,Gold)){
                // A click redraws the new page immediately. Do not finish this panel
                // with history's page ID as the index of a ship icon.
                historyReturn=weapons?9:8;
                Navigate(13);return;
            }
            if(Chip(530,109,150,35,mapPreview?"切换详图":"地图外观",Slate,Mint))mapPreview=!mapPreview;
            ShipImage(b,mapPreview);
            if(weapons)Hardpoints(a);
            Metric(42,461,150,"耐久",a.Life+"%",a.Life<=25?Gold:Mint);
            Metric(205,461,150,"弹药",v.Ammo+" / "+b.Ammo,Gold);
            Metric(368,461,150,"当前机动",a.Tempo.ToString(),Paper);
            Metric(531,461,150,"当前射程",a.Range.ToString(),Paper);
            Meter(45,548,632,a.Life,100,a.Life<=25?Gold:Mint);
            string damage=(v.Engine>0?"轮机受损  ":"")+(v.Fire>0?"起火  ":"")+(v.Leak>0?"进水  ":"")+(v.Jammed>0?"火控受损":"");
            PrintAt(45,577,628,43,(b.Hull.Era>=7?"舷号 "+FleetNames.Pennant(b.Hull,v.Number)+"    ":"")+(a.AtDock?"在港  ":v.Retreat?"撤退补给  ":"航行  ")+(a.Life<=25?"濒沉":a.Life<55?"重创":a.Life<100?"受损":"完好")+"  "+damage,a.Life>=100&&damage==""?Mint:Gold,16);
            Emblem(740,111,42,weapons?9:8);
            PrintAt(794,113,291,38,weapons?"武备与火控":"设计属性",Gold,20);
            int row=0;
            Action<string,string> stat=(name,value)=>{
                int y=166+row++*48;
                PrintAt(745,y,133,37,name,Muted,16);PrintAt(881,y,211,37,value,Paper,16,true);
                Block(new Rect(744,y+42,350,2),Slate);
            };
            if(weapons)
            {
                stat("主武备",Armament.Description(b));
                stat("基础火力",b.Attack.ToString());
                if(pin>=0&&showMounts)
                {
                    bool firing=a.Target!=0&&(a.Mask&(1<<pin))!=0;
                    string bank=Armament.Primary(b)==Battery.Guns&&b.Hull.Era>=7?(pin%2==0?"前炮":"后炮"):"武器";
                    stat(bank+" #"+(pin+1),a.Target==0?"本轮待命":firing?"参与齐射":"本轮未参与");
                }
                else stat("武器模块",b.Guns+" 组");
                stat("装填",a.Range==0?"无":v.Ammo==0?"缺弹":v.Cooldown==0?"就绪":v.Cooldown+" 轮");
                stat("近防",!Armament.Screen(b)?"未搭载":v.Jammed>0||v.Ammo==0||v.Retreat?"停用":v.Defence==0?"就绪":v.Defence+" 轮");
                stat("舰载机",a.Job==Duty.Carrier?v.Sorties+" / 3 架次":"未搭载");
                int inbound=0,outbound=0;
                foreach(var f in admiral.Fire.Active){if(f.Source==v.Id)outbound++;if(f.Target==v.Id)inbound++;}
                stat("在途 / 来袭",outbound+" / "+inbound);
                stat("本轮开火",a.Target==0?"未开火":a.Weapon+" · "+a.Outcome);
            }
            else
            {
                stat("船体生命",actors.TryGetValue(v.Id,out var actor)&&Live(actor)?actor.getHealth()+" / "+actor.getMaxHealth():"已离队");stat("装甲模块",b.Plate.ToString());
                stat("动力模块",b.Drive.ToString());stat("储备模块",b.Stores.ToString());
                stat("视野 / 航程",b.Vision+" / "+RangeOf(a)+" 格");stat("设计造价",b.Cost+" 造船点");
                stat("模块槽位",Used(b)+" / "+b.Hull.Slots);stat("改装次数",v.Retrofit.ToString());
            }
            if(Chip(743,577,352,44,weapons?"查看本舰属性":"查看武备与火控",Teal,Mint))Navigate(weapons?8:9);
        }
    }
}
