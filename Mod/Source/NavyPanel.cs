using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        bool operations,mapPreview;
        long navyOwner=-1;
        Blueprint draft,drawing;
        Texture2D previewArt;
        int rosterPage,hullIndex;
        string yardMessage="";
        static readonly string[] componentNames={"武器","装甲","动力","储备"};
        static readonly string[] componentText={"战斗火力、有效射程","减伤、耐久，降低机动","战位步幅、规避能力","弹药、视野、损管"};
        static readonly int[] maxima={4,4,3,10};
        void SelectHull(Realm r,Country c,int index)
        {
            int step=index<hullIndex?-1:1;
            for(int i=0;i<Yard.Hulls.Length;i++,index+=step)
            {
                int pos=(index+Yard.Hulls.Length*2)%Yard.Hulls.Length;
                var test=Yard.Hulls[pos];
                if(test.Era>r.Tech[5]||test.Dock>c.Dock)continue;
                viewShip=-1;hullIndex=pos;break;
            }
            if(Yard.Hulls[hullIndex].Era>r.Tech[5]||Yard.Hulls[hullIndex].Dock>c.Dock){draft=null;return;}
            var h=Yard.Hulls[hullIndex];
            draft=r.Plans.FindLast(s=>s.Hull==h);
            if(draft==null)
            {
                int free=h.Era<6?0:h.Slots;
                int g=h.Duty==Duty.Scout||h.Duty==Duty.Transport||h.Duty==Duty.Support?0:Math.Min(4,(free+1)/2);
                int d=Math.Min(free-g,h.Duty==Duty.Raider?3:2),p=(free-g-d)/2;
                draft=new Blueprint(c,h,h.Era<6?0:r.NextRevision(h.Duty),g,p,d,free-g-p-d);
            }
            yardMessage="";
        }
        static int Used(Blueprint b){return b.Guns+b.Plate+b.Drive+b.Stores;}
        void Tune(Country c,Realm r,int i,int delta)
        {
            viewShip=-1;
            var v=new[]{draft.Guns,draft.Plate,draft.Drive,draft.Stores};
            if(draft.Hull.Era<6){yardMessage="早期通型不能改装。";return;}
            if(delta>0&&Used(draft)>=draft.Hull.Slots){yardMessage="槽位已满，先卸下其他模块。";return;}
            if(i==0&&draft.Reach==0&&delta>0){yardMessage="该船型不安装额外武器。";return;}
            v[i]+=delta;
            if(v[i]<0||v[i]>maxima[i])return;
            draft=new Blueprint(c,draft.Hull,r.NextRevision(draft.Hull.Duty),v[0],v[1],v[2],v[3]);yardMessage="";
        }
        void NavyPanel()
        {
                var e=current[selected];var r=e.R;
                var country=Profile(e);
                if(!operations&&(navyOwner!=r.Owner||draft==null))
                {
                    navyOwner=r.Owner;rosterPage=0;
                    var recent=r.Plans.FindLast(a=>a.Hull.Duty==Duty.Line)??r.Plans.FindLast(a=>a.Reach>0);
                    SelectHull(r,country,recent==null?Array.FindLastIndex(Yard.Hulls,z=>z.Era<=country.Era):Array.IndexOf(Yard.Hulls,recent.Hull));
                }
                Emblem(22,6,42,operations?6:5);
                PrintAt(78,10,380,36,operations?"海战指挥":"舰级设计",Gold,22);
                if(viewShip>=0)
                {
                    var unit=Tracked(viewShip);
                    if(unit!=null&&unit.Nation==owner)
                    {
                        PrintAt(240,10,314,36,"#"+unit.Ship.Number+"  "+unit.Plan.Name,Mint,16);
                        ShipLinks();
                    }
                    else viewShip=-1;
                }
                PrintAt(26,57,1075,28,(e.War?"战争中":"和平时期")+"    封锁 "+admiral.SiegeCount(e.K.id)+"    航海 "+r.Tech[5]+"/10     港口 "+e.Ports.Count+"     船坞等级 "+country.Dock+
                    "     预算 "+country.Budget+"     造船点 "+r.Credits+"     在役 "+r.Ships.Count+"     "+(r.Order==null?"船台空闲":"在建 "+r.Plans[r.Order.Class].Name+" · "+r.Order.Work+" 工时"),Muted);
                if(operations)CommandPanel(e,country);
                else {
                    if(viewShip<0&&Chip(870,8,225,38,"返回世界舰级总览",Slate,Mint))Navigate(10);
                    if(draft==null)PrintAt(40,230,1040,45,"本国尚无可用船型",Muted,18,true);
                    else DrawingPanel(e,country);
                }
        }
        void DrawingPanel(Entry e,Country c)
        {
            var r=e.R;
            Block(new Rect(22,96,684,549),Sea);Block(new Rect(720,96,397,549),Sea);
            if(Chip(39,111,45,32,"◀",Slate,Mint))SelectHull(r,c,hullIndex-1);
            if(Chip(642,111,45,32,"▶",Slate,Mint))SelectHull(r,c,hullIndex+1);
            var b=draft;var h=b.Hull;
            PrintAt(90,109,546,35,(hullIndex+1).ToString("00")+" / 27      "+Knowledge.Ages[h.Era-1]+"   ·   "+h.Type+"   /   "+Realm.Roles[(int)h.Duty],Paper,17,true);
            ShipImage(b,mapPreview);
            if(Chip(554,164,118,32,mapPreview?"查看详图":"地图外观",Slate,Mint))
                mapPreview=!mapPreview;
            int idx=r.Plans.FindLastIndex(z=>z.SameFit(b));
            PrintAt(56,165,490,24,mapPreview?"地图外观   /   放大预览":idx<0?"试装图   /   尚未定型":"舰级档案   /   "+r.Plans[idx].Name,Gold);
            PrintAt(54,453,616,29,"耐久 "+b.Hp+"      火力 "+b.Attack+"      射程 "+b.Reach+"      机动 "+b.Speed+"      弹药 "+b.Ammo+"      视野 "+b.Vision,Paper,15);
            PrintAt(54,490,610,24,"主武备   /   "+Armament.Description(b),Gold,14);
            var primary=Armament.Primary(b);
            string gun=b.Reach==0?"无":primary==Battery.Wing?"机群":primary==Battery.Torpedo?"鱼雷管":
                primary==Battery.Missile?"导弹井":h.Era<7?"重弩组":"炮塔";
            PrintAt(54,518,620,24,h.Era<6?"第六时代解锁国家舰级":
                "武器："+gun+"     装甲：水线甲带     动力："+(h.Era<7?"艏帆":h.Duty==Duty.Sub?"推进口":"排气筒")+"     储备：补给箱",Mint);
            PrintAt(54,556,620,24,"船体图鉴   /   按时代跳转",Muted,13);
            for(int i=1;i<=10;i++)
            {
                int age=i;
                if(Chip(44+(i-1)*64,590,60,34,Knowledge.Ages[i-1],h.Era==i?Teal:Slate,r.Tech[5]>=i?Mint:Muted))
                {int slot=Array.FindIndex(Yard.Hulls,z=>z.Era==age&&z.Dock<=c.Dock&&age<=r.Tech[5]);if(slot>=0)SelectHull(r,c,slot);else yardMessage="尚未解锁该时代或船坞";return;}
            }
            PrintAt(740,110,354,32,"装配台     /     槽位 "+Used(b)+" / "+h.Slots+"      造价 "+b.Cost,Gold,17);
            int[] values={b.Guns,b.Plate,b.Drive,b.Stores};
            for(int i=0;i<4;i++)
            {
                int y=157+i*67;
                PrintAt(741,y,112,28,componentNames[i],Paper,16);
                if(Chip(957,y,39,29,"−",Slate,Paper)){Tune(c,r,i,-1);return;}
                PrintAt(998,y,54,29,values[i].ToString(),Gold,16,true);
                if(Chip(1055,y,39,29,"+",Slate,Paper)){Tune(c,r,i,1);return;}
                PrintAt(741,y+30,310,22,componentText[i],Muted,13);
                for(int n=0;n<maxima[i];n++)Block(new Rect(810+13*n,y+9,10,9),n<values[i]?Mint:Slate);
            }
            string rule=r.CheckDesign(c,b);int preferred=r.Patterns[(int)h.Duty]-1;
            PrintAt(741,423,358,25,preferred<0?"当前任务由 AI 设计":"已指定  "+r.Plans[preferred].Name,Mint);
            PrintAt(741,455,358,27,yardMessage!=""?yardMessage:rule??"满足定型条件",Gold);
            if(Chip(741,496,208,36,"指定为本国舰级",rule==null?Teal:Slate,rule==null?Mint:Muted)&&rule==null)
            {
                int index=r.Adopt(c,draft);if(index>=0){draft=r.Plans[index];yardMessage="已定型 · 同类订单沿用此案";SaveStudy(e);}
                return;
            }
            if(Chip(956,496,138,36,"恢复 AI 设计",Slate,Paper))
            {r.Patterns[(int)h.Duty]=0;yardMessage="已恢复自动选型。";SaveStudy(e);return;}
            bool pinned=preferred>=0&&r.Plans[preferred].SameFit(b);
            if(Chip(741,543,353,34,"向船台下单   /   "+b.Cost+" 造船点",pinned?Teal:Slate,pinned?Mint:Muted))
            {
                yardMessage=!pinned?"先选舰级":rule!=null?rule:e.Ports.Count==0?"需要有效港口。":r.Order!=null?"船台占用中":
                    r.Credits<b.Cost?"造船点不足。":!e.K.hasCities()||e.K.countTotalFood()<1?"城市缺粮。":
                    e.K.countBoats()>=e.Ports.Count*(2+r.Tech[5])?"到达船只上限。":
                    r.Queue(e.Ports[0].getID(),preferred)?"已扣造船点，订单进入船台。":"订单未受理。";
                SaveStudy(e);
            }
            DeployOptions(e,b);
        }
        void CommandPanel(Entry e,Country country)
        {
            var r=e.R;
            Block(new Rect(22,96,1095,83),Sea);
            if(Chip(35,105,110,32,"AI 自主",r.Manual?Slate:Teal,Gold)){r.Manual=false;r.Doctrine=0;SaveStudy(e);}
            for(int i=0;i<Realm.Tactics.Length;i++)if(Chip(155+i*180,105,169,32,Realm.Tactics[i],r.Manual&&r.Doctrine==i?Teal:Slate,r.Doctrine==i?Mint:Paper))
            {r.Manual=true;r.Doctrine=i;SaveStudy(e);}
            var division=admiral.Largest(r.Owner);
            string status=r.Doctrine!=0?"分舰行动 · 选「大舰队决战」恢复统领":
                !e.War?"平时编练 · 战时按海区集结":
                division==null?"等待编队 · 同海区需 3 艘可战军舰":
                "AI · "+division.Strategy+"  /  "+division.Summary();
            if(r.Expedition!=null){
                var op=r.Expedition;Entry foe;
                status="远征 · "+op.Label+"     目标 "+(states.TryGetValue(op.Enemy,out foe)?TownName(foe,op.Target):"已易主")+
                    "     "+op.Soldiers.Count+" 人     "+(division==null?"分舰护航":division.Phase);
            }
            int outbound=0,inbound=0;
            foreach(var f in admiral.Fire.Active){if(f.From==r.Owner)outbound++;if(f.To==r.Owner)inbound++;}
            if(inbound+outbound>0)status+="    在途 "+outbound+"  /  来袭 "+inbound;
            PrintAt(38,144,1050,23,status,division!=null&&division.Engaged?Gold:Mint,14);
            Block(new Rect(22,190,545,454),Sea);Block(new Rect(579,190,538,454),Sea);
            PrintAt(40,201,270,28,"在役编队",Mint,16);
            int pages=Math.Max(1,(r.Ships.Count+4)/5);
            rosterPage=Math.Min(pages-1,rosterPage);
            if(Chip(379,200,42,28,"◀",Slate,Paper))rosterPage=(rosterPage+pages-1)%pages;
            PrintAt(425,200,74,28,(rosterPage+1)+" / "+pages,Paper,14,true);
            if(Chip(505,200,42,28,"▶",Slate,Paper))rosterPage=(rosterPage+1)%pages;
            if(r.Ships.Count==0)PrintAt(42,250,492,32,"暂无在役舰船",Muted);
            for(int i=0;i<5;i++)
            {
                int n=rosterPage*5+i,y=240+79*i;
                if(n>=r.Ships.Count)break;
                var v=r.Ships[n];var plan=r.Plans[v.Class];
                if(Chip(38,y,511,72,"",Slate,Paper)){InspectShip(v.Id,8);return;}
                Skin skin;
                if(skins.TryGetValue(plan,out skin))Picture(new Rect(68,y,96,72),skin.Texture);
                var contact=fleet.Find(z=>z.Ship==v);
                if(v.Id==viewShip)Block(new Rect(42,y+7,4,57),Gold);
                PrintAt(205,y+1,338,23,v.CallSign+"  "+plan.Name,Paper);
                PrintAt(205,y+24,338,22,(contact==null?"离队":"耐久 "+contact.Life+"%")+"   弹药 "+v.Ammo+"/"+plan.Ammo+"   "+v.Task,Mint,13);
                PrintAt(205,y+46,338,21,(contact!=null&&contact.Group!=null?(contact.Group.Flag==v.Id?"旗舰  ":"列阵  "):"")+"冷却 "+v.Cooldown+(v.Defence>0?" 近防 "+v.Defence:"")+(v.Fire>0?" 起火":"")+(v.Engine>0?" 轮机故障":"")+(v.Leak>0?" 进水":"")+(v.Jammed>0?" 火控故障":""),Gold,13);
            }
            PrintAt(598,201,495,29,"本国交战记录    /    最新在上",Gold,16);
            int row=0;
            foreach(var entry in salvos)
            {
                if(e.R.Owner!=entry.From&&e.R.Owner!=entry.To)continue;
                PrintAt(597,243+row*31,502,27,entry.Text,entry.Hit?entry.To==e.R.Owner?Gold:Mint:Muted,13);
                if(++row>=12)break;
            }
            if(row==0)PrintAt(598,249,495,29,"暂无战报",Muted);
        }
    }
}
