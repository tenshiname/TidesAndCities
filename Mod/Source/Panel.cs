using System;
using System.Collections.Generic;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        struct Mark
        {
            public int X,Y,Icon;public string Text;public Color Color;
            public Mark(WorldTile tile,string text,Color color,int icon=0){Icon=icon;X=tile.x;Y=tile.y;Text=text;Color=color;}
        }
        readonly List<Mark> marks=new List<Mark>();
        bool overlay=true,dirty;
        static readonly int[] branchArt={11,3,12,1,4,6};
        int selected,section,fortPage,planPage,pageOffset,lastPaint=-1;
        long viewShip=-1,owner=-1;
        static string TownName(Entry e,long id)
        {
            foreach(var city in e.K.cities)if(city.id==id)return city.name;
            return "城 "+id;
        }
        void ResetArchive()
        {
            ClearDiary();ResetSeas();
            localPerson=-1;civicAxis=-1;civicTown=viewShip=owner=navyOwner=pageOwner=inspected=-1;
            selected=section=planPage=fortPage=cityPage=rosterPage=0;
            focus=artFocus=atlas=pin=-1;pending=null;dirty=true;draft=null;industry=heritagePage=operations=false;
        }
        void CountryAt(int index)
        {
            if(current.Count==0)return;
            selected=(index+current.Count)%current.Count;
            if(owner==current[selected].K.id)return;
            owner=current[selected].K.id;localPerson=-1;civicAxis=-1;civicTown=viewShip=-1;focus=atlas=artFocus=-1;planPage=fortPage=supplyPage=0;
            if(section==8||section==9||section==13)Navigate(6);
        }
        void Navigate(int page)
        {
            if(page==7){overlay=!overlay;return;}
            if(page==12){actionPage=0;showLedger=focusWar>=0;}
            if(page!=28)filedTitle=null;
            section=page;operations=page==6;heritagePage=page==2;industry=page==3;
            if(page<5)viewShip=-1;
            dirty=true;
        }
        Contact Tracked(long id)
        {
            if(id<0)return null;
            foreach(var unit in fleet)if(unit.Ship.Id==id)return unit;
            return null;
        }
        void InspectShip(long id,int page)
        {
            var a=Tracked(id);
            if(a==null)return;
            int index=current.FindIndex(z=>z.K.id==a.Nation);
            if(index<0)return;
            CountryAt(index);if(viewShip!=id)pin=-1;viewShip=id;navyOwner=owner;
            rosterPage=Math.Max(0,current[index].R.Ships.IndexOf(a.Ship)/5);
            draft=a.Plan;hullIndex=Array.IndexOf(Yard.Hulls,draft.Hull);yardMessage="";
            Navigate(page);
        }
        void DrawDesk()
        {
            Array.Clear(used,0,used.Length);order=pageOffset=0;
            var index=current.FindIndex(z=>z.K.id==owner);
            CountryAt(index<0?0:index);
            bool global=section>=10&&section<=12||section>=28&&section<=30;
            if(Chip(16,4,67,42,"返回",Slate,Gold,"desk:back")){BackOne();return;}
            if(!global&&Chip(88,5,34,40,"◀",Slate,Gold))CountryAt(selected-1);
            if(!global&&Chip(272,5,34,40,"▶",Slate,Gold))CountryAt(selected+1);
            var e=current.Count>0?current[selected]:null;
            PrintAt(global?88:124,5,global?218:146,40,section==30?"世界地图册":section>=28&&section<=29?"世界纪事":global?"世界海军":e==null?"竹取的worldbox":e.Name,Paper,16,true);
            for(int i=0;i<DeskMap.Main.Length;i++){
                int dest=DeskMap.Main[i];
                if(Tab(313+i*96,4,92,DeskMap.Labels[i],mainArt[i],DeskMap.Group(section)==i,"main:"+dest)){
                    if(dest==28){filedTitle=null;filter=0;}
                    GoDesk(dest);
                }
            }
            if(Chip(1082,4,38,42,"?",Slate,Gold,"guide"))GoDesk(29);
            Block(new Rect(18,52,1100,2),Ink);
            pageOffset=56;
            if(section==30){AtlasPanel(e?.Error==null?e:null);return;}
            if(section==28){DiaryPanel();return;}
            if(section==29){GuidePanel();return;}
            if(e==null||e.Error!=null||fault!=null)
            {
                Emblem(520,166,100,0);
                PrintAt(90,285,960,90,fault??e?.Error??"尚无城邦",Gold,20,true);return;
            }
            if(DeskMap.Group(section)==1)CityBar(e);
            if(section!=31&&DeskMap.Group(section)==4)DefenceBar();
            if(DeskMap.Group(section)==2)ScienceBar();
            if(section==31)HostPanel(e);
            else if(section==0)RealmPanel(e);
            else if(section<=3)ResearchPanel();
            else if(section==4)FortPanel(e);
            else if(section==15)ArmyPanel(e);
            else if(section==16)GaragePanel(e);
            else if(section==17)StrategyPanel(e);
            else if(section==18)SupplyPanel(e);
            else if(section==19)EvolutionPanel(e);
            else if(section==20)CivicPanel(e);
            else if(section==21)ResidentPanel(e);
            else if(section==22)ProductionPanel(e);
            else if(section==23)TradePanel(e);
            else if(section==24)MigrationPanel(e);
            else if(section==25)ProsperityPanel(e);
            else if(section==26)DiffusionPanel(e);
            else if(section==27)GovernmentPanel(e);
            else if(section<=6)NavyPanel();
            else if(section==10)Registry();else if(section==11)MapPanel();else if(section==12)BattlePanel();else if(section==13)HistoryPanel();
            else VesselPanel(e);
        }
        void Metric(int x,int y,int w,string name,string value,Color tint)
        {
            Block(new Rect(x,y,w,74),Ink);
            PrintAt(x+8,y+6,w-16,25,name,Muted,14,true);
            PrintAt(x+8,y+31,w-16,35,value,tint,20,true);
        }
        void Meter(int x,int y,int w,int value,int max,Color tint)
        {
            Block(new Rect(x,y,w,10),Ink);
            if(max>0)Block(new Rect(x+2,y+2,(w-4)*Mathf.Clamp01((float)value/max),6),tint);
        }
        void FortPanel(Entry e)
        {
            var r=e.R;
            Emblem(23,6,44,4);
            PrintAt(78,7,244,39,"防线 "+r.Forts.Count+"   施工 "+r.Repairs,Gold,17);
            int count=Math.Max(1,(r.Forts.Count+2)/3);
            fortPage=Math.Min(fortPage,count-1);
            if(Chip(332,7,45,39,"◀",Slate,Paper))fortPage=(fortPage+count-1)%count;
            PrintAt(379,7,106,39,(fortPage+1)+" / "+count,Muted,15,true);
            if(Chip(489,7,45,39,"▶",Slate,Paper))fortPage=(fortPage+1)%count;
            if(r.Forts.Count==0)PrintAt(140,216,850,70,"筑防达到二级后可规划城墙",Muted,19,true);
            for(int j=0;j<3;j++)
            {
                int n=fortPage*3+j;if(n>=r.Forts.Count)break;
                var f=r.Forts[n];int y=60+181*j;
                Block(new Rect(18,y,1100,168),Sea);
                Emblem(38,y+13,46,4);
                if(r.DistrictLife(f.City)!=null){
                    if(Chip(95,y+14,363,40,TownName(e,f.City)+" · "+f.LineName(),f.City==civicTown?Teal:Slate,Gold,"fort:"+n))
                        OpenTown(e,f.City,20);
                }else PrintAt(95,y+16,366,35,"遗留防线 · "+f.LineName(),Gold,18);
                if(f.Cells==null||f.Tier==null||f.Primary&&(f.Report==null||f.NoWalls==null)){PrintAt(97,y+65,431,38,"正在勘察地形",Muted);continue;}
                int intact=0,doors=0,guns=0,towers=0,unbuilt=0,broken=0;
                for(int p=0;p<f.Tier.Length;p++)if(f.Tier[p]==0)unbuilt++;else if(f.Hp[p]==0||f.Gap(p))broken++;
                for(int k=0;k<f.Cells.Length;k++)if(f.Intact(k)){intact++;if(batteries.Contains(f.Route[k]))guns++;else if(f.Cells[k].Corner)towers++;else if(f.Cells[k].Gate)doors++;}
                string state=f.RallyUntil>clock?"城心固守":f.Rest>0?"受袭":f.TreeCount>0?"待伐 "+f.TreeCount+" 格":broken>0?"破口 "+broken+" 段":unbuilt>0?"待建 "+unbuilt+" 段":!f.Primary?"完工":f.Layer==DefenceLine.Inner&&f.CompleteLine()&&f.Report.Safe>f.NoWalls.Safe?"内城合围":f.Report.Safe==f.Report.Total?"合围":"有缺口";
                if(Chip(476,y+14,160,40,state+"  ◎",Slate,Mint,"wall:locate:"+n))VisitWall(e,f);
                PrintAt(646,y+16,457,35,"塔楼 "+towers+"   岸炮 "+guns+"   城门 "+doors+(f.Earthwork?"   壕段 ":"   城墙 ")+intact+" / "+f.Cells.Length,Mint,16);
                if(!f.Primary){
                    string role=f.Earthwork?"敌军跨壕受阻 · 道路与门前保留通道":f.Layer==DefenceLine.Keep?"保卫城心 · 外墙失守后继续阻击":"城外独立据点 · 驻军火力支援";
                    PrintAt(46,y+67,1010,36,role+"     最高等级 "+f.Level+"     位置 "+f.X+","+f.Y,Paper,16);
                }else{
                bool defending=f.RallyUntil>clock||f.ContactUntil>clock||f.Rest>0||e.War&&(f.Stops+f.Screened+f.Returns+f.Denied+f.StormHits)>0;
                if(defending){
                    PrintAt(46,y+67,682,36,"拦截 "+f.Stops+"   掩护 "+f.Screened+"   还击 "+f.Returns+"   阻占 "+f.Denied+"   攻城命中 "+f.StormHits,Paper,16);
                    PrintAt(748,y+67,350,36,"守军 "+f.Posted+" / "+f.Guards+"    抢修 "+f.Working()+" 人",Gold,15);
                }else{
                PrintAt(46,y+67,525,36,"陆路保护    "+f.Report.Summary(),Paper,16);
                PrintAt(606,y+67,489,36,"施工 "+f.Working()+" 人    到岗 "+f.Posted+" / "+f.Guards+"    新增保护 "+Math.Max(0,f.Report.Safe-f.NoWalls.Safe)+" 栋",Gold,15);
                }
                }
                float span=1040f/Math.Max(1,f.Tier.Length);
                for(int k=0;k<f.Tier.Length;k++)
                {
                    float x=48+span*k;
                    Block(new Rect(x,y+121,span-1,14),Ink);
                    if(f.Hp[k]>0)Block(new Rect(x,y+121,(span-1)*f.Hp[k]/f.Strength(k),14),f.Stations[k]>=0&&f.Cells[f.Stations[k]].Gate?Gold:Mint);
                    else if(f.Tier[k]>0)Block(new Rect(x,y+121,span-1,14),Color.red);
                }
            }
            PrintAt(25,605,1050,36,"墙段耐久     青绿  城墙      金色  城门      红色  破损      暗色  尚未建成",Muted,15);
        }
    }
}
