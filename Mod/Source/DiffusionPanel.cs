using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void DiffusionPanel(Entry e){
            var r=e.R;var book=r.Contact;
            int friends=0;
            foreach(var p in book.Partners)if(p.Visits>=2&&r.Tick-p.Last<=600)friends++;
            PrintAt(418,7,218,39,"吸收 "+book.Applied+" 点",Mint,15,true);
            Block(new Rect(18,62,1100,74),Sea);
            PrintAt(37,65,1048,33,book.Last,Gold,17);
            string currentTopic=r.Research<0?"正在选择研究方向":"在研  "+Knowledge.Topics[r.Research];
            string sharing=r.Shared?"同文化传授中，保留外来经验":r.ForeignRate>0?"本轮外来经验 +"+r.ForeignRate:"等待匹配的研究课题";
            PrintAt(37,99,1050,29,currentTopic+"     "+sharing+"     伙伴 "+friends+" 国   研习 "+book.Classes+" 次"+"      跨国贸易 "+book.Encounters+" 笔",Paper,15);
            PrintAt(40,145,160,27,"研究分支",Muted,15);
            PrintAt(204,145,185,27,"研究课题",Muted,15);
            PrintAt(400,145,346,27,"最近来源 / 传入途径",Muted,15);
            PrintAt(760,145,160,27,"待用 / 已用",Muted,15,true);
            PrintAt(930,145,175,27,"当前状态",Muted,15,true);
            for(int b=0;b<6;b++){
                var n=book.Notes[b];int y=178+b*61;
                Block(new Rect(18,y,1100,55),n!=null&&n.Topic==r.Research?Teal:Sea);
                Emblem(30,y+10,32,branchArt[b]);
                PrintAt(68,y+8,129,38,Knowledge.Branches[b],Paper,16);
                if(n==null){
                    PrintAt(204,y+8,390,38,r.Tech[b]>=10?"本分支已全部掌握":"尚无外来经验",Muted,15);continue;
                }
                if(Chip(201,y+8,172,39,Knowledge.Topics[n.Topic],Slate,Mint)){
                    focus=n.Topic;Navigate(1);
                }
                string origin=states.TryGetValue(n.Source,out var partner)?partner.Name:
                    string.IsNullOrEmpty(n.Place)?"原属国 "+n.Source:n.Place;
                string people=n.Family<0?"":Heritage.Peoples[n.Family];
                PrintAt(400,y+1,355,26,origin+"   "+people,Paper,15);
                PrintAt(400,y+27,355,24,Diffusion.Sources[(int)n.Kind]+
                    (n.Place!=""&&n.Place!=origin?"  ·  "+n.Place:""),Muted,14);
                PrintAt(760,y+7,160,40,n.Available+" / "+n.Applied,Gold,16,true);
                string state=n.Available==0?"已用完":b==5&&e.Ports.Count==0?"等待码头":
                    !Knowledge.CanStart(r.Tech,n.Topic)?"等待前置":n.Topic!=r.Research?"待研究":r.Shared?"同文化优先":
                    r.ForeignRate>0?"研习中":"等待研究余量";
                PrintAt(930,y+7,175,40,state,Paper,15,true);
            }
            Block(new Rect(18,554,1100,88),Sea);
            PrintAt(37,561,1050,32,"异文化商货交付、移民落户、攻破城防或接管城镇时，可学到对方掌握的技术。学堂能帮助研习。",Paper,15);
            PrintAt(37,599,1050,29,"外来经验上限 1/8 · 不含种族传承",Muted,15);
        }
    }
}
