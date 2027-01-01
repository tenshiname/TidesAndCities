using System;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        struct Impact {
            public long From,To,Id;
            public int Hp;
            public string Weapon;
            public Front Field;
        }
        Impact BeforeImpact(Actor a,long side,long source,string weapon){
            if(side<0||a.kingdom==null||!a.is_profession_warrior||side==a.kingdom.id||a.current_tile==null||!Live(a))return default;
            var t=a.current_tile;long nation=a.kingdom.id,id=a.getID();
            return new Impact{Hp=a.getHealth(),From=side,To=nation,Id=id,Weapon=weapon,
                Field=diary.Hit(clock,side,nation,-1,t.x,t.y,source,id,0,false)};
        }
        static void AfterWeapon(BaseSimObject __instance,Impact __state){
            if(live==null||__state.Hp<=0||!(__instance is Actor a))return;
            int now=a.isAlive()?Math.Max(0,a.getHealth()):0;
            int loss=__state.Hp-now;if(loss<=0)return;
            __state.Field?.Loss(__state.To,__state.Id,loss,now==0,__state.Weapon);
            // A siege is a separate view of nearby fighting, not another death in the war total.
            var tile=a.current_tile;if(tile==null)return;
            Front closest=null;int best=21*21;
            foreach(var f in live.diary.Active){
                if(!f.Siege||!(f.A==__state.From&&f.B==__state.To||f.B==__state.From&&f.A==__state.To))continue;
                int dx=f.X-tile.x,dy=f.Y-tile.y,d=dx*dx+dy*dy;
                if(d>=best)continue;
                closest=f;best=d;
            }
            closest?.Loss(__state.To,__state.Id,loss,now==0,__state.Weapon);
        }
        BattleSheet Sheet(Front f){
            string Line(string name,Casualties n)=>name+"     阵亡 "+n.Killed+"     负伤 "+n.Wounded+"     损失生命 "+n.Damage;
            return new BattleSheet{Title=FrontName(f),Start=f.First,End=f.Last,Summary=Totals(f),A=f.LossA.Total,B=f.LossB.Total,
                Left=Line(f.NameA,f.LossA),Right=Line(f.NameB,f.LossB),
                Detail=(f.Siege?"城防损伤 "+f.Damage+(f.FirstGap<0?"":"    第 "+f.FirstGap+" 轮破城"):"迂回 "+f.Flanks+"    撤离 "+f.Retreats)+"     枪击 "+f.Fire+"    重火力命中 "+f.Shells,
                Last=(f.Recent??"尚未记录人员伤亡")+"    ·    本场受伤去重，阵亡后移出负伤数"};
        }
        BattleSheet Sheet(Engagement b){
            string left=b.NameA??SideName(b.SideA),right=b.NameB??SideName(b.SideB);
            return new BattleSheet{Title=left+" 与 "+right+" 海战",Start=b.Start,End=b.Last,
                Summary=SeaTotals(b),A=b.LostA,B=b.LostB,
                Left=left+"    沉没 "+b.LostA+" 艘",Right=right+"    沉没 "+b.LostB+" 艘",
                Detail="命中率 "+(b.Shots>0?Math.Min(100,100*b.Hits/b.Shots)+"%":"—")+"    其他参战国沉没 "+(b.Sunk-b.LostA-b.LostB)+" 艘",
                Last=b.Latest??"未记录交火细节"};
        }
        BattleSheet filedSheet;
        BattleSheet Lookup(int id){
            if(id>0){var f=diary.Active.Find(x=>x.Id==id);if(f!=null)return Sheet(f);}
            if(id<0){var b=actions.Active.Find(x=>x.Id==-id);if(b!=null)return Sheet(b);}
            return id==0?null:diary.Lines.Find(n=>n.Action==id&&n.Sheet!=null)?.Sheet;
        }
        void LossBars(BattleSheet s){
            void Row(int y,int value,string text,Color ink){
                PrintAt(55,y,1010,38,text,ink,18);
                Block(new Rect(56,y+42,982,9),Slate);
                if(value>0)Block(new Rect(56,y+42,982f*value/Math.Max(1,Math.Max(s.A,s.B)),9),ink);
            }
            Row(278,s.A,"甲   "+s.Left,Gold);Row(345,s.B,"乙   "+s.Right,Mint);
            PrintAt(55,411,1022,44,s.Detail,Paper,18);
            PrintAt(55,461,1022,42,s.Last,Muted,16);
        }
    }
}
