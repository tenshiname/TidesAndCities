using System;
using HarmonyLib;

namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        static ChineseNames ledgerNames=new ChineseNames();
        static object nameWorld;
        static int nameSeed;
        static void NameScope(){
            var w=World.world;
            if(w!=null&&ReferenceEquals(nameWorld,w.kingdoms)&&nameSeed==MapBox.current_world_seed_id)return;
            nameWorld=w?.kingdoms;nameSeed=(int)MapBox.current_world_seed_id;ledgerNames=new ChineseNames();
        }
        static void ReadNames(MapBox w){
            NameScope();
            foreach(var k in w.kingdoms)if(k?.data!=null)ledgerNames.Remember(k.data.name);
            foreach(var c in w.cities)if(c?.data!=null)ledgerNames.Remember(c.data.name);
            foreach(var c in w.cultures)if(c?.data!=null)ledgerNames.Remember(c.data.name);
            foreach(var c in w.languages)if(c?.data!=null)ledgerNames.Remember(c.data.name);
            foreach(var c in w.religions)if(c?.data!=null)ledgerNames.Remember(c.data.name);
            foreach(var c in w.clans)if(c?.data!=null)ledgerNames.Remember(c.data.name);
            foreach(var a in w.units.units_only_alive)if(a!=null&&a.getData() is ActorData d)ledgerNames.Remember(d.name);
        }
        static void NewName(Actor __0,MetaType __1,long __2,ref string __result){
            if(World.world==null||__0==null||__0.asset==null||__0.asset.is_boat)return;
            int kind;
            switch(__1){
                case MetaType.Unit:if(!__0.isSapient())return;kind=0;break;
                case MetaType.Kingdom:kind=1;break;
                case MetaType.City:kind=2;break;
                case MetaType.Culture:kind=3;break;
                case MetaType.Language:kind=4;break;
                case MetaType.Religion:kind=5;break;
                case MetaType.Clan:kind=6;break;
                case MetaType.Alliance:kind=7;break;
                case MetaType.Army:kind=8;break;
                default:return;
            }
            NameScope();
            __result=ledgerNames.Generate(kind,__2>0?__2:__0.getID(),nameSeed)??__result;
        }
    }
}