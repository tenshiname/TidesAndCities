using System;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        static readonly int[] atlasIcons={7,1,15,16,18,21,11,6};
        void AtlasPanel(Entry e){
            Panorama(e,8,193,selectedMap==AtlasMode.Border);
            int n=(int)selectedMap;
            Plaque(40,30,230,layerNames[n]+"地图",atlasIcons[n],Gold);
            if(Chip(887,28,205,48,"入侵与战役",Slate,Paper,"atlas:war"))GoDesk(31);
            for(int j=1;j<=7;j++)
                if(Tab(18+157*(j-1),214,151,layerNames[j],atlasIcons[j],n==j,"layer:"+j))selectedMap=(AtlasMode)j;
            Block(new Rect(18,272,1100,226),Sea);
            PrintAt(48,293,1038,40,layerNote[n],Paper,19);
            for(int i=0;i<4;i++){
                int x=49+262*i;
                Block(new Rect(x,363,36,36),Ink);Block(new Rect(x+4,367,28,28),InkAt(selectedMap,i));
                PrintAt(x+48,357,207,46,legend[n,i],Paper,17);
            }
            PrintAt(50,425,1015,46,selectedMap==AtlasMode.Border?"交叉剑：交战地　金箭头：远征目标":"拉近镜头可隐藏陆地图层",Muted,16);
            PrintAt(28,538,478,59,"当前图层   ·   "+(seaLayer?"制海权":layerNames[(int)layer]),Gold,20);
            if(Chip(532,536,229,61,"恢复原貌",Slate,Paper,"layer:off"))ApplyLayer(AtlasMode.Off);
            if(Chip(782,536,332,61,"显示"+layerNames[n]+"地图",Teal,Mint,"layer:go"))ApplyLayer(selectedMap);
        }
        void HostPanel(Entry e){
            var v=hostWar;bool active=CampaignLive;
            Panorama(e,8,200,true);
            Plaque(38,26,385,active?v.Name+" · "+v.Phase:"远征入侵 · "+e.Name,21,Gold);
            if(Chip(871,28,220,49,"查看战争前线",Teal,Mint,"host:front")){selectedMap=AtlasMode.Border;ApplyLayer(selectedMap);}
            if(active){
                int defenders=states.TryGetValue(v.Target,out var side)?side.Army.Total:0;
                int attackers=states.TryGetValue(v.Invader,out var challenger)?challenger.Army.Total:0;
                Plaque(40,137,329,"战略目标 · "+v.GoalName,4,Paper);
                PrintAt(30,226,534,45,v.Name+"   "+attackers+" 名战士",Gold,21);
                PrintAt(574,226,528,45,SideName(v.Target)+"   "+defenders+" 名战士",Mint,21,true);
                Meter(36,282,1060,attackers,attackers+defenders,Gold);
                Block(new Rect(20,319,1096,156),Sea);
                PrintAt(48,337,1027,44,"远征第 "+Math.Max(1,clock-v.Start+1)+" 轮   ·   增援 "+v.Wave+" 批   ·   已到 "+v.Sent+" / "+v.Budget+" 人    ·    兵力峰值 "+v.Peak,Paper,17);
                PrintAt(48,403,1034,44,"远征军存活 "+v.Alive+" / "+v.Legion.Count+"    墙损 "+v.Damage+"   ·   破口 "+v.Breaks+" 处   ·   防守方城市 "+v.BaseCities+" → "+(side?.K.cities.Count??0),Mint,17);
                if(Chip(24,503,344,61,"前往据点",Slate,Paper,"host:base"))VisitSite(v.HX,v.HY,v.Name+" · 登陆场",null);
                if(Chip(386,503,358,61,"观看主战场",Teal,Gold,"host:watch")){
                    var front=Hotspot(v);
                    VisitSite(front?.X??v.X,front?.Y??v.Y,v.Name+" · "+v.GoalName,front);
                }
                if(Chip(761,503,351,61,"查看战报",Slate,Paper,"host:report")){FileReport(v.Name+" · "+v.GoalName,v.Phase+"    增援 "+v.Wave+" 批    已到 "+v.Sent+" / "+v.Budget+" 人    破口 "+v.Breaks+" 处",
                        v.Start,clock,v.X,v.Y,0,v.Invader);GoDesk(28);}
                PrintAt(24,588,1088,42,"兵力按全国统计，增援含定居者",Muted,15,true);
                return;
            }
            if(v!=null)Plaque(38,137,761,"上次战役 · "+v.Phase+"   投入 "+v.Sent+" 人   破口 "+v.Breaks+" 处",17,Paper);
            if(MenuTile(18,224,539,"荒野建国","选择同岛无主地，不割让现有城市",15,"host:new",!coastMode?Teal:Slate))coastMode=false;
            if(MenuTile(572,224,546,"边城起事","将选中的非首都城市转交给新敌国",4,"host:revolt",coastMode?Teal:Slate))coastMode=true;
            for(int i=0;i<3;i++){
                int amount=AtlasRules.ArmySize(e.K.getPopulationPeople(),e.Army.Total,i);
                if(Chip(19+i*371,346,355,54,dangerNames[i]+" · "+amount+" 人",i==intensity?Teal:Slate,i==intensity?Gold:Paper,"host:"+i))intensity=i;
            }
            PrintAt(32,423,1070,39,"兽人继承目标国科技。攻占目标或停战，增援结束。",Paper,17,true);
            PrintAt(36,470,1068,39,coastMode?"边城将归敌国。点两次城内空地确认，点提示条取消。":"在同岛无主地连点两次建国宣战，点提示条取消。",Gold,17,true);
            if(Chip(357,533,422,58,"选择落点  ·  进攻 "+e.Name,Teal,Gold,"host:place"))PickLanding(e);
            PrintAt(33,600,1070,38,expeditionNote,Muted,15,true);
        }
    }
}