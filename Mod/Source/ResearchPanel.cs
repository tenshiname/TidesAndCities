using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        int focus=-1;
        readonly List<int> route=new List<int>(60);
        static readonly string[] Phase={"立项","试验","推广","掌握"};
        static readonly string[] Trial={"供给充足时，每15轮多产1造船点","提升舰级设计预算","缩短居民活动间隔","每轮研究产出 +1","提高工人施工加速概率","提高船台额外施工概率"};
        static readonly string[] Daily={"恢复1点生命","造船点 +2","恢复1点生命","造船点 +4","提供5轮授课","提供6轮授课","恢复1点生命","造船点 +8","提供9轮授课","造船点 +10"};
        static string Benefit(int node)
        {
            int lv=node/6+1;
            switch(node%6)
            {
                case 0:return "有粮时，生产分支每15轮合计额外提供 "+(lv*3)+" 造船点。";
                case 1:return "解锁 "+Works.Names[lv]+"。设计预算累计 +"+(lv*14)+(lv%3==0?"，船坞基础等级升至 "+(1+lv/3)+"。":"。");
                case 2:return "城市推广后新增 "+Leisure[lv-1]+"："+Daily[lv-1]+"。";
                case 3:return "知识分支每轮累计贡献 "+(lv*3)+" 研究点。人口与授课另计。";
                case 4:return lv==1?"城市遇险时显示警戒标记。下一级开始修筑城墙。":
                    (lv==2?"开放居民筑墙。":"")+"墙段升级后耐久 "+(18+12*lv)+(lv==10?"，脱战后逐段自修。":"。");
                default:
                    string names="";
                    foreach(var h in Yard.Hulls)if(h.Era==lv)names+=(names==""?"":"、")+h.Type;
                    return (lv==6?"开启国家舰级设计。":"")+"新船型："+names+"。";
            }
        }
        void ResearchPanel()
        {
                var e=current[selected];var r=e.R;
                bool port=e.Ports.Count>0;
                int known=0;foreach(int l in r.Tech)known+=l;
                if(heritagePage){HeritagePanel(e,port);return;}
                if(industry){
                    Emblem(22,5,44,3);
                    PrintAt(80,6,335,42,"产业与国策",Gold,20);
                    if(Chip(632,6,155,40,"农工人口",Slate,Paper))GoDesk(22);
                    if(Chip(796,6,155,40,"经济贸易",Slate,Paper))GoDesk(23);
                    if(Chip(960,6,155,40,"战争后勤",Teal,Mint))GoDesk(18);
                    IndustryPanel(e,port);return;
                }
                PrintAt(422,7,207,39,"已掌握  "+known+" / 60",Mint,16,true);
                if(focus<0)focus=r.Goal>=0?r.Goal:r.Research>=0?r.Research:0;
                route.Clear();Knowledge.Route(r.Tech,focus,route);
                for(int i=0;i<6;i++)
                {
                    Emblem(86+121*i,60,28,branchArt[i]);
                    PrintAt(116+121*i,58,88,32,Knowledge.Branches[i],Paper,14,true);
                }
                for(int n=0;n<60;n++)
                {
                    int col=n%6,row=n/6,x=86+121*col,y=96+44*row;
                    if(col==0)PrintAt(10,y,70,38,Knowledge.Ages[row],Muted,14,true);
                    bool learned=Knowledge.Has(r.Tech,n),available=Knowledge.CanStart(r.Tech,n)&&(port||col!=5);
                    bool hot=r.Research==n;
                    if(n==focus)Block(new Rect(x-2,y-2,120,42),Paper);
                    if(Chip(x,y,116,38,Knowledge.Topics[n],hot?new Color(.45f,.31f,.11f):learned?Teal:available?Active:Slate,
                        hot?Gold:learned?Mint:available?Paper:Muted))focus=n;
                    if(route.Contains(n))Block(new Rect(x,y,3,38),Gold);
                    if(r.Contact.Notes[col]?.Topic==n&&r.Contact.Notes[col].Available>0)Block(new Rect(x+5,y+4,6,6),Mint);
                    if(n==r.Goal)Block(new Rect(x+108,y+3,5,5),Gold);
                    if(!learned&&r.WorkDone(n)>0)Block(new Rect(x,y+35,116f*r.WorkDone(n)/Knowledge.Cost(n),3),Mint);
                }
                PrintAt(20,535,790,26,"青绿  已掌握      亮白  可研      灰色  待解锁      金边  所选路线      金点  国家目标      绿点  外来经验",Muted,13);
                Block(new Rect(18,568,789,68),Slate);
                if(r.Research>=0)
                {
                    int n=r.Research,remain=Knowledge.Cost(n)-r.Progress;
                    string eta=r.Rate<=0?"":(remain/(60f*r.Rate)).ToString("0.0")+" 年";
                    PrintAt(32,573,754,26,"在研   "+Knowledge.Topics[n]+"    "+r.Progress+" / "+Knowledge.Cost(n)+"    +"+r.Rate+" / 轮    "+(eta==""?"":"预计还需 "+eta),Gold,15);
                    PrintAt(32,600,758,25,r.Motive+(r.ForeignRate>0?"   · 外来 +"+r.ForeignRate:"")+(r.Shared?"   · 同文化传授":"")+(r.Frontier?"   · 上代未满四项，效率减半":"")+
                        (r.Goal<0?"   /   AI 自主":"   /   目标："+Knowledge.Topics[r.Goal]+(!port&&r.Goal%6==5?"（等待港口）":"")),Paper);
                    Block(new Rect(18,632,789f*r.Progress/Knowledge.Cost(n),4),Mint);
                }
                else PrintAt(32,582,745,36,known==60?"全部科技已掌握":!port&&known==50?"陆地科技已完成。建成码头后将继续航海研究。":"下一轮选择课题",Mint);
                DrawDetail(e,r,port);
        }
        void DrawDetail(Entry e,Realm r,bool port)
        {
            const int x=844,w=262;
            int n=focus,work=r.WorkDone(n),cost=Knowledge.Cost(n);
            bool learned=Knowledge.Has(r.Tech,n);
            Block(new Rect(826,60,296,576),Sea);
            PrintAt(x,72,w,26,Knowledge.Ages[n/6]+"   /   "+Knowledge.Branches[n%6],Mint);
            PrintAt(x,101,w,33,Knowledge.Topics[n],Gold,21);
            PrintAt(x,139,w,24,(learned?"已掌握":!port&&n%6==5?"需要码头":work>0?Phase[Knowledge.Stage(work,n)]:Knowledge.CanStart(r.Tech,n)?"可以研究":"缺少前置")+"   "+work+" / "+cost,Paper);
            Block(new Rect(x,172,w,5),Active);Block(new Rect(x,172,w*(float)work/cost,5),Mint);
            for(int i=1;i<=2;i++)Block(new Rect(x+w*i/3,169,2,11),Paper);
            PrintAt(x,187,w,24,"试验、推广、掌握  /  每阶段",Muted,13);
            PrintAt(x,210,w,26,Trial[n%6],Mint,13);
            PrintAt(x,239,w,62,Benefit(n),Paper);
            PrintAt(x,306,w,25,"前置科技",Muted,13);
            int y=335;
            foreach(int p in Knowledge.Prerequisites[n])
            {
                bool has=Knowledge.Has(r.Tech,p);
                if(Chip(x,y,w,27,(has?"已学   ":"待研   ")+Knowledge.Topics[p],has?Teal:Slate,has?Mint:Paper))focus=p;
                y+=30;
            }
            if(y==335)PrintAt(x,y,w,28,"基础知识，无前置",Paper);
            PrintAt(x,426,w,24,learned?"已掌握":("含前置还需 "+route.Count+" 项"+(Knowledge.Frontier(r.Tech,n)?"  ·  上代不足四项":"")),Gold,13);
            if(!learned&&r.Goal!=n&&Chip(x,456,w,32,"设为目标 · 自动补齐前置",Teal,Mint))
            {r.Direct(n);SaveStudy(e);}
            if(Chip(x,496,w,30,r.Goal<0?"当前由 AI 自主研究":"取消目标 · 恢复 AI",Slate,Paper)&&r.Goal>=0)
            {r.Direct(-1);SaveStudy(e);}
            PrintAt(x,535,w,26,"本国研究时长   /   保留已投入进度",Muted,13);
            for(int i=0;i<3;i++)
            {
                int value=1<<i;
                if(Chip(x+i*89,566,84,31,i==0?"长局 ×1":i==1?"史诗 ×2":"千秋 ×4",r.Pace==value?Teal:Slate,r.Pace==value?Mint:Paper))
                {r.Pace=value;SaveStudy(e);}
            }
            if(Chip(x,604,w,25,"将此时长同步到现有各国",Slate,Paper))
                foreach(var other in current)if(other.Error==null&&other.R.Pace!=r.Pace){other.R.Pace=r.Pace;SaveStudy(other);}
        }
        static void SaveStudy(Entry e)
        {
            if(!Config.worldLoading&&e.K!=null&&ReferenceEquals(e.Data,e.K.data))e.K.data.set(Realm.DataKey,e.R.Save());
        }
    }
}
