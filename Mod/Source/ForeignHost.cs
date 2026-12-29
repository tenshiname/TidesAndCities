using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        const string HostKey="tides.campaign.1";
        sealed class HostWar {
            public long Invader,Target,Home,Goal;
            public int Budget,Sent,Wave,Start,Level,Next,Peak,BaseCities,BaseMen,Damage,Breaks,X,Y,HX,HY;
            public string Phase,Name,GoalName;
            public bool Finished,Waiting;
            public HashSet<long> Legion=new HashSet<long>();
            public int Rations,Alive;
        }
        // The expedition brings its own stores. Civilian food and native levy caps
        // still apply to every soldier outside the finite, tracked invasion roster.
        internal static void RegisterHost(){
            new HarmonyLib.Harmony("tides.cities.supply").Patch(
                HarmonyLib.AccessTools.Method(typeof(City),"checkIfWarriorStillOk",new[]{typeof(Actor)}),
                prefix:new HarmonyLib.HarmonyMethod(typeof(TidesRuntime),nameof(HostRations)));
        }
        static bool HostRations(City __instance,Actor __0,ref bool __result){
            var war=live?.hostWar;
            if(war==null||war.Finished||war.Rations<=0||!Live(__0)||__0.city!=__instance||
                __0.kingdom?.data==null||war.Invader!=__0.kingdom.id||!war.Legion.Contains(__0.getID()))return true;
            __result=true;return false;
        }
        HostWar hostWar;
        int intensity=1;
        long defendId=-1;
        bool coastMode,planting;
        WorldTile beach;
        string expeditionNote="";
        static readonly string[] dangerNames={"试探","强敌","浩劫"};
        bool CampaignLive=>hostWar!=null&&!hostWar.Finished;
        void ReadHost(Kingdom k){
            if(CampaignLive)return;
            string json;k.data.get(HostKey,out json,"");if(string.IsNullOrEmpty(json)||json.Length>16384)return;
            try{
                var v=JsonConvert.DeserializeObject<HostWar>(json);
                if(v!=null&&v.Legion!=null&&v.Legion.Count<=480&&v.Invader==k.id&&v.Target!=k.id&&v.Budget>0&&v.Budget<=480&&v.Sent>=0&&v.Sent<=v.Budget&&
                    v.Level>=0&&v.Level<=2&&(!v.Finished||hostWar==null))hostWar=v;
            }catch(JsonException){Debug.LogWarning("[Tides] ignored invalid campaign");}
        }
        void CancelLanding(){
            beach=null;planting=false;defendId=-1;
            if(drop==null&&dropSurface!=null)dropSurface.gameObject.SetActive(false);
        }
        void PickLanding(Entry target){
            if(target==null||target.Error!=null||CampaignLive)return;
            drop=null;beach=null;planting=true;defendId=target.R.Owner;placement="";
            ScrollWindow.moveAllToRightAndRemove(false);
        }
        bool LandingValid(Entry target,WorldTile t){
            if(!Land(t)||t.zone==null||t.hasBuilding()){placement="需要空旷可通行陆地";return false;}
            if(coastMode){
                if(t.zone_city==null||!target.K.cities.Contains(t.zone_city)||t.zone_city==target.K.capital||target.K.cities.Count<2){
                    placement="请选择目标国的一座非首都城市";return false;
                }
            }else if(t.zone_city!=null||!t.zone.canStartCityHere()||!t.zone.isGoodForNewCity()){
                placement="请选择适合建城的无主土地，或改用边城起事";return false;
            }
            foreach(var c in target.K.cities)
                if(c!=t.zone_city&&c.getTile()!=null&&t.isSameIsland(c.getTile()))return true;
            placement="落点必须与目标国另一座城市有陆路连接";return false;
        }
        void ChooseBeach(WorldTile t){
            if(!planting)return;
            if(!states.TryGetValue(defendId,out var defender)||defender.Error!=null||CampaignLive){CancelLanding();return;}
            if(!LandingValid(defender,t)){beach=null;return;}
            if(beach!=t){
                beach=t;placement="再次点同一格确认："+(coastMode?t.zone_city.name+" 将脱离原国":"建立新国家")+"，向 "+defender.Name+" 宣战";return;
            }
            LaunchHost(defender,t);
        }
        static readonly Action<Actor> RefreshAge=HarmonyLib.AccessTools.MethodDelegate<Action<Actor>>(
            HarmonyLib.AccessTools.Method(typeof(Actor),"calcAgeStates"));
        static void ArriveOfAge(Actor a){
            if(a==null||a.subspecies==null||!(a.getData() is ActorData info))return;
            int years=(int)Math.Ceiling(a.subspecies.age_adult)+3;
            info.age_overgrowth+=Math.Max(0,years-a.getAge());
            RefreshAge(a);
        }
        void LaunchHost(Entry target,WorldTile t){
            var w=World.world;
            int amount=AtlasRules.ArmySize(target.K.getPopulationPeople(),target.Army.Total,intensity);
            var goal=target.K.capital;
            if(goal==null||goal.getTile()==null||!goal.getTile().isSameIsland(t)){
                goal=null;foreach(var c in target.K.cities)if(c!=t.zone_city&&c.getTile()!=null&&c.getTile().isSameIsland(t)){goal=c;break;}
            }
            if(goal==null){placement="找不到同岛目标";return;}
            City home=t.zone_city;
            CancelLanding();
            var leader=w.units.spawnNewUnitByPlayer("orc",t);
            if(leader==null){expeditionNote="先遣队未能登陆";return;}
            ArriveOfAge(leader);
            Kingdom enemy;
            if(coastMode){
                enemy=w.kingdoms.makeNewCivKingdom(leader);
                if(enemy!=null&&enemy!=target.K){home.joinAnotherKingdom(enemy,true,false);leader.joinCity(home);}
            }else{
                if(!leader.buildCityAndStartCivilization()){expeditionNote="原版建城失败，只留下先遣者";return;}
                home=leader.city??t.zone_city;enemy=leader.kingdom;
            }
            if(enemy==null||enemy==target.K||!enemy.isCiv()){expeditionNote="未建立独立据点";return;}
            var realm=Realm.Load(enemy.id,null);
            realm.Tech=(int[])target.R.Tech.Clone();realm.Credits=100;
            enemy.data.set(Realm.DataKey,realm.Save());
            // The new kingdom joins the native city index on the next simulation update.
            var g=goal.getTile();
            hostWar=new HostWar{Waiting=true,Invader=enemy.id,Target=target.K.id,Home=home?.id??-1,Goal=goal.id,Budget=amount,
                Level=intensity,Start=clock,Next=clock,Name=enemy.name,GoalName=goal.name,BaseCities=target.K.cities.Count,
                BaseMen=target.Army.Total,X=g.x,Y=g.y,HX=t.x,HY=t.y,Phase="先锋登陆"};
            enemy.data.set(HostKey,JsonConvert.SerializeObject(hostWar));
            expeditionNote=enemy.name+" 在 "+target.Name+" 边境集结";
            diary.Add(clock,NewsKind.Campaign,enemy.id,hostWar.Home,t.x,t.y,expeditionNote);
            VisitSite(t.x,t.y,expeditionNote,null);
        }
        void MusterHost(HostWar war,Entry from,City home){
            if(war.Sent>=war.Budget||war.Next>clock)return;
            var t=home.getTile();if(t==null)return;
            int quota=AtlasRules.Wave(war.Budget,war.Sent);
            int before=war.Sent;
            for(int i=0;i<81&&war.Sent-before<quota;i++){
                int k=(i*23+war.Wave*7)%81;
                var spot=Tile(t.x+k%9-4,t.y+k/9-4);
                if(!Land(spot)||spot.hasBuilding()||!spot.isSameIsland(t))continue;
                var a=World.world.units.spawnNewUnitByPlayer("orc",spot);
                if(a==null)continue;
                ArriveOfAge(a);
                if(a.city!=home)a.joinCity(home);
                if(a.city!=home)continue;
                home.setUnitMetas(a);
                if(war.Sent%6!=0){
                    war.Legion.Add(a.getID());
                    war.Rations+=18;
                    home.makeWarrior(a);
                }
                war.Sent++;
            }
            if(war.Sent>before){
                war.Wave++;
                home.addResourcesToRandomStockpile("wood",8);
                SupplyFood(home,"wheat",12);
                var d=from.R.Store(home.id);
                if(d!=null){d.Food=Math.Min(Depot.FoodMax,d.Food+10);d.Ammo=Math.Min(Depot.AmmoMax,d.Ammo+8);}
            }
            war.Next=clock+3;
        }
        void AdvanceHost(){
            var v=hostWar;if(v==null||v.Finished)return;
            states.TryGetValue(v.Invader,out var from);states.TryGetValue(v.Target,out var enemy);
            if(v.Waiting){
                if(from==null||from.K.cities.Count==0||enemy==null){
                    if(clock-v.Start>12){v.Finished=true;expeditionNote="集结失败 · 据点或目标已消失";}
                    return;
                }
                if(CouncilCity(from,v.Home)==null)v.Home=from.K.cities[0].id;
                v.Waiting=false;
                if(!Hostile(v.Invader,v.Target))World.world.wars.newWar(from.K,enemy.K,WarTypeLibrary.whisper_of_war);
                expeditionNote=from.Name+" 向 "+enemy.Name+" 宣战";
                v.Next=clock+1;
                from.K.data.set(HostKey,JsonConvert.SerializeObject(v));return;
            }
            bool lost=from==null||from.Error!=null;
            bool taken=!lost&&CouncilCity(from,v.Goal)!=null;
            bool ended=lost||taken||enemy==null||enemy.Error!=null||!Hostile(v.Invader,v.Target);
            if(!ended){
                var home=CouncilCity(from,v.Home);
                if(home!=null)MusterHost(v,from,home);
                int alive=0;bool feed=(clock-v.Start)%7==0;
                foreach(var id in v.Legion){
                    var a=World.world.units.get(id);
                    if(!Live(a)||a.kingdom!=from.K)continue;
                    alive++;
                    if(v.Rations>0&&a.city!=null&&a.isAdult()&&!a.is_profession_king&&!a.is_profession_leader){
                        if(feed){a.addNutritionFromEating(15,false,false);v.Rations--;}
                        if(a.is_profession_citizen&&a.isInStablePlace())a.city.makeWarrior(a);
                    }
                }
                v.Alive=alive;
                v.Peak=Math.Max(v.Peak,from.Army.Total);
                if((clock-v.Start)%6==0){
                    int count=0;var g=Tile(v.X,v.Y);
                    if(g!=null)foreach(var a in from.K.getUnits()){
                        if(count>=48)break;
                        if(!Soldier(a,from.K)||a.is_moving||D(a.current_tile,g)<=100||!a.current_tile.isSameIsland(g))continue;
                        count++;a.goTo(g);
                    }
                }
            }
            Front hot=Hotspot(v);
            var phase=AtlasRules.Phase(ended,lost,taken,hot!=null&&hot.Breaches>0,hot!=null,v.Sent,v.Budget);
            if(taken&&v.Goal!=enemy?.K.capital?.id)phase="夺取目标";
            if(phase!=v.Phase){
                v.Phase=phase;
                diary.Add(clock,ended?NewsKind.Result:NewsKind.Campaign,v.Invader,-1,hot?.X??v.X,hot?.Y??v.Y,
                    v.Name+" · "+phase+" · "+v.GoalName+(ended?"  投入 "+v.Sent+"  破口 "+v.Breaks:""));
            }
            v.Finished=ended;
            if(!lost)from.K.data.set(HostKey,JsonConvert.SerializeObject(v));
        }
        Front Hotspot(HostWar v){
            Front best=null;
            foreach(var f in diary.Active){
                if(!f.Announced)continue;
                if(f.Siege?f.City!=v.Goal:!(f.A==v.Invader&&f.B==v.Target||f.A==v.Target&&f.B==v.Invader))continue;
                if(best==null||f.Last>best.Last||f.Last==best.Last&&f.Blows>best.Blows)best=f;
            }
            return best;
        }
    }
}