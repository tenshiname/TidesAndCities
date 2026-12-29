using System;
using System.Collections.Generic;

namespace Tides.Naval {
    internal sealed class ChineseNames {
        readonly HashSet<string> used=new HashSet<string>(StringComparer.Ordinal);
        public void Remember(string name){if(!string.IsNullOrEmpty(name))used.Add(name);}
        static readonly string[] states={"国","国","王国","朝","侯国","公国","联邦","国"};
        static readonly string[] towns={"城","府","州","郡","镇","关","堡","县","港","庄","都","邑"};
        static readonly string[] faiths={"宗","教","道","真宗","教门","会"};
        static readonly string[] clans={"氏","家","世家","一族"};
        static readonly string[] speech={"语","话","方言","文"};
        static readonly string[] prefixes={"东","西","南","北","上","下","新","大","中","前","后","长","宁","永","临","云"};
        static uint Mix(uint v){
            unchecked{v^=v>>16;v*=0x7feb352d;v^=v>>15;v*=0x846ca68b;return v^(v>>16);}
        }
        public string Generate(int kind,long id,int seed){
            uint state=Mix((uint)id^(uint)(id>>32)^(uint)seed^Mix((uint)kind+313));
            string Pick(string[] bank){state=Mix(unchecked(state+0x9e3779b9));return bank[state%(uint)bank.Length];}
            for(int retry=0;retry<192;retry++){
                string candidate,region=retry<7?"":retry<50?Pick(prefixes):Pick(NameBank.City);
                switch(kind){
                    case 0:
                        string family=Pick(NameBank.Family);
                        string part=(state&3)!=0?Pick(NameBank.Given):Pick(NameBank.First)+Pick(NameBank.Last);
                        candidate=family+part;break;
                    case 1:candidate=region+Pick(NameBank.Kingdom)+Pick(states);break;
                    case 2:candidate=region+Pick(NameBank.City)+Pick(towns);break;
                    case 3:candidate=region+Pick(NameBank.Culture)+"文化";break;
                    case 4:candidate=region+Pick(NameBank.Tongue)+Pick(speech);break;
                    case 5:candidate=region+Pick(NameBank.Emblem)+Pick(faiths);break;
                    case 6:candidate=(retry>=7?Pick(NameBank.Family):region)+Pick(NameBank.Clan)+Pick(clans);break;
                    case 7:candidate=region+Pick(NameBank.Emblem)+"同盟";break;
                    case 8:candidate=region+Pick(NameBank.City)+"军";break;
                    default:return null;
                }
                if(used.Add(candidate))return candidate;
            }
            return null;
        }
    }
}
