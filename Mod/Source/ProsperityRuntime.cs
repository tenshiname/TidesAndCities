using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly Dictionary<long,TownLife> surveyTowns=new Dictionary<long,TownLife>();
        static bool Civilian(Actor u){
            return Live(u)&&u.isAdult()&&u.is_profession_citizen&&!u.asset.is_boat&&
                !u.is_profession_king&&!u.is_profession_leader&&!u.is_profession_warrior;
        }
        static int CurrentRole(Actor u,TownLife t){
            long id=u.getID();
            if(t.Plan.Worker==id||t.Living.View.WorkshopHand==id)return Census.Craft;
            foreach(var a in t.Residents.Active)if(a.Staff==id){
                if(a.Kind==CivicPlan.Market)return Census.Commerce;
                if(a.Kind==CivicPlan.School||a.Kind==CivicPlan.Clinic)return Census.Study;
                if(a.Kind==CivicPlan.Granary)return Census.Food;
            }
            return Census.Occupation(u.citizen_job?.id);
        }
        static int LivingBand(Actor u){
            return Census.Band(u.money,u.hasHomeBuilding(),u.isHungry(),u.needsFood()&&u.isStarving());
        }
        void SurveyResidents(Entry e){
            var r=e.R;
            // One pass per kingdom, not a population scan per city or UI frame.
            bool due=r.Tick%12==0;
            if(!due&&!r.Towns.Exists(t=>t.Living.View==null))return;
            surveyTowns.Clear();
            foreach(var city in e.K.cities){
                var t=r.DistrictLife(city.id);
                if(t==null||!due&&t.Living.View!=null)continue;
                t.Living.View=new Census{FoodStock=city.getTotalFood(),FoodGoal=Production.Target(city.getPopulationPeople(),t),
                    CityGold=city.amount_gold,Attack=city.isInDanger()||r.Forts.Exists(f=>f.City==city.id&&f.Rest>0),
                    Blockade=t.Survey.Blockade,WorkshopHand=r.Shops.Find(s=>s.City==t.City)?.Worker??0};
                surveyTowns[city.id]=t;
            }
            if(surveyTowns.Count==0)return;
            foreach(var u in e.K.getUnits()){
                if(!Civilian(u)||u.city==null||u.kingdom!=e.K||!surveyTowns.TryGetValue(u.city.id,out var t))continue;
                t.Living.View.Include(u.getID(),u.money,u.hasHomeBuilding(),u.isHungry(),u.needsFood()&&u.isStarving(),
                    u.getHappinessPercent(),CurrentRole(u,t));
            }
            foreach(var t in surveyTowns.Values){
                var l=t.Living;
                // Reload refreshes the view but must not reopen the wage budget.
                if(due||l.Surveys==0)l.Review(l.View,t);
            }
            surveyTowns.Clear();
        }
        // Only completed extra shifts are eligible. Native work and taxes stay native.
        static bool PayShift(TownLife t,City city,Actor worker){
            if(t==null||city==null||!Civilian(worker)||worker.city!=city||city.id!=t.City||city.isInDanger())return false;
            var l=t.Living;
            if(l.Paid||worker.money>=3)return false;
            int before=city.amount_gold;
            if(!l.CanPay(before,city.getPopulationPeople(),worker.money))return false;
            city.takeResource("gold",1);
            if(city.amount_gold!=before-1)return false;
            int wallet=worker.money;worker.addMoney(1);
            if(worker.money!=wallet+1){city.addResourcesToRandomStockpile("gold",1);return false;}
            l.Paid=true;l.Wages++;l.Recent=worker.getName()+"  完工领薪  +1 金";
            return true;
        }
        static bool MarketPayment(TownLife t,Actor buyer,Actor seller){
            if(!Civilian(buyer)||!Civilian(seller)||buyer==seller||buyer.city==null||buyer.city.id!=t.City||
                buyer.city!=seller.city||!Prosperity.CanBuy(buyer.money,seller.money,buyer.isHungry()))return false;
            int from=buyer.money,to=seller.money;
            buyer.spendMoney(1);
            if(buyer.money!=from-1)return false;
            seller.addMoney(1);
            if(seller.money!=to+1){buyer.addMoney(1);return false;}
            t.Living.Payments++;
            t.Living.Recent=buyer.getName()+"  向  "+seller.getName()+"  支付 1 金";
            return true;
        }
    }
}
