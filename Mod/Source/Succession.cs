using System;
using HarmonyLib;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        int crownsKept,crownsSplit;
        static bool CrownState(Kingdom k,out Entry e){
            e=null;
            return live!=null&&!Config.worldLoading&&k!=null&&live.states.TryGetValue(k.id,out e)&&
                e.Error==null&&e.R!=null&&e.K==k&&k.hasCapital()&&k.cities.Count>1;
        }
        static bool Stable(Entry e){
            var r=e.R;int loyal=0,assessed=0;
            foreach(var t in r.Towns){
                if(t.City==e.K.capital.id||t.Office==null)continue;
                if(t.Office.Native+t.Office.Effect>=0)loyal++;
                assessed++;
            }
            return !e.K.capital.isInDanger()&&r.Fiscal.Continuity(assessed,loyal);
        }
        static void ChronicleCrown(Entry e,string reason){
            var sim=live;var r=e.R;var t=e.K.capital?.getTile();
            r.Succession=reason;r.CrownTick=r.Tick;
            Signal(e,reason);
            if(t!=null)sim.diary.Add(sim.clock,NewsKind.City,r.Owner,e.K.capital.id,t.x,t.y,e.Name+" · "+reason);
        }
        // Only intervene in the native no-heir fallback. Mirror the game's own
        // one-town succession, with a living adult capital governor.
        static bool Vacancy(Kingdom __0){
            if(!CrownState(__0,out var e)||__0.king!=null||!Stable(e))return true;
            var c=__0.capital;var a=c.leader;
            if(!Live(a)||a.kingdom!=__0||a.city!=c||!a.isAdult()||a.isInsideSomething()||a.is_unconscious)return true;
            c.removeLeader();a.stopBeingWarrior();__0.setKing(a,false);
            if(__0.king!=a)return true;
            live.crownsKept++;
            ChronicleCrown(e,"王位空缺，首都领袖 "+a.getName()+" 接任");
            return false;
        }
        static bool Partition(Kingdom __0){
            if(!CrownState(__0,out var e)||!Stable(e))return true;
            // Leave the first cultural partition intact. Do not immediately
            // split the same functioning administration again.
            var r=e.R;
            if(r.PartitionTick<0||r.Tick-r.PartitionTick>=300)return true;
            live.crownsKept++;
            ChronicleCrown(e,"王位更迭 · 地方支持新王，暂缓再次分封");
            return false;
        }
        static void CrownEvent(Kingdom __0,System.Reflection.MethodBase __originalMethod){
            if(!HasCrown(__0,out var e))return;
            e.R.PartitionTick=e.R.Tick;live.crownsSplit++;
            ChronicleCrown(e,__originalMethod.Name=="logShatteredCrown"?"碎冠继承 · 王族分封":"王位空缺 · 地方领袖各自立国");
        }
        static bool HasCrown(Kingdom k,out Entry e){
            e=null;
            return live!=null&&!Config.worldLoading&&k!=null&&live.states.TryGetValue(k.id,out e)&&e.Error==null&&e.R!=null&&e.K==k;
        }
        static void SuccessionHooks(Harmony h){
            var type=typeof(Kingdom).Assembly.GetType("ai.behaviours.KingdomBehCheckKing");
            h.Patch(AccessTools.Method(type,"checkKingdomChaos"),prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(Vacancy)));
            h.Patch(AccessTools.Method(type,"checkShatteredCrownEvent"),prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(Partition)));
            foreach(var id in new[]{"logShatteredCrown","logFracturedKingdom"})
                h.Patch(AccessTools.Method(typeof(WorldLog),id),postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(CrownEvent)));
        }
    }
}
