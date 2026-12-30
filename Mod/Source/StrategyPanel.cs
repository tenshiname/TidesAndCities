using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void StrategyPanel(Entry e){
            var p=e.R.Council;var op=e.R.Expedition;
            bool sea=p.Aim==WarAim.Beachhead&&op!=null;
            Entry foe;states.TryGetValue(p.Enemy,out foe);
            var goal=CouncilCity(foe??e,p.Target);
            string label=!e.War?"和平时期":sea?op.Label:p.Label;
            Emblem(29,7,42,0);
            PrintAt(82,7,406,40,"国家战略    /    "+label,Gold,21);
            Block(new Rect(18,62,1100,146),Sea);
            PrintAt(42,76,232,32,"出发地",Muted,16);
            PrintAt(396,76,316,32,"主战线",Muted,16);
            PrintAt(818,76,264,32,p.Second>0&&p.Aim==WarAim.Relief?"次线告警":"预备队防区",Muted,16);
            if(CouncilCity(e,p.Base)!=null){
                if(Chip(42,111,265,40,TownName(e,p.Base),Slate,Mint,"strategy:base"))OpenTown(e,p.Base,18);
            }else PrintAt(42,111,265,40,"各城驻地",Paper,19);
            PrintAt(315,111,64,40,"▶",Gold,20,true);
            PrintAt(396,111,409,40,goal==null?"暂无目标":(foe==null?"本土":foe.Name)+" · "+goal.name,Gold,21);
            if(CouncilCity(e,p.Guard)!=null){
                if(Chip(818,111,266,40,TownName(e,p.Guard),Slate,Mint,"strategy:guard"))OpenTown(e,p.Guard,4);
            }else PrintAt(818,111,266,40,"留守本土",Mint,20);
            var engagement=MainBattle(e.R.Owner);
            PrintAt(42,160,1014,33,engagement!=null?"战线士气   "+SideName(engagement.A)+" "+engagement.Left.Label+" "+engagement.Left.Morale+
                "    /    "+SideName(engagement.B)+" "+engagement.Right.Label+" "+engagement.Right.Morale+"      预备 "+engagement.Reserves+" 人":!e.War?"和平时期 · 暂无调令":p.Reason??"正在评估战线",Paper,17);
            Metric(18,224,203,"陆军在册（实时）",e.Army.Total+" 人",Paper);
            Metric(239,224,203,sea?"远征队":"主力编入", (sea?op.Soldiers.Count:p.Column.Count)+" 人",Gold);
            Metric(460,224,203,"预备（调度时）",p.Reserve+" 人",Mint);
            Metric(681,224,203,sea?"护航舰 / 敌舰":"主力抵达",sea?p.Escorts+" / "+p.Hostiles:p.Ready+" 人",Paper);
            Metric(902,224,216,"本土威胁",p.Threat>=48?"告急":p.Threat>0?"警戒":"平稳",p.Threat>0?Gold:Mint);
            Block(new Rect(18,314,622,326),Sea);
            PrintAt(42,328,510,36,"调令记录",Gold,19);
            if(p.Diary.Count==0)PrintAt(42,389,560,34,"尚无调令",Muted,17);
            for(int i=0;i<p.Diary.Count;i++){
                int y=375+i*50;
                Block(new Rect(35,y,588,43),i==0?Teal:Ink);
                PrintAt(50,y+2,552,38,p.Diary[i],i==0?Gold:Paper,17);
            }
            Block(new Rect(656,314,462,326),Sea);
            PrintAt(682,328,170,36,"陆海协同",Gold,19);
            if(Chip(887,326,207,41,CampaignLive?"远征战况":"入侵推演",Slate,Gold,"strategy:host"))GoDesk(31);
            PrintAt(682,385,402,34,op==null?"暂无登陆行动":op.Label+"    "+op.Soldiers.Count+" 人",Paper,18);
            PrintAt(682,430,405,36,op==null?"目标港口优先封锁":"附近护航 "+p.Escorts+" 艘    敌舰 "+p.Hostiles+" 艘",Mint,17);
            PrintAt(682,478,405,36,op==null?"本土遭围时优先回防":op.Stage==BeachStage.Muster?
                (Strategy.Launch(p.Escorts,p.Hostiles)?"护航就位 · 等待登船":"等待护航 · 暂缓出航"):"登陆行动由舰队自动掩护",Paper,16);
            if(Chip(677,562,196,50,"制海权",Teal,Mint))Navigate(11);
            if(Chip(891,562,202,50,"海战实况",Slate,Gold)){focusWar=-1;Navigate(12);}
        }
    }
}
