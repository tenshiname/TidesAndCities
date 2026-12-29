using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly Dictionary<City,int> density=new Dictionary<City,int>();
        static int HomeSlots(int original,City city){
            return city!=null&&live!=null&&live.density.TryGetValue(city,out int rate)?
                Production.Slots(original,rate):original;
        }
        static int BuildingSlots(int original,Building home){return HomeSlots(original,home.city);}

        // Use the same per-building value when counting beds and accepting a
        // resident. Leave shared assets, world laws and native free-space math alone.
        static IEnumerable<CodeInstruction> ReadHousing(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod){
            var field=AccessTools.Field(typeof(BuildingAsset),"housing_slots");
            var apply=AccessTools.Method(typeof(TidesRuntime),__originalMethod.DeclaringType==typeof(City)?
                nameof(HomeSlots):nameof(BuildingSlots));
            int sites=0;
            foreach(var op in instructions){
                yield return op;
                if(op.opcode!=OpCodes.Ldfld||!field.Equals(op.operand))continue;
                sites++;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call,apply);
            }
            if(sites!=1)throw new InvalidOperationException("Unexpected housing calculation: "+__originalMethod.Name);
        }
        static void EnableHousing(){
            const string id="tides.cities.housing";
            var h=new Harmony(id);
            foreach(var method in new[]{AccessTools.Method(typeof(City),"updateCityStatus"),AccessTools.Method(typeof(Building),"hasResidentSlots")}){
                var info=Harmony.GetPatchInfo(method);
                if(info==null||!System.Linq.Enumerable.Contains(info.Owners,id))
                    h.Patch(method,transpiler:new HarmonyMethod(typeof(TidesRuntime),nameof(ReadHousing)));
            }
        }
        static readonly FieldInfo FoodStores=AccessTools.Field(typeof(City),"storages");
        static int SupplyFood(City city,string item,int count){
            // Use the same stores the city's food counter reads, including granaries.
            // A full random stockpile must not block delivery to other stores.
            if(!city.hasStorages()||!(FoodStores?.GetValue(city) is IEnumerable<Building> stores))return 0;
            var resource=AssetManager.resources.get(item);
            if(resource==null)return 0;
            int sent=0;
            foreach(var depot in stores){
                if(depot==null||!depot.isUsable())continue;
                while(sent<count&&depot.hasSpaceForResource(resource)){
                    int before=depot.getResourcesAmount(item);
                    depot.addResources(item,1);
                    if(depot.getResourcesAmount(item)<=before)break;
                    sent++;
                }
                if(sent==count)break;
            }
            return sent;
        }
        static bool TakeStone(City city){
            int n=city.amount_stone;
            if(n<=10)return false;
            city.takeResource("stone",1);
            return city.amount_stone<n;
        }
        void RunProduction(Entry e,City city,TownLife t,Works shop,Fort fort){
            var p=t.Output;
            density[city]=p.HousingRate=Production.National(e.R.Tech)+Production.Local(t);
            if((e.R.Tick+city.id)%12!=0)return;
            p.Fields=city.calculated_farm_fields.Count;
            p.Mills=p.Mines=0;
            foreach(var b in city.buildings){
                if(b==null||!b.isUsable())continue;
                var asset=AssetField.GetValue(b) as BuildingAsset;
                if(asset?.type=="type_mine")p.Mines++;
                if(asset?.type=="type_windmill")p.Mills++;
            }
            p.Cycle(t,shop,city.getPopulationPeople(),city.getTotalFood(),city.isInDanger()||e.R.Forts.Exists(w=>w.City==city.id&&w.Rest>0),
                ()=>TakeStone(city),(item,n)=>SupplyFood(city,item,n));
        }
    }
}
