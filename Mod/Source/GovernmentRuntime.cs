using System;
using System.Collections.Generic;
using NeoModLoader.General;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        const string LoyaltyKey="tides_provincial_government";
        internal static void RegisterGovernment(){
            var table=AssetManager.loyalty_library;
            if(table.get(LoyaltyKey)==null)table.add(new LoyaltyAsset{
                id=LoyaltyKey,translation_key=LoyaltyKey,translation_key_negative=LoyaltyKey+"_strain",
                calc=LocalConsent
            });
        }
        // The native calculator supplies its ordinary score, tooltip and rebellion rules.
        // No callback here mutates the city, creates a plot or calls getLoyalty recursively.
        static int LocalConsent(City city){
            if(live==null||live.fault!=null||city==null||Config.worldLoading||
                !live.previousCities.TryGetValue(city.id,out long owner)||
                !live.states.TryGetValue(owner,out var e)||e.Error!=null||e.R==null||e.K==null||
                e.K.capital==city||!e.K.cities.Contains(city))return 0;
            return e.R.DistrictLife(city.id)?.Office.Effect??0;
        }
        readonly List<FiscalCity> annualDistricts=new List<FiscalCity>();
        readonly Dictionary<long,City> annualCities=new Dictionary<long,City>();
        int CollectGold(FiscalCity district,int amount){
            var city=annualCities[district.Town.City];
            int before=city.amount_gold;
            int request=Math.Min(amount,before-district.Reserve);
            if(request<=0)return 0;
            city.takeResource("gold",request);
            return Math.Max(0,before-city.amount_gold);
        }
        int CivilSupply(FiscalCity district,string resource,int amount){
            return SupplyFood(annualCities[district.Town.City],resource,amount);
        }
        void AnnualCouncil(){
            foreach(var e in current){
                if(e.Error!=null||e.R.Tick<e.R.Fiscal.Next||!e.K.hasCapital())continue;
                var r=e.R;var capital=e.K.capital;
                if(capital==null||!tradeNodes.TryGetValue(capital.id,out var center)||center.Realm!=r)continue;
                annualDistricts.Clear();annualCities.Clear();
                var origin=tradingSites[capital.id];
                foreach(var city in e.K.cities){
                    if(!tradeNodes.TryGetValue(city.id,out var node)||node.Realm!=r)continue;
                    bool crown=city==capital;
                    var point=tradingSites[city.id];
                    int distance=(int)Math.Sqrt(D(origin,point));
                    var route=crown?TradePath.Road:Connection(center,node);
                    bool linked=route==TradePath.Sea||route==TradePath.Road;
                    int native=crown?0:city.getLoyalty(true)-LocalConsent(city);
                    annualCities[city.id]=city;
                    annualDistricts.Add(new FiscalCity{Town=node.Town,Population=node.Population,Food=node.Food,
                        Gold=city.amount_gold,Distance=distance,Loyalty=native,Capital=crown,Linked=linked,
                        Alarm=node.Alarm,Depot=r.Store(city.id),Shop=node.Shop});
                }
                if(r.Fiscal.Settle(r,annualDistricts,e.War,CollectGold,CivilSupply))
                    foreach(var d in annualDistricts)tradeNodes[d.Town.City].Food=d.Food;
            }
            annualDistricts.Clear();annualCities.Clear();
        }
    }
}
