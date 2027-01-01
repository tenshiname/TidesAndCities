using System;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly string[] tasks={"掩护后排 · 正面减伤","迎击机动部队","保持距离 · 掩护齐射","迂回攻击射手与工兵","操纵攻城器械"};
        static readonly string[] troopNames={"前卫","长兵","射击","机动","工程"};
        void ArmyPanel(Entry e){
            var r=e.Army;int age=r.Age;
            Emblem(29,7,42,4);
            PrintAt(82,7,348,39,"陆军编制   ·   "+Knowledge.Ages[age-1],Gold,20);
            PrintAt(389,7,153,39,"载具  "+e.R.Motors.Count,Paper,16);
            Block(new Rect(18,58,614,492),Sea);
            int rifles=0;
            foreach(var unit in e.Troops)if(Soldier(unit,e.K)&&Issued(unit)>0)rifles++;
            PrintAt(39,73,346,33,"可战 "+r.Total+" 人    持枪 "+rifles+" 人",Gold,19);
            PrintAt(392,73,215,33,e.War?"作战中":"和平时期",e.War?Gold:Mint,16,true);
            Actor a=armyFocus<0?null:World.world.units.get(armyFocus);
            bool focus=Soldier(a,e.K);
            Arm selectedArm=focus?FieldDoctrine.Branch(armyFocus,age):Arm.Line;
            for(int i=0;i<5;i++){
                var role=(Arm)i;int y=119+i*84;
                bool on=focus&&role==selectedArm,locked=role==Arm.Sapper&&age<3||role==Arm.Wing&&age<4;
                Block(new Rect(33,y,582,74),on?Teal:Ink);
                PrintAt(48,y+5,100,30,troopNames[i],on?Gold:Muted,16);
                PrintAt(137,y+5,307,30,locked?"尚未解锁":FieldDoctrine.Kit(age,role),locked?Muted:Paper,17);
                PrintAt(495,y+5,112,30,r.Counts[i]+" 人",Mint,17,true);
                PrintAt(49,y+37,264,27,tasks[i],Muted,14);
                Meter(317,y+46,267,r.Counts[i],r.Total,Mint);
            }
            Block(new Rect(646,58,472,492),Sea);
            var battle=MainBattle(e.R.Owner);
            var wing=battle==null?null:battle.A==e.R.Owner?battle.Left:battle.Right;
            if(wing==null)PrintAt(666,73,420,33,"战场协同   ·   本次读档",Gold,18);
            else{
                PrintAt(666,73,244,33,wing.Label+"   士气 "+wing.Morale,Gold,18);
                Meter(913,84,178,wing.Morale,100,wing.Morale<35?Color.red:Mint);
            }
            Metric(664,119,136,"掩护调动",r.Guards.ToString(),Paper);
            Metric(812,119,136,"侧翼调动",r.Flanks.ToString(),Paper);
            Metric(960,119,136,"撤离指令",r.Withdrawals.ToString(),Paper);
            PrintAt(665,209,434,33,"支援射击 "+r.Volleys+"    攻城打击 "+r.Strikes+"    武器命中 "+r.Hits,Mint,15);
            PrintAt(665,252,201,32,"最近战报",Gold,17);
            if(Chip(882,248,210,38,"选择战场",Slate,Mint,"army:watch")){filter=4;linePage=0;GoDesk(28);}
            if(r.Log.Count==0)PrintAt(665,301,429,53,"尚无支援射击或攻城记录。",Muted,15);
            for(int i=0;i<r.Log.Count&&i<6;i++)
                PrintAt(664,292+40*i,440,37,r.Log[i],i==0?Paper:Muted,14);
            Block(new Rect(18,564,1100,76),Sea);
            string train=age<3?"尚无攻城器械":Rig.Names[(int)Rig.BatteryAt(age)];
            string title=focus?a.getName()+"  ·  "+FieldDoctrine.Kit(age,selectedArm)+"    生命 "+a.getHealth()+"/"+a.getMaxHealth():"装备随工艺、组织与城防科技更新";
            if(focus&&Issued(a)>0)title+="    配发 "+KitName(Issued(a));
            if(focus&&mounted.TryGetValue(armyFocus,out var vehicle))
                title=a.getName()+" · "+vehicle.Name()+"   耐久 "+vehicle.HP+"/"+vehicle.Life()+"    "+vehicle.Status;
            PrintAt(39,570,1048,28,title,Gold,16);
            PrintAt(39,604,1048,28,"射击支援半径 "+FieldDoctrine.Range(age)+" 格     攻城装备 "+train+"     选中战士后可查看其兵种",Paper,15);
        }
        void DrawArmyFire(float t){
            foreach(var p in fieldFire){
                if(!bounds.Contains(new Vector2(p[0],p[1]))&&!bounds.Contains(new Vector2(p[2],p[3])))continue;
                bool powder=p[4]>=6;
                bool beam=p[4]>=10;
                float u=t*(beam?4f:powder?3.1f:1.8f);
                if(powder&&!beam&&t<.54f)
                    Dot(p[0]+.5f+.41f*t,p[1]+1.1f+t,.26f+t*.59f,new Color(.83f,.81f,.72f,.46f-.82f*t));
                if(u<1){
                    if(powder&&t<.14f)Dot(p[0]+.5f,p[1]+.9f,.55f,beam?spray:Gold);
                    for(int i=0;i<(beam?8:4);i++){
                        float v=Math.Max(0,u-(beam?.07f:.03f)*i);
                        Dot(Mathf.Lerp(p[0],p[2],v)+.5f,Mathf.Lerp(p[1],p[3],v)+.85f+(powder?0:6*v*(1-v)),
                            beam?.23f-i*.021f:.19f-i*.028f,beam?(i==0?Paper:spray):powder?Gold:Paper);
                    }
                }else if(u<1.4f)Burst(p[2]+.5f,p[3]+.65f,(u-1)*2.5f,false,false,false);
            }
        }
    }
}
