using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        bool heritagePage;
        int atlas=-1,artFocus=-1;
        long inspected=-1;
        readonly Heritage[] catalogue=new Heritage[4];
        static readonly Color[] Banners={new Color(.45f,.79f,1),new Color(.52f,.91f,.62f),new Color(1,.71f,.34f),new Color(1,.53f,.4f),new Color(.84f,.67f,1)};
        static readonly string[] Identity={"联城调拨   /   大学授课   /   商船护航","林圃育材   /   活墙再生   /   月影隐航","工坊锻造   /   城门抗冲击   /   重甲舰队","破城回收   /   战时动员   /   近战突袭","本族独立传承   /   三支技艺交融"};
        static int ArtX(int node){return 28+node%3*231;}
        static int ArtY(int node){return 180+node/3*81;}
        static bool Ancestor(Heritage h,int n,int parent)
        {
            if(n<parent)return false;
            return n==parent||Ancestor(h,n-3,parent)||Ancestor(h,h.At(n).Cross,parent);
        }
        void BranchLine(int start,int end,Color tint)
        {
            if(start<0)return;
            int x=ArtX(start)+101,y=ArtY(start)+61,dx=ArtX(end)+101,dy=ArtY(end);
            if(y>dy){Block(new Rect(x,dy+30,dx-x,2),tint);return;}
            Block(new Rect(x,y,2,10),tint);
            if(dx!=x)Block(new Rect(Math.Min(x,dx),y+9,Math.Abs(x-dx)+2,2),tint);
            Block(new Rect(dx,y+9,2,dy-y-9),tint);
            Block(new Rect(dx-2,dy-4,6,3),tint);
        }
        void HeritagePanel(Entry e,bool port)
        {
            var r=e.R;
            if(inspected!=r.Owner){inspected=r.Owner;atlas=-1;artFocus=-1;}
            if(r.Lineage.Family<0){PrintAt(26,75,1060,48,"正在识别建国城市的居民。",Gold);return;}
            if(atlas==r.Lineage.Family)atlas=-1;
            bool preview=atlas>=0;
            if(preview&&catalogue[atlas]==null){catalogue[atlas]=new Heritage();catalogue[atlas].Found(Heritage.Models[atlas]);}
            var h=preview?catalogue[atlas]:r.Lineage;
            Color tint=Banners[h.Family];
            if(artFocus<0)artFocus=h.Target>=0?h.Target:h.Active>=0?h.Active:0;
            int count=0;
            for(int i=0;i<15;i++)if(h.Done(i))count++;
            Block(new Rect(18,58,1104,61),Sea);
            Block(new Rect(18,58,4,61),tint);
            string origin=h.Family==4?"百族 · "+h.Founder:Heritage.Peoples[h.Family];
            PrintAt(35,60,425,31,origin+"   /   "+Heritage.Titles[h.Family],tint,19);
            PrintAt(35,89,510,24,Identity[h.Family],Paper,13);
            PrintAt(580,74,76,28,"族谱预览",Muted,13);
            for(int i=0;i<4;i++)
            {
                if(Chip(654+i*86,73,80,30,Heritage.Peoples[i],h.Family==i?Active:Slate,Banners[i]))
                {atlas=i;artFocus=-1;return;}
            }
            if(Chip(998,73,108,30,"回到本国",preview?Teal:Slate,Mint)){atlas=-1;artFocus=-1;return;}
            for(int lane=0;lane<3;lane++)
            {
                int x=ArtX(lane);
                PrintAt(x,126,203,27,Heritage.Colleges[h.School[lane]*3+lane],Banners[h.School[lane]],16,true);
                PrintAt(x,151,203,22,preview?"谱系 "+(lane+1):(lane==0?"工坊与交易":lane==1?"学艺与筑防":"离港与交战")+"   实践 "+h.Practice[lane]+"/60",Muted,12,true);
            }
            for(int pass=0;pass<2;pass++)for(int i=0;i<15;i++)
            {
                bool path=Ancestor(h,artFocus,i);
                if(path!=(pass==1))continue;
                Color line=path?tint:Active;
                BranchLine(i-3,i,line);BranchLine(h.At(i).Cross,i,line);
            }
            for(int i=0;i<15;i++)
            {
                int x=ArtX(i),y=ArtY(i);
                var a=h.At(i);
                bool done=h.Done(i),hot=i==h.Active,ready=!preview&&h.Ready(i,r.Tech,port);
                if(i==artFocus)Block(new Rect(x-2,y-2,207,65),tint);

                if(Chip(x,y,203,61,"",done?Teal:hot?new Color(.38f,.27f,.13f):Slate,Paper)){artFocus=i;return;}
                if(Ancestor(h,artFocus,i))Block(new Rect(x,y,3,61),tint);
                PrintAt(x+10,y+4,140,26,a.Name,done?Mint:hot?Gold:Paper,16);
                string flag=preview?"":h.Target==i?"目标":done?"已学":hot?"在研":ready?"可研":i%3==2&&!port?"待港":"未开";
                PrintAt(x+150,y+4,50,26,flag,done?Mint:hot||h.Target==i?Gold:ready?Paper:Muted,12,true);
                PrintAt(x+10,y+30,187,24,Knowledge.Ages[a.Gate/6]+"  ·  "+Knowledge.Topics[a.Gate],Muted,12);
                if(h.Work[i]>0)Block(new Rect(x,y+58,203f*h.Work[i]/Heritage.Cost(i),3),done?Mint:Gold);
            }
            Block(new Rect(724,130,398,508),Sea);
            int n=artFocus;
            var art=h.At(n);
            PrintAt(744,144,360,25,preview?"族谱预览  /  不改变当前国家":("本国传承   "+count+" / 15     "+(port?"临海":"内陆")+"    "+(e.War?"战争":"和平")),tint);
            PrintAt(744,178,360,34,art.Name,Gold,22);
            PrintAt(744,216,350,53,art.Effect,Paper,15);
            int cost=Heritage.Cost(n);
            PrintAt(744,276,350,24,preview?"基础投入   "+cost:"投入   "+h.Work[n]+" / "+cost+(h.Active==n?"    +"+h.LastRate+" / 轮":""),tint);
            Block(new Rect(744,309,354,5),Active);
            if(h.Work[n]>0)Block(new Rect(744,309,354f*h.Work[n]/cost,5),tint);
            PrintAt(744,326,350,25,"通用前置"+(n%3==2?"   /   另需有效港口":""),Muted,13);
            bool learned=!preview&&Knowledge.Has(r.Tech,art.Gate);
            if(Chip(744,355,354,32,Knowledge.Topics[art.Gate]+(preview?"":learned?"   已掌握":"   查看路线 →"),learned?Teal:Slate,learned?Mint:Paper)&&!preview)
            {Navigate(1);focus=art.Gate;}
            PrintAt(744,396,350,24,"传承前置",Muted,13);
            for(int j=0;j<2;j++)
            {
                int prereq=j==0?n-3:art.Cross;
                if(prereq<0)continue;
                if(Chip(744+180*j,426,174,31,h.At(prereq).Name,h.Done(prereq)?Teal:Slate,h.Done(prereq)?Mint:Paper))
                {artFocus=prereq;return;}
            }
            if(n<3&&art.Cross<0)PrintAt(744,427,350,27,"始源技艺，无传承前置",Paper);
            if(!preview)
            {
                if(!h.Done(n)&&n!=h.Target&&Chip(744,473,354,34,"指定目标 · 按前置顺序研习",Teal,Mint))
                {h.Aim(n);SaveStudy(e);}
                if(h.Target>=0&&Chip(744,515,354,32,"撤销目标   /   "+h.At(h.Target).Name,Slate,Gold))
                {h.Aim(-1);SaveStudy(e);}
                PrintAt(744,555,354,67,"实践使研习速度翻倍。\n优先补齐前置，危机与手选课题除外。",Muted,13);
            }
            else PrintAt(744,476,354,70,"回到本国后可选研究目标",Muted);
            Block(new Rect(28,582,665,54),Sea);
            string currentArt=h.Active<0?(count==15?"传承已完备":"等待通用科技或港口"):h.At(h.Active).Name;
            PrintAt(42,593,645,32,preview?"图鉴模式   /   高亮为选中技术的前置路线":
                "在研   "+currentArt+"     /     "+(h.Target<0?"AI 自主选择":"目标   "+h.At(h.Target).Name)+(h.Target>=0&&h.Target%3==2&&!port?" · 等待港口":""),tint,15);
        }
    }
}
