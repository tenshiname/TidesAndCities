using System;
using UnityEngine;
namespace Tides.Naval
{
    internal sealed partial class TownArt
    {
        public static Sprite Errand(int kind){
            var a=new TownArt(11,11);
            a.B(1,2,9,8,line);a.B(2,1,7,9,line);a.B(0,3,11,6,line);a.B(5,0,1,1,line);
            if(kind==0){
                a.B(2,7,4,1,ice);a.B(5,6,1,1,ice);a.B(4,5,1,1,ice);a.B(3,4,1,1,ice);a.B(2,3,4,1,ice);
                a.B(7,8,2,1,glow);a.B(8,7,1,1,glow);a.B(7,6,2,1,glow);
            }else if(kind==1){
                a.B(2,5,7,1,straw);a.B(3,6,5,1,rim);a.B(4,7,3,1,straw);
                a.B(2,4,7,1,clay);a.B(3,3,5,1,board);a.B(4,2,3,1,timber);
            }else if(kind==2){
                a.B(2,4,7,3,board);a.B(3,3,5,1,timber);a.B(3,6,1,2,rim);a.B(7,6,1,2,rim);
                a.B(4,8,3,1,rim);a.B(2,6,7,1,straw);a.B(4,4,1,2,deep);a.B(6,4,1,2,deep);
            }else if(kind==3){
                a.B(1,3,9,4,blue);a.B(2,4,3,4,rim);a.B(6,4,3,4,rim);a.B(5,3,1,4,stone);
                a.B(2,6,2,1,board);a.B(7,6,2,1,board);
            }else{
                a.B(4,2,3,7,0x63cf9a);a.B(2,4,7,3,0x63cf9a);a.B(4,5,3,1,rim);a.B(5,4,1,3,rim);
            }
            return a.Make("Tides/Errand/"+kind,5,10);
        }
    }
    public sealed partial class TidesRuntime
    {
        long localPerson=-1;
        static string ActivityOf(TownLife t,long id){
            foreach(var a in t.Residents.Active){
                if(a.Staff==id)return DailyLife.Roles[a.Kind];
                if(a.Guest==id)return DailyLife.Tasks[a.Kind];
            }
            if(t.Worker==id)return "推广技术";
            if(t.Plan.Worker==id)return "施工";
            return "日常活动";
        }
        bool PersonLink(Entry e,TownLife town,long id,int x,int y){
            if(id<=0)return false;
            var unit=World.world.units.get(id);
            if(!Live(unit)||unit.city?.id!=town.City||unit.kingdom!=e.K)return false;
            if(!Chip(x,y,185,40,unit.getName(),localPerson==id?Teal:Slate,Paper,"person:"+id))return false;
            localPerson=id;return true;
        }
        void ResidentPanel(Entry e){
            var r=e.R;
            if(r.Towns.Count==0){PrintAt(48,78,1000,45,"等待居民定居",Paper,18,true);return;}
            var town=r.DistrictLife(civicTown);var d=town.Residents;
            Block(new Rect(18,62,1100,64),Sea);
            PrintAt(35,75,292,36,"正在活动   "+d.Occupied()+" 人",Mint,17);
            PrintAt(295,75,326,36,"在办 "+d.Active.Count+" / "+d.Places(town.Population,town.Level(TownLife.Urban))+
                "       累计恢复 "+d.Healing,Paper,16);
            PrintAt(620,75,477,36,d.News,Gold,16);
            PrintAt(42,136,170,29,"服务地点",Muted,15);
            PrintAt(235,136,184,29,"当班居民",Muted,15,true);
            PrintAt(444,136,184,29,"到访居民",Muted,15,true);
            PrintAt(662,136,258,29,"活动状态",Muted,15,true);
            PrintAt(961,136,131,29,"完成次数",Muted,15,true);
            for(int k=0;k<5;k++){
                var a=d.Active.Find(z=>z.Kind==k);int y=171+70*k;
                Block(new Rect(18,y,1100,62),a!=null?Teal:Sea);
                Picture(new Rect(34,y+8,43,43),Sign(40+k).texture);
                PrintAt(88,y+3,142,30,town.Plan.Tier(k)>0?CivicPlan.Names[k]:k==0?"城心营地":CivicPlan.Names[k],
                    a==null?Paper:Gold,17);
                PrintAt(88,y+30,138,26,k==0?"休息":DailyLife.Roles[k],Muted,14);
                if(a!=null){
                    if(k!=0)PersonLink(e,town,a.Staff,235,y+11);
                    else PrintAt(235,y+12,185,37,"自主休息",Muted,15,true);
                    PersonLink(e,town,a.Guest,444,y+11);
                    PrintAt(643,y+6,290,32,DailyLife.Tasks[k]+"  ·  "+(a.Work==0?"前往 / 等候":"进行中 "+a.Work+"/"+a.Duration()),Paper,16,true);
                    Meter(674,y+44,230,a.Work,a.Duration(),Gold);
                }else{
                    string state=town.Plan.Tier(k)==0&&k!=0?"尚未建成":k==1&&(r.Store(town.City)?.Food??0)<=12?
                        "保留军粮":"暂无活动";
                    PrintAt(646,y+13,290,36,state,Muted,15,true);
                }
                PrintAt(961,y+10,131,42,d.Finished[k].ToString(),Mint,19,true);
            }
            Block(new Rect(18,533,1100,106),Sea);
            var person=localPerson>0?World.world.units.get(localPerson):null;
            if(Live(person)&&person.city?.id==town.City&&person.kingdom==e.K){
                var n=d.Find(localPerson);
                string state=ActivityOf(town,localPerson);
                if(r.Forts.Exists(f=>f.Employs(localPerson)))state="修筑城防";
                if(r.Shops.Exists(s=>s.Worker==localPerson))state="工坊作业";
                PrintAt(40,543,720,37,person.getName()+"   /   "+state+"      生命 "+person.getHealth()+" / "+person.getMaxHealth()+"    "+Census.Bands[LivingBand(person)]+" · "+person.money+" 金",Gold,17);
                PrintAt(40,586,770,34,"疲劳 "+(n?.Fatigue(r.Tick)??0)+" / 100      学识 "+(n?.Learned??0)+" / 12      工作 "+(n?.Jobs??0)+" 次     幸福 "+person.getHappinessPercent()+"%   "+(person.hasHomeBuilding()?"有住所":"无住所")+"   "+(person.isHungry()?"饥饿":"不饿"),Paper,16);
                if(Chip(922,561,166,47,"跟随居民",Slate,Mint)){
                    ScrollWindow.moveAllToRightAndRemove(false);
                    SelectedUnit.clear();SelectedUnit.select(person,true);World.world.followUnit(person);
                }
            }else{
                PrintAt(43,545,1030,37,"点选当班或到访居民的名字，可看近期记录并跟随。",Paper,17);
                PrintAt(43,589,1030,32,"工作后需要休息。除休息外，双方到场并完成服务才会结算。",Muted,15);
            }
        }
    }
}
