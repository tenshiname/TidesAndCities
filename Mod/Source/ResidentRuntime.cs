using System;
using System.Collections.Generic;
using life.taxi;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        struct Candidate
        {
            public Actor Unit;
            public long Id;
            public int Health;
            public Neighbour History;
        }
        readonly List<Candidate> candidates=new List<Candidate>();
        static bool OnDuty(TownLife t,Works shop,Realm r,long id){
            if(t.Worker==id||t.Plan.Worker==id||shop!=null&&shop.Worker==id)return true;
            foreach(var line in r.Forts)if(line.Employs(id))return true;
            return false;
        }
        static bool ResidentReady(Actor a,City town,Entry e,TownLife t,Works shop){
            return Live(a)&&a.kingdom==e.K&&a.city==town&&a.is_profession_citizen&&a.isAdult()&&
                !a.asset.is_boat&&!a.isInsideSomething()&&!a.is_unconscious&&!a.isCarryingResources()&&
                !a.isTask("chop_trees")&&TaxiManager.getRequestForActor(a)==null&&
                !OnDuty(t,shop,e.R,a.getID());
        }
        static int Routine(int kind,int level){
            for(int n=level;n>0;n--)if(Destination(n)==kind)return n;
            return 0;
        }
        static WorldTile Address(City town,TownLife t,int kind,long building){
            if(building==0)return town.getTile();
            var lot=t.Plan.Lots[kind];
            if(lot==null||lot.Id!=building)return null;
            var tile=Point(lot.Tile);
            if(tile==null||!CivicMatch(tile.building,kind)||tile.building.getID()!=building)return null;
            return Door(tile,town);
        }
        static bool WalkIn(Actor a,WorldTile point,int elapsed){
            // Allow a small queue around the entrance. Don't cancel native
            // movement every frame; periodically redirect a wandering visitor.
            if(D(a.current_tile,point)<=10)return true;
            if(!a.is_moving||elapsed%5==0)a.goTo(point);
            return false;
        }
        void ArrangeVisit(Entry e,City town,TownLife t,Works shop,int level,int now,bool fed){
            var life=t.Residents;
            if(life.Active.Count>=life.Places(t.Population,t.Level(TownLife.Urban)))return;
            candidates.Clear();
            foreach(var a in e.Local(town.id)){
                if(!Free(a,town)||t.Migration.Trip?.Actor==a.getID()||life.Busy(a.getID())||!ResidentReady(a,town,e,t,shop))continue;
                long id=a.getID();
                candidates.Add(new Candidate{Unit=a,Id=id,History=life.Find(id),
                    Health=100*a.getHealth()/Math.Max(1,a.getMaxHealth())});
            }
            if(candidates.Count==0)return;
            int kind=-1,best=-1;
            long client=0,provider=0,building=0;
            for(int k=0;k<5;k++){
                if(!fed&&k!=CivicPlan.Granary&&k!=CivicPlan.Clinic)continue;
                bool busy=false;foreach(var job in life.Active)if(job.Kind==k){busy=true;break;}
                if(busy)continue;
                long site=t.Plan.Lots[k]?.Id??0;
                // A camp can still share a meal. Advanced services require a
                // real venue; no phantom doctor or teacher at an empty site.
                if(site==0&&k!=CivicPlan.Housing||site==0&&level<1)continue;
                if(k==CivicPlan.Granary&&(e.R.Store(t.City)?.Food??0)<=12)continue;
                var dest=Address(town,t,k,site);if(dest==null)continue;
                int top=-1,second=-1,first=-1,backup=-1;
                long guest=0,alternate=0,staff=0,relief=0;
                foreach(var c in candidates){
                    if(!dest.isSameIsland(c.Unit.current_tile))continue;
                    int distance=(int)Math.Sqrt(D(c.Unit.current_tile,dest));
                    int want=DailyLife.Desire(c.History,c.Id,k,now,c.Health,distance);
                    if(want>=0&&k==CivicPlan.Granary&&c.Unit.isHungry())want+=50;
                    if(want>=0&&k==CivicPlan.Market&&c.Unit.money>=3&&!c.Unit.isHungry())want+=12;
                    if(want>top){second=top;alternate=guest;top=want;guest=c.Id;}
                    else if(want>second){second=want;alternate=c.Id;}
                    if(k==CivicPlan.Housing)continue;
                    int fit=DailyLife.Aptitude(c.History,c.Id,k,now,c.Health,distance);
                    if(fit>=0&&c.Unit.money<2)fit+=8;
                    if(fit>first){backup=first;relief=staff;first=fit;staff=c.Id;}
                    else if(fit>backup){backup=fit;relief=c.Id;}
                }
                if(guest==0)continue;
                if(k!=CivicPlan.Housing){
                    if(staff==0)continue;
                    if(guest==staff){
                        if(alternate!=0&&(relief==0||second+first/3>top+backup/3)){top=second;guest=alternate;}
                        else {first=backup;staff=relief;}
                    }
                    if(staff==0)continue;
                    top+=first/3;
                }
                // Rotating demand prevents a busy market from displacing classes.
                if((now/4+t.City)%5==k)top+=24;
                if(top<=best)continue;
                kind=k;best=top;client=guest;provider=staff;building=site;
            }
            if(kind>=0)life.Book(kind,client,provider,building,now);
        }
        void ResolveVisit(Entry e,TownLife t,Works shop,Appointment job,Actor guest,Actor staff,int level){
            var r=e.R;var life=t.Residents;int k=job.Kind;
            int routine=Routine(k,level);
            string task=routine>0?Leisure[routine-1]:DailyLife.Tasks[k];
            int bonus=t.Plan.Tier(k)/3+(life.Find(job.Staff)?.Learned??0)/4;
            string result;
            if(k==CivicPlan.Market){
                int income=2+bonus+t.Level(TownLife.Trade)/2+(r.Has(Art.Charter)?3:0);
                r.Credits=Math.Min(600,r.Credits+income);r.Goods++;t.Market.Collect();
                result=MarketPayment(t,guest,staff)?"成交 1 金":"以物易物";
            }else if(k==CivicPlan.School){
                r.Contact.Lesson(r);
                int old=r.Lessons;
                r.Lessons=Math.Min(12,old+2+bonus+t.Level(TownLife.School)/3);
                result="学识提升";
            }else if(k==CivicPlan.Granary){
                var stock=r.Store(t.City);
                if(stock==null||stock.Food<=12){life.Close(job,false,r.Tick);return;}
                stock.Food--;result="领粮 1 份";
            }else{
                int need=Math.Max(0,guest.getMaxHealth()-guest.getHealth());
                int treatment=k==CivicPlan.Clinic?5+bonus*2+t.Level(TownLife.Health):1+bonus;
                if(k==CivicPlan.Clinic&&need>treatment&&shop!=null&&shop.X>=0&&!shop.Relocating&&
                    shop.Parts>2&&shop.Spend())treatment+=6;
                if(r.Has(Art.Herb))treatment+=2;
                int before=guest.getHealth();
                if(need>0)guest.restoreHealth(Math.Min(need,treatment));
                int healed=Math.Max(0,guest.getHealth()-before);life.Healing+=healed;
                result=healed>0?"恢复 "+healed+" 生命":"缓解疲劳";
            }
            life.Close(job,true,r.Tick);
            if(staff!=null&&k!=CivicPlan.Market)PayShift(t,guest.city,staff);
            if(job.Building!=0)t.Plan.Served++;
            r.Lineage.Inspire(k==CivicPlan.School?1:0);
            life.News=guest.getName()+" · "+task+" · "+result;
            r.Note=life.News;
        }
        void RunResidents(Entry e,City town,TownLife t,Works shop,Fort fort){
            int now=e.R.Tick,level=t.LocalLife(e.R.Tech[2]);
            var life=t.Residents;
            if(town.isInDanger()||fort!=null&&fort.Rest>0){
                if(life.Active.Count>0){life.Interrupt();life.News="城市遇袭 · 暂停活动";}
                return;
            }
            bool fed=town.hasAnyFood();
            if((now+town.id)%4==0&&(level>0||t.Plan.Count()>0))ArrangeVisit(e,town,t,shop,level,now,fed);
            for(int i=life.Active.Count-1;i>=0;i--){
                var job=life.Active[i];int age=now-job.Start;
                var guest=World.world.units.get(job.Guest);
                var staff=job.Staff==0?null:World.world.units.get(job.Staff);
                var target=Address(town,t,job.Kind,job.Building);
                if(age<0||age>28||target==null||(!fed&&job.Kind!=CivicPlan.Clinic&&job.Kind!=CivicPlan.Granary)||
                    !ResidentReady(guest,town,e,t,shop)||!guest.current_tile.isSameIsland(target)||
                    job.Staff>0&&(!ResidentReady(staff,town,e,t,shop)||!staff.current_tile.isSameIsland(target))||
                    job.Kind==CivicPlan.Clinic&&guest.getHealth()>=guest.getMaxHealth()){
                    life.Close(job,false,now);continue;
                }
                bool here=WalkIn(guest,target,age),ready=staff==null||WalkIn(staff,target,age);
                bool finished=job.Arrive(here,ready);
                if(staff!=null)marks.Add(new Mark(staff.current_tile,DailyLife.Roles[job.Kind],Gold,40+job.Kind));
                if(!here||finished||staff==null)marks.Add(new Mark(guest.current_tile,DailyLife.Tasks[job.Kind],Mint,40+job.Kind));
                if(finished)ResolveVisit(e,t,shop,job,guest,staff,level);
            }
        }
    }
}
