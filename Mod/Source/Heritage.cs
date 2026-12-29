using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    // Persist the three schools and the founding model. Each school occupies a stable column.
    public enum Art
    {
        Charter=0,
        Watch=1,
        Pilot=2,
        Relay=3,
        Script=4,
        Convoy=5,
        College=6,
        Modular=7,
        Tender=8,
        Clinic=9,
        Line=10,
        Salvo=11,
        Network=12,
        Assembly=13,
        Swarm=14,
        Sprout=15,
        Herb=16,
        Listen=17,
        Orchard=18,
        Briar=19,
        Veil=20,
        Canopy=21,
        Thorn=22,
        Stars=23,
        Hypha=24,
        Dew=25,
        Seal=26,
        Tree=27,
        Grove=28,
        Aurora=29,
        Wedge=30,
        Stone=31,
        Rivet=32,
        Recycle=33,
        Bolt=34,
        Belt=35,
        Gears=36,
        Rune=37,
        Slip=38,
        Hammer=39,
        Pillar=40,
        Siege=41,
        Forge=42,
        Core=43,
        Reactor=44,
        Camp=45,
        Drum=46,
        Hook=47,
        Loot=48,
        Ram=49,
        Raid=50,
        March=51,
        Medic=52,
        Pack=53,
        Foundry=54,
        Breaker=55,
        Ambush=56,
        Salvage=57,
        Resolve=58,
        Tide=59,
    }
    public sealed class Tradition
    {
        public readonly string Name,Effect;
        public readonly int Gate,Cross;
        public Tradition(string name,int gate,int cross,string effect)
        {Name=name;Gate=gate;Cross=cross;Effect=effect;}
    }
    public sealed class Heritage
    {
        public static readonly string[] Models={"human","elf","dwarf","orc"};
        public static readonly string[] Peoples={"人类","精灵","矮人","兽人","百族"};
        public static readonly string[] Titles={"自由城盟","常青誓约","群山锻庭","赤旌战团","交融诸部"};
        public static readonly string[] Colleges={"商路与民生","城邦与学术","远洋护航","林圃与共生","月露与活墙","星海隐航",
            "熔炉与锻造","山城与闸门","装甲舰政","行营与战利","破阵与战团","近海突袭"};
        public static readonly Tradition[] Arts={
            new Tradition("集市契书",2,-1,"居民交易额外获得 3 造船点。"),
            new Tradition("轮值民兵",4,-1,"工人到场后，筑墙起步至少完成 1 道工序。"),
            new Tradition("沿岸领航",5,-1,"侦察舰视野增加 6 格。"),
            new Tradition("联城驿路",18,1,"每年从富余工坊调拨 1 件器件到最缺的城市。"),
            new Tradition("公文抄录",15,0,"同文化传授额外提供 4 研究点，仍受总上限约束。"),
            new Tradition("护商编队",17,0,"护航舰可在距商船 26 格内拦截敌舰。"),
            new Tradition("市立大学",27,4,"有授课时每轮多得 3 研究点，仍受总上限约束。"),
            new Tradition("模数营造",25,3,"工坊每级少需 1 次施工，最低 1 次。"),
            new Tradition("远洋公会",29,3,"补给舰接济半径由 5 格增至 9 格。"),
            new Tradition("市立医院",38,7,"每次器件救治额外恢复 3 点生命。"),
            new Tradition("装配流水线",43,6,"每第 3 批加工多产 1 件器件，受仓容限制。"),
            new Tradition("联合射表",47,7,"集火已被友舰锁定的目标时，命中率增加 10 个百分点。"),
            new Tradition("全球商网",48,10,"驿路调拨间隔从 60 轮缩短到 15 轮。"),
            new Tradition("公民议会",57,9,"国家专长试制的间隔从 60 轮降至 45 轮。"),
            new Tradition("无人护航群",59,10,"守护运输舰时，护航舰开火冷却缩短 1 轮。"),
            new Tradition("林下采枝",0,-1,"每次消耗木材开料时多得 1 份坯料。"),
            new Tradition("月露药草",2,-1,"居民参加恢复类日常活动时，额外恢复 2 点生命。"),
            new Tradition("听潮术",5,-1,"海雾不再削减一般侦察视野。"),
            new Tradition("常青林圃",12,-1,"有粮且安全的工坊每 45 轮长出 1 份坯料，最多存 8 份。"),
            new Tradition("活根木墙",16,0,"脱战后每 15 轮为一个未破墙段恢复 1 耐久。"),
            new Tradition("月影帆",17,1,"敌舰发现本国水面舰艇的距离缩短 4 格，最低 3 格。"),
            new Tradition("树冠学社",26,4,"器件救治伤员后获得 6 轮授课。"),
            new Tradition("荆棘反刺",28,3,"三级以上完好墙段反击多造成 1 点伤害。"),
            new Tradition("星轨航图",35,3,"非潜艇作战舰艇射程增加 2 格。"),
            new Tradition("菌丝调度",37,7,"工坊加工间隔缩短 3 轮，最低 5 轮。"),
            new Tradition("萤蕨疗圃",38,6,"工坊每 10 轮寻找伤员，消耗器件治疗，原为每 20 轮。"),
            new Tradition("水灵隔舱",47,7,"漏水每轮额外消退 1 级。"),
            new Tradition("世界树苗圃",54,10,"林圃每 15 轮生长一次，仍需安全和食物。"),
            new Tradition("共生防线",58,9,"活根修复改为每 5 轮恢复 2 耐久，不能修复缺口。"),
            new Tradition("星海帷幕",59,10,"离港且未起火、未漏水的受损舰每 8 轮自愈 1%。"),
            new Tradition("楔凿开山",1,-1,"建造或升级工坊的施工间隔从 4 轮降至 2 轮。"),
            new Tradition("叠石工法",4,0,"非城门墙段遭受的每次冲击减少 1 点力度。"),
            new Tradition("铆接舱板",11,0,"舰船漏水只在偶数轮造成损害。"),
            new Tradition("边料重铸",13,1,"每消耗 4 件器件回收 1 份坯料，最多存 8 份。"),
            new Tradition("双闩闸门",22,0,"城门遭受的每次冲击减少 2 点力度，然后计算城门倍率。"),
            new Tradition("夹层装甲",23,3,"舰艇每次被命中时多吸收 1 点伤害，最低仍受 2 点。"),
            new Tradition("精密齿轮",25,4,"筑墙工具提高到 2 道工序，可当场完工。"),
            new Tradition("铭文熔炉",27,3,"每批器件带来 3 轮授课。"),
            new Tradition("滑轨船台",35,6,"每个用于造船的器件再缩短 2 工时。"),
            new Tradition("液压锻锤",37,7,"工坊加工间隔缩短 4 轮，最低 5 轮。"),
            new Tradition("装甲桥墩",40,6,"所有墙段和城门再减 1 点冲击力度。"),
            new Tradition("重型炮座",47,7,"装甲模块至少 2 个的舰艇，命中时火力增加 3。"),
            new Tradition("物质锻炉",55,10,"每批加工额外产 1 件器件，受仓容限制。"),
            new Tradition("山心堡垒",58,9,"每 12 轮自动修复一个受损墙段 3 点耐久，受袭也能修复，不重建缺口。"),
            new Tradition("深海熔心",59,10,"舰上火灾每轮额外消退 1 级，火灾伤害减半。"),
            new Tradition("迁徙行营",0,-1,"工坊保留的木材底线降低 2，最低 3。"),
            new Tradition("战鼓动员",3,-1,"有粮的战争期间每轮多得 1 造船点。"),
            new Tradition("钩索接舷",5,-1,"距离不超过 4 格时，舰炮命中额外增加 3 火力。"),
            new Tradition("破城分赏",16,1,"攻破一个敌方墙段时获得 15 造船点。"),
            new Tradition("撞门战槌",19,-1,"战士攻击城门时冲击力度增加 2，再计算城门倍率。"),
            new Tradition("夺帆补给",23,1,"袭击舰击中敌方运输舰时回收 1 发弹药。"),
            new Tradition("随军作坊",25,4,"战争期间工坊加工间隔缩短 5 轮，最低 5 轮。"),
            new Tradition("战团医帐",26,3,"战争期间器件救治额外恢复 5 点生命。"),
            new Tradition("狼群围猎",29,4,"对已被友舰锁定的目标再增加 3 火力。"),
            new Tradition("战时熔铸",37,7,"战争期间每隔 1 批加工多出 1 件器件，受仓容限制。"),
            new Tradition("攻城震锤",40,6,"战士攻击非城门墙段时冲击力度增加 2。"),
            new Tradition("深潜伏击",47,6,"潜艇近距离突袭（8 格内）命中率增加 15 个百分点。"),
            new Tradition("战场再造",55,10,"攻破敌方墙段时，向有余量的本国工坊回收 1 件器件。"),
            new Tradition("不屈营垒",58,9,"守军受袭后的施工禁令由 8 轮降为 4 轮。"),
            new Tradition("赤潮突击",59,10,"耐久不足一半时，作战舰艇开火冷却缩短 1 轮。"),
        };
        public string Founder="";
        public int Family=-1,Target=-1,Active=-1;
        public int[] School={-1,-1,-1},Work=new int[15],Practice=new int[3];
        [JsonIgnore] public int LastRate;
        public static int Cost(int slot)
        {
            switch(slot/3){case 0:return 480;case 1:return 1920;case 2:return 4800;case 3:return 8640;default:return 14400;}
        }
        public void Found(string origin)
        {
            if(Family>=0||string.IsNullOrEmpty(origin))return;
            Founder=origin;Family=Array.IndexOf(Models,origin);
            if(Family>=0){for(int i=0;i<3;i++)School[i]=Family;return;}
            Family=4;
            uint seed=17;
            unchecked{foreach(char c in origin)seed=seed*31+c;}
            // A stable, species-specific combination of three different schools.
            int step=(seed&4)==0?1:3;
            for(int i=0;i<3;i++)School[i]=((int)(seed&3)+step*i)%4;
        }
        public Tradition At(int n){return Arts[School[n%3]*15+n];}
        public bool Done(int n){return n<0||Work[n]==Cost(n);}
        public bool Has(Art art)
        {
            int v=(int)art;
            return School[v%3]==v/15&&Done(v%15);
        }
        public int Next(int n)
        {
            if(Done(n))return -1;
            if(!Done(n-3))return Next(n-3);
            int other=At(n).Cross;
            return Done(other)?n:Next(other);
        }
        public bool Ready(int n,int[] tech,bool port)
        {
            if(Family<0||n<0||n>=15||Done(n)||n%3==2&&!port)return false;
            var a=At(n);
            return Done(n-3)&&Done(a.Cross)&&Knowledge.Has(tech,a.Gate);
        }
        public void Aim(int n)
        {
            if(Family<0||n< -1||n>=15||n>=0&&Done(n))return;
            Target=n;Active=-1;LastRate=0;
        }
        public void Validate(int[] tech)
        {
            if(Founder==null||Family< -1||Family>4||School==null||School.Length!=3||Work==null||Work.Length!=15||
                Practice==null||Practice.Length!=3||Target< -1||Target>=15||Active< -1||Active>=15)
                throw new FormatException("Heritage state");
            var expected=new Heritage();expected.Found(Founder);
            if(expected.Family!=Family)throw new FormatException("Founding species");
            for(int i=0;i<3;i++)if(School[i]!=expected.School[i]||Practice[i]<0||Practice[i]>60)
                throw new FormatException("School");
            for(int i=0;i<15;i++)
            {
                if(Work[i]==0)continue;
                if(Family<0||Work[i]<0||Work[i]>Cost(i)||!Done(i-3)||!Done(At(i).Cross)||!Knowledge.Has(tech,At(i).Gate))
                    throw new FormatException("Heritage prerequisite");
            }
            if(Target>=0&&(Family<0||Done(Target))||Active>=0&&!Ready(Active,tech,true))throw new FormatException("Heritage target");
        }
        public void Inspire(int lane,int amount=6)
        {
            if(Family>=0)Practice[lane]=Math.Min(60,Practice[lane]+amount);
        }
        public int Affinity(int node)
        {
            if(Family<0)return 0;
            int branch=node%6;
            int family=School[branch==5?2:branch==1||branch==0?0:1];
            int favoured=family==0?3:family==1?0:family==2?1:4;
            int score=branch==favoured?5:0;
            for(int i=0;i<15;i++)if(At(i).Gate==node&&Done(i-3)&&Done(At(i).Cross))return score+3;
            return score;
        }
        int Pick(Realm r,bool port,bool war,bool hunger)
        {
            if(Target>=0&&(port||Target%3!=2))
            {
                int next=Next(Target);
                if(Ready(next,r.Tech,port))return next;
            }
            int best=-1,value=int.MinValue;
            for(int i=0;i<15;i++)
            {
                if(!Ready(i,r.Tech,port))continue;
                int lane=i%3;
                int score= -12*(i/3)+Math.Min(4,Practice[lane]/5)+(Work[i]>0?5:0);
                if(lane==r.Law)score+=3;
                if(hunger&&lane==0)score+=18;
                if(war&&lane==1)score+=16;
                if(port&&lane==2)score+=war?9:4;
                if(lane==0&&(School[lane]==0||School[lane]==1)||lane==1&&(School[lane]==2||School[lane]==3))score+=5;
                if(score>value){best=i;value=score;}
            }
            return best;
        }
        public void Advance(Realm r,bool port,bool war,bool hunger)
        {
            if(Family<0)return;
            if(Active<0||Active%3==2&&!port||r.Tick%60==0||
                Target>=0&&(Target%3!=2||port)&&Ready(Next(Target),r.Tech,port)&&Active!=Next(Target))
                Active=Pick(r,port,war,hunger);
            if(Active<0){LastRate=0;return;}
            int lane=Active%3;
            LastRate=(Practice[lane]>0?8:4)/r.Pace;
            if(Practice[lane]>0)Practice[lane]--;
            Work[Active]=Math.Min(Cost(Active),Work[Active]+LastRate);
            if(!Done(Active))return;
            r.Note=Peoples[Family]+"传承 · "+At(Active).Name;
            if(Target==Active)Target=-1;
            Active=-1;LastRate=0;
        }
    }
    public sealed partial class Realm
    {
        public Heritage Lineage=new Heritage();
        [JsonIgnore] public bool Mobilized;
        public bool Has(Art art){return Lineage.Has(art);}
        public void TransferParts(Func<long,long,bool> connected=null)
        {
            if(!Has(Art.Relay)||Tick%(Has(Art.Network)?15:60)!=0)return;
            Works src=null,dst=null;
            foreach(var b in Shops)
            {
                if(b.X<0||b.Tier==0||b.Relocating)continue;
                if(src==null||src.Parts<b.Parts)src=b;
                if(b.Parts<b.Limit()&&(dst==null||dst.Parts>b.Parts))dst=b;
            }
            if(src==null||dst==null||src.Parts<dst.Parts+3||connected!=null&&!connected(src.City,dst.City))return;
            src.Parts--;src.Sent++;dst.Parts++;dst.Received++;
            src.Status="调出至城 "+dst.City;dst.Status="收到城 "+src.City+" 器件";
        }
        public int Impact(bool gate,int force)
        {
            if(gate&&Has(Art.Bolt))force-=2;
            if(!gate&&Has(Art.Stone))force--;
            if(Has(Art.Pillar))force--;
            return Math.Max(1,force);
        }
        public void BreachReward()
        {
            if(Has(Art.Loot))Credits=Math.Min(600,Credits+15);
            if(Has(Art.Salvage))foreach(var b in Shops)
                if(b.X>=0&&b.Tier>0&&b.Parts<b.Limit()&&!b.Relocating)
                {b.Parts++;b.Received++;b.Status="战场回收";break;}
        }
    }
}
