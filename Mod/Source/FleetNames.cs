using System;
using System.Collections.Generic;
using Newtonsoft.Json;
namespace Tides.Naval {
    // A kingdom follows one register. Hull eras, not a country's current research, select the names.
    internal static class FleetNames {
        static readonly string[][][] registers = {
            Rows("长江 黄河 珠江 闽江 甬江 松花江 海河 赣江",
                "南昌 长沙 西宁 鞍山 抚顺 长春 太原 济南 西安 大连 青岛 银川 开封 重庆 哈尔滨 杭州 苏州",
                "致远 靖远 经远 来远 济远 平远 海天 海圻 海容 海筹 海琛 肇和 应瑞 宁海 平海",
                "定远 镇远 龙威 威远 海防 宁远 靖海 安澜 海安 驭远 伏波 开济",
                "飞云 飞霆 飞鹰 飞鸿 福星 建威 建安 镜清 登瀛洲",
                "鄱阳湖 洞庭湖 微山湖 青海湖 千岛湖 巢湖 太湖 洪泽湖 骆马湖",
                "辽宁 山东 福建 广东 江苏 四川 浙江 河北 河南 海南 安徽 湖北",
                "长征 远征 长城 海狼 海狮 蛟龙 潜龙 海蛟"),
            Rows("寻访 冒险 奋进 探险 远征 朝圣 远航 远望",
                "勇敢 不屈 钻石 龙 保卫者 邓肯 果敢 先锋 热心 爱斯基摩人 哥萨克人",
                "贝尔法斯特 谢菲尔德 南安普敦 爱丁堡 格拉斯哥 纽卡斯尔 曼彻斯特 埃克塞特 约克 肯特 多塞特郡",
                "无畏 厌战 君权 铁公爵 伊丽莎白女王 乔治五世 纳尔逊 罗德尼 前卫 巴勒姆 马来亚 复仇 皇家橡树 决心 勇士",
                "敏捷 瞭望 哨兵 斥候 探路者 前哨 活跃 警戒",
                "潮泉 潮力 潮汐 潮涌 海湾 海浪 波涛 坚忍",
                "皇家方舟 光辉 胜利 可畏 不挠 不倦 怨仇 鹰 赫尔墨斯 海洋 无敌 卓越",
                "机敏 伏击 机警 勇毅 特拉法加 天才 迅捷 复兴"),
            Rows("自由 胜利 自立 领航 远行 开拓者 先驱 西进",
                "弗莱彻 基林 斯普鲁恩斯 阿利·伯克 本森 格里德利 马汉 波特 约翰斯顿 萨姆纳 艾伦",
                "巴尔的摩 克利夫兰 旧金山 印第安纳波利斯 波特兰 昆西 芝加哥 休斯敦 布鲁克林 得梅因 圣路易斯",
                "衣阿华 新泽西 密苏里 威斯康星 北卡罗来纳 华盛顿 南达科他 阿拉巴马 马萨诸塞 亚利桑那 内华达 德克萨斯 加利福尼亚",
                "侦察者 守望者 守卫者 鹰眼 警戒者 探索者 探险家",
                "萨克拉门托 西雅图 底特律 卡姆登 供应 雷尼尔 北极 桥梁",
                "企业 约克城 大黄蜂 列克星敦 萨拉托加 突击者 埃塞克斯 中途岛 珊瑚海 约翰·肯尼迪 尼米兹 福特",
                "鹦鹉螺 海狼 鲣鱼 长尾鲨 鲟鱼 鲉鱼 剑鱼 大青花鱼 石斑鱼 旗鱼"),
            Rows("白桦渡 榆荫溪 芦花汀 睡莲湾 秋水长廊 月露泉 星沙洲",
                "翠羽 银叶 斑鸠 白鹿 逐风鹿 雨燕 云雀 鹿鸣 风信子",
                "荆棘之吻 隼翎 紫杉弦 冬青刺 飞叶 夜莺之矢 寒露弓",
                "永夏之冠 白树王座 暮星之誓 初雪圣林 银月长歌 橡木王庭 星落之森 晨曦树海",
                "萤火 林鸮 夜莺 风铃 蜂鸟 青翎 拂晓 白羽",
                "月井 甘露 春泉 果园 林间小径 暖阳 蜜露",
                "天鹅座 星穹之庭 银翼群岛 云顶花园 风栖谷 百鸟之巢 苍鹭之歌",
                "静水 睡莲 无月之夜 沉星 潭影 雾纱 水下之月"),
            Rows("铁轨 灰岩矿车 赤铜运道 锡河 盐井 铁箍 钢缆",
                "铁砧 钢盾 铆钉 黑铁锁 铁靴 矿镐 链锤 锻钳",
                "破岩锤 穿山凿 铜须战斧 切钢轮 碎石机 断脊钻 裂甲镐",
                "高炉堡 黑山要塞 熔铁王座 雷锤堡 花岗岩壁 钢脊山 无尽熔炉 铁冠峰",
                "探矿灯 测深锤 磁针 铜哨 火星 燧石 矿灯",
                "煤仓 铜锅 风箱 老酒窖 麦酒桶 铁匠铺 炉膛",
                "天炉 云砧 飞铁工坊 山巅铸场 蒸汽王冠 鹰巢堡",
                "深井 地脉 暗矿 黑铁坑 幽岩 无底矿道 沉砧"),
            Rows("驮兽 兽骨筏 狼背 巨蜥 牛皮囊 黑角 战利品",
                "獠牙 血爪 断齿 狼嚎 铁颚 烂耳 碎颅 赤眼 豺牙",
                "割喉者 撕帆手 猎头者 折骨斧 剥皮刀 咬船兽 破盾者",
                "酋长之拳 吞城巨口 红牙霸主 碾骨王 血斧战旗 食人魔之怒 万骨堆 碎岛者",
                "乌鸦眼 座狼鼻 斥候之牙 独眼 秃鹫 夜枭 蝠耳",
                "大胃王 烤肉架 战鼓 酒桶 百兽锅 囤骨地 整头牛",
                "飞龙巢 血翼母兽 风暴战鼓 天火营 食日巨兽 翼魔之喉",
                "水鬼 伏牙 沉沼怪 沼鳄 泥爪 黑鳍 暗礁之口"),
            Rows("渡口 行舟 客栈","礁卫 海堤 守港人","飞梭 潮刃 风暴","海上城邦 铁壁 巨浪","沙鸥 白帆 远望","淡水 清泉 丰仓","云岛 峰顶 海鹰","海沟 潜流 暗礁")
        };
        static string[][] Rows(params string[] s)=>Array.ConvertAll(s,x=>x.Split(' '));
        static readonly string[] series={"","","Ⅱ","Ⅲ","Ⅳ","Ⅴ","Ⅵ","Ⅶ","Ⅷ","Ⅸ","Ⅹ"};
        static readonly string[] codes={"AP","DD","CA","BB","SC","AO","CV","SS"};
        internal static string Pennant(Hull h,int number){
            if(h.Era<7)return "";
            string prefix=h.Type=="鱼雷快艇"?"PT":h.Type=="导弹巡洋舰"?"CG":
                h.Type=="轻型航母"?"CVL":h.Type=="多用途护卫舰"?"FF":codes[(int)h.Duty];
            return prefix+"-"+number.ToString("D3");
        }
        static readonly string[][] sail=Rows("威胜 飞龙 武毅 海澄 伏波 鹰扬 神威 振武",
            "胜利 皇家君主 海王星 贝勒罗丰 华丽 无畏勇士 圣乔治 百夫长",
            "宪法 星座 美国 总统 国会 切萨皮克 独立 自由女神");
        static readonly string[] iron="定远 镇远 海安 驭远 龙威".Split(' ');
        static readonly string[] oldIron="勇士 黑太子 防御 米诺陶 阿金库尔 北安普敦".Split(' ');
        static readonly string[] monitor="莫尼特 帕赛克 卡茨基尔 维霍肯 迈阿密".Split(' ');
        static readonly string[] small="飞鱼 赤马 凌波 青雀 乘风 逐日".Split(' ');
        static readonly string[][] suffix=Rows("江 海 关 山 岛 湾 岭 泊 港 河 湖 城",
            "之歌 之梦 之誓 之舞 之光 之影 之泪 之风 之翼 之冠 之泉 之息",
            "堡 关 岭 砧 炉 山 盾 矿 钳 锤 斧 铁塔",
            "之牙 之吼 之怒 之眼 之爪 之骨 之拳 战旗 猎手 之血 之锤 之矛",
            "岛 港 湾 山 海 角 洲 塔 风 岬 潮 星");
        static readonly string[][] stem=Rows("东 南 西 北 宁 安 金 银 龙 虎 平 镇 新 永 赤 白 黑 苍 云 青 海 松 汉 楚 河 岳 长 广 明 武 玉 燕",
            "新月 银桦 晨雾 繁星 细雨 翡翠 落日 风铃 幽兰 银鹿 苍松 晚霞 春雪 白露 远山 夏夜 冬青 红叶 霜花 星河 流萤 蔷薇 蓝鸢 暮色 溪谷 秋叶 晓星 远林 冰湖 山泉 明月 绿林",
            "铜须 烈焰 寒铁 玄武岩 矿王 赤金 雷鸣 祖灵 铁须 纯钢 地火 雪峰 熔岩 黑曜石 重钢 黑烟 赤铜 烈火 钢牙 深渊 断刃 金顶 锻王 火岩 锡石 山脊 冰晶 陨铁 黄铜 红岩 灰石 铁王",
            "黑狼 血月 断角 残阳 赤牙 独眼 兽王 雷霆 恶龙 沼泽 亡魂 碎盾 腐骨 蛮王 疯狗 断骨 血手 毒蝎 白骨 毒蛇 钢牙 枯木 巨熊 兽群 怒潮 灰烬 魔眼 斩首 灰狼 猛虎 野猪 战首",
            "东 西 南 北 春 秋 风 雪 霜 云 暮 晓 天 青 银 白 赤 翠 苍 金");
        internal static string Choose(int family,long owner,Hull h,HashSet<string> used){
            int f=family>=0&&family<=3?family:4;
            int navy=(int)((ulong)owner%3);
            int role=(int)h.Duty;
            string[] pool=registers[f==0?navy:f+2][role];
            if(f==0){
                if(h.Era<=4)pool=small;
                else if(h.Era<=6 && h.Duty!=Duty.Transport)pool=sail[navy];
                else if(h.Era==7&&h.Duty==Duty.Line)pool=navy==0?iron:navy==1?oldIron:monitor;
            }
            int start=(int)((ulong)owner/3%3)*2%pool.Length;
            if(h.Era==7&&h.Duty==Duty.Line&&f==0)start=0;
            for(int i=0;i<pool.Length;i++){
                string s=pool[(i+start)%pool.Length];
                if(!used.Contains(s))return s;
            }
            if(f==0&&navy!=0){
                for(int i=2;;i++){
                    for(int j=0;j<pool.Length;j++){
                        string next=pool[(j+start)%pool.Length]+(i<=10?series[i]:"-"+i);
                        if(!used.Contains(next))return next;
                    }
                }
            }
            int count=stem[f].Length*suffix[f].Length;
            for(int i=0;i<count;i++){
                int k=(int)(((ulong)owner*13+(uint)role*41+(uint)i*37)%(uint)count);
                string s=stem[f][k%stem[f].Length]+suffix[f][k/stem[f].Length];
                if(!used.Contains(s))return s;
            }
            for(int i=2;;i++){
                string s=pool[start]+i+"世";
                if(!used.Contains(s))return s;
            }
        }
        static readonly string[] old={"晨星","听潮","长风","破阵","白鹭","归帆","飞虹","海鬼"};
        internal static bool Legacy(string s,int number){
            if(string.IsNullOrEmpty(s)||!s.EndsWith(" "+number.ToString("D3"),StringComparison.Ordinal))return false;
            int dot=s.IndexOf('·');return dot==2&&Array.IndexOf(old,s.Substring(0,dot))>=0;
        }
    }
    public sealed partial class Realm {
        [JsonIgnore] readonly HashSet<string> register=new HashSet<string>(StringComparer.Ordinal);
        internal void Enrol(Blueprint p,PlanRecord record=null){
            if(p.Revision>0){
                var lead=record?.Lead;
                if(string.IsNullOrEmpty(lead)||register.Contains(lead))lead=FleetNames.Choose(Lineage.Family,Owner,p.Hull,register);
                p.Lead=lead;register.Add(lead);
                if(record!=null)record.Lead=lead;
            }
            Plans.Add(p);
            if(record==null)Archive.Add(new PlanRecord(p));
        }
        string Christen(Vessel v){
            var p=Plans[v.Class];var card=Archive[v.Class];
            var used=new HashSet<string>(register);
            foreach(var other in Ships){
                var s=other.CallSign;
                if(!string.IsNullOrEmpty(s))used.Add(s.EndsWith("号",StringComparison.Ordinal)?s.Substring(0,s.Length-1):s);
            }
            string stem=p.Lead;
            if(string.IsNullOrEmpty(stem)||card.Launched||Ships.Exists(s=>s.CallSign==stem+"号"))
                stem=FleetNames.Choose(Lineage.Family,Owner,p.Hull,used);
            card.Launched=true;
            return stem+"号";
        }
        void ReadPennants(){
            foreach(var v in Ships){
                if(!FleetNames.Legacy(v.CallSign,v.Number))continue;
                v.PreviousName=v.CallSign;v.CallSign=Christen(v);
            }
        }
    }
}
