using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        bool industry;
        int cityPage;
        long pageOwner=-1;
        Texture2D ShopIcon(int tier){return Sign(16+tier).texture;}
        void IndustryPanel(Entry e,bool coast)
        {
            Realm r=e.R;
            if(pageOwner!=r.Owner){cityPage=0;pageOwner=r.Owner;}
            Block(new Rect(18,60,524,575),Sea);Block(new Rect(556,60,566,575),Sea);
            PrintAt(36,72,175,28,"01    社会制度",Gold,18);
            PrintAt(213,72,160,28,r.Edict<0?r.Mandate:"手动指定",Muted,14);
            if(Chip(378,73,146,28,r.Edict<0?"AI 自治中":"恢复 AI 自治",r.Edict<0?Teal:Slate,Mint)&&r.Edict>=0)
            {r.Edict=-1;r.Review=0;r.Mandate="待议";SaveStudy(e);}
            for(int i=0;i<3;i++)
            {
                bool now=r.Law==i;
                if(Chip(36+165*i,113,158,34,Realm.Laws[i]+(now?(r.Edict<0?" · AI":" · 指定"):""),now?Teal:Slate,now?Mint:Paper))
                {r.Law=r.Edict=i;SaveStudy(e);}
            }
            PrintAt(36,152,488,28,Realm.LawText[r.Law],Mint,14);
            PrintAt(36,194,116,28,"城市工坊",Gold,18);
            var selectedShop=r.Shops.Find(s=>s.City==civicTown&&s.X>=0&&!s.Relocating);
            if(selectedShop!=null&&Chip(157,189,103,36,"去工坊",Teal,Mint,"shop:locate"))
                VisitSite(selectedShop.X,selectedShop.Y,TownName(e,civicTown)+" · "+Works.Names[selectedShop.Tier],null);
            PrintAt(264,194,264,28,"木材   →   坯料   →   器件",Paper,15);
            for(int i=1;i<=10;i++)
            {
                int x=36+(i-1)*49;
                Picture(new Rect(x+6,230,32,44),ShopIcon(i));
                if(i>r.Tech[1])Block(new Rect(x+6,230,32,44),new Color(.05f,.1f,.15f,.68f));
                Block(new Rect(x,278,44,2),i<=r.Tech[1]?Mint:Slate);
            }
            PrintAt(36,287,490,26,r.Tech[1]==0?"先掌握打制石器。":"工艺上限  ·  "+Works.Names[r.Tech[1]]+"      每级消耗 1 木，居民到场施工",Muted,14);
            int pages=Math.Max(1,(r.Shops.Count+2)/3);
            cityPage=Math.Max(0,Math.Min(pages-1,cityPage));
            for(int j=0;j<3;j++)
            {
                int index=cityPage*3+j;if(index>=r.Shops.Count)break;
                var b=r.Shops[index];int y=322+83*j;
                if(Chip(36,y,488,76,"",b.City==civicTown?Teal:Slate,Paper,"shop:"+b.City))OpenTown(e,b.City,22);
                Picture(new Rect(48,y+5,48,66),ShopIcon(b.Tier));
                PrintAt(104,y+3,213,24,TownName(e,b.City)+"  /  "+Works.Names[b.Tier],Paper,15);
                PrintAt(317,y+3,204,24,b.Status,Gold,14);
                PrintAt(104,y+26,415,22,"坯料 "+b.Blanks+"      器件 "+b.Parts+"/"+b.Limit()+"      累产 "+b.Made+"      消耗 "+b.Spent,Mint,13);
                PrintAt(104,y+48,415,22,(b.X<0?"尚未选址":"地块 "+b.X+", "+b.Y)+"      耗木 "+b.Timber+
                    (b.Tier<r.Tech[1]?"      升级 "+b.Build+"/"+b.RequiredVisits(r):"      已达上限")+
                    (b.Received+b.Sent>0?"    入 "+b.Received+" 出 "+b.Sent:""),Muted,13);
            }
            if(Chip(36,584,68,30,"上一页",Slate,Paper))cityPage=(cityPage+pages-1)%pages;
            if(Chip(456,584,68,30,"下一页",Slate,Paper))cityPage=(cityPage+1)%pages;
            PrintAt(116,584,328,30,"城市账本    "+(cityPage+1)+" / "+pages,Muted,14,true);

            PrintAt(576,72,298,28,"03    国家特色技术",Gold,18);
            PrintAt(854,72,251,28,"每代三选一，定型后保留",Mint,14);
            PrintAt(576,108,530,24,"工坊与知识同达该时代后，每 "+(r.Has(Art.Assembly)?45:60)+" 轮最多投入 1 件，城内至少留 1 件。",Paper,13);
            int open=r.FirstOpen();
            for(int row=0;row<3;row++)
            {
                int y=141+150*row,level=Realm.Required[row],choice=r.Choice(row,coast);
                bool done=r.Licensed[row]>=0;
                string status=done?"已定型":row!=open?"等待上代":r.Tech[3]<level?"等候知识":!r.Shops.Exists(z=>z.Tier>=level&&z.X>=0&&!z.Relocating)?"等候工坊":
                    choice==2&&(!coast||r.Tech[5]<level)?"需港口与同代航海":"等待试制";
                PrintAt(576,y,376,26,Knowledge.Ages[level-1]+"    "+r.Trials[row]+" / "+Realm.Price[row]+"     "+status,done?Mint:Gold,15);
                if(!done&&Chip(964,y,139,25,r.Pledge[row]<0?"AI 择优":"还给 AI",Slate,Paper))
                {r.Pledge[row]=-1;SaveStudy(e);}
                for(int k=0;k<3;k++)
                {
                    int id=row*3+k,x=576+k*178;
                    bool active=choice==k;
                    Block(new Rect(x,y+34,172,85),active?Teal:Slate);
                    if(Chip(x,y+34,172,32,(active?done?"已定 · ":r.Pledge[row]<0?"AI · ":"选定 · ":"")+Realm.Patents[id],
                        active?Teal:Slate,active?Mint:done?Muted:Paper)&&!done)
                    {r.Pledge[row]=k;SaveStudy(e);}
                    PrintAt(x+5,y+66,162,47,Realm.PatentText[id],active?Paper:Muted,13,true);
                    if(active)Block(new Rect(x,y+117,172,2),Mint);
                }
            }
            PrintAt(576,581,530,43,"定型前改选保留投入。海军试制需港口与同代航海。",Muted,13);
        }
    }
}
