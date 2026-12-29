using System;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        void PrepareTowns(Entry e){
            var r=e.R;
            if(r.Tick%12==0||r.Towns.Count!=e.K.cities.Count)
                r.Towns.RemoveAll(t=>CouncilCity(e,t.City)==null);
            int largest=-1;e.Hub=-1;
            foreach(var town in e.K.cities){
                int n=town.getPopulationPeople();
                if(n>largest||n==largest&&town.id<e.Hub){largest=n;e.Hub=town.id;}
            }
            e.Development=r.NationalEra();
        }
        TownLife AdvanceTown(Entry e,City town,WorldTile center,Works shop,Fort fort){
            var r=e.R;var life=r.DistrictLife(town.id);
            bool first=life==null;
            if(first){life=new TownLife{City=town.id};r.Towns.Add(life);}
            bool survey=first||(r.Tick+town.id)%12==0;
            bool active=shop!=null&&shop.X>=0&&!shop.Relocating;
            if(survey||!life.Overseen){
                int buildings=0,ports=0,closed=0;
                foreach(var b in town.buildings)
                    if(b!=null&&b.current_tile!=null&&b.isUsable()&&!Stone(b))buildings++;
                foreach(var b in e.Ports)if(b.city==town){ports++;if(admiral.Closed(b.getID()))closed++;}
                var s=new TownSurvey{Population=town.getPopulationPeople(),Buildings=buildings+life.Plan.Count(),
                    Workshop=active?shop.Tier:0,Wood=town.amount_wood,Parts=active?shop.Parts:0,
                    Family=r.Lineage.Family,Organization=(r.Tech[3]+e.Development)/2,
                    Fed=town.hasAnyFood(),Attack=town.isInDanger()||fort!=null&&fort.Rest>0,
                    Capital=town.id==e.Hub,Port=ports>0,Blockade=ports>0&&closed==ports};
                life.Overseen=true;
                if(!survey){life.Survey=s;return life;}
                life.Observe(s);life.Choose(r.Tech);
                if(life.Project<0){life.Worker=0;return life;}
                if(life.Worker==0){
                    var resident=Volunteer(e,town,center);
                    if(resident==null)return life;
                    life.Worker=resident.getID();life.Lease=10;
                }
            }
            if(life.Worker==0)return life;
            var a=World.world.units.get(life.Worker);
            if(--life.Lease<0||!Live(a)||a.city!=town||!a.is_profession_citizen||!a.isAdult()||
                a.is_unconscious||a.isInsideSomething()||a.isCarryingResources()||a.isTask("chop_trees")||
                !town.hasAnyFood()||town.isInDanger()||fort!=null&&fort.Rest>0||
                r.Shops.Exists(b=>b.Worker==life.Worker)||r.Forts.Exists(f=>f.Employs(life.Worker))){
                life.Worker=0;return life;
            }
            if(D(a.current_tile,center)>25){
                if(!a.is_moving&&life.Lease==9)a.goTo(center);
                life.Note=TownLife.Names[life.Project]+" · 居民前往城心";
                return life;
            }
            int project=life.Project;
            life.Worker=0;
            if(life.Visit(r.Tech,cost=>{
                if(cost==2)return active&&shop.Parts>1&&shop.Spend();
                if(town.amount_wood<=6)return false;
                town.takeResource("wood",1);return true;
            })){
                life.Residents.Labour(a.getID(),r.Tick);PayShift(life,town,a);
                marks.Add(new Mark(a.current_tile,(life.Shock>0?"重建":"推广")+TownLife.Names[project],Mint));
                if(life.Project<0){
                    r.Note=town.name+" · "+life.Event;
                    r.Lineage.Inspire(project==TownLife.School?1:0);
                }
            }
            return life;
        }
    }
}
