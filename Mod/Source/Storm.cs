using System;
using System.Collections.Generic;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        sealed class BatteryCrew
        {
            public int Turns,Men;
            public long Owner,City;
            public int Part;
            public Actor Lead,Engineer;
            public bool Screen;
            public Barrier Wall;
        }
        readonly Dictionary<int,BatteryCrew> teams=new Dictionary<int,BatteryCrew>();
        readonly List<int> obsolete=new List<int>();
        readonly List<int[]> engines=new List<int[]>();
        readonly HashSet<int> wallBlocks=new HashSet<int>();
        bool OpenApproach(WorldTile from,WorldTile center)
        {
            int dx=center.x-from.x,dy=center.y-from.y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            for(int i=0;i<n;i++)
                if(Occupied(Tile(from.x+(int)Math.Round((double)dx*i/n),from.y+(int)Math.Round((double)dy*i/n))))return false;
            return !Occupied(center);
        }
        void AdvanceParty(Entry e,Landing op,City target)
        {
            var center=target.getTile();
            if(center==null||e.R.Tick-op.Changed>=100){FinishInvasion(e,op,"远征部队转交陆军");return;}
            int fighters=0,presentMen=0;Actor spearhead=null;int nearest=int.MaxValue;
            foreach(long id in op.Soldiers)
            {
                var a=World.world.units.get(id);
                if(!Soldier(a,e.K))continue;
                presentMen++;
                int d=D(a.current_tile,center);
                if(a.current_tile.zone_city==target&&d<=36&&OpenApproach(a.current_tile,center)){
                    fighters++;if(d<nearest){spearhead=a;nearest=d;}
                }
                if(d>9&&(!a.is_moving||e.R.Tick%5==0))a.goTo(center);
            }
            if(presentMen==0){FinishInvasion(e,op,"滩头失守");return;}
            if(op.Cargo.Starved()){FinishInvasion(e,op,"滩头断粮 · 转交陆军");return;}
            if(fighters<2||e.R.Tick%3!=0)return;
            int guards=0;
            foreach(var a in states[op.Enemy].K.getUnits())
                if(Soldier(a,states[op.Enemy].K)&&D(a.current_tile,center)<=64)guards++;
            if(AssaultRules.CanOccupy(fighters,guards,fighters>0,Hostile(e.K.id,op.Enemy)))
            {
                int points=Occupation(target,spearhead,Math.Min(5,fighters-guards));
                if(points>0)target.addCapturePoints(e.K,points);
            }
        }
        // Redirect only troops already assaulting a hostile wall, never a
        // passing civilian or a soldier following an unrelated order inland.
        WorldTile BreachExit(Fort f,WorldTile from,int range2){
            if(f?.Cells==null||f.Terrain==null||from==null)return null;
            WorldTile best=null;int cost=range2;
            for(int i=0;i<f.Cells.Length;i++){
                if(!f.Breached(i))continue;
                var c=f.Cells[i];int dx=c.X-from.x,dy=c.Y-from.y,d=dx*dx+dy*dy;
                if(d>cost)continue;
                var gap=Point(f.Route[i]);
                if(!Land(gap)||gap.hasBuilding()||!gap.isSameIsland(from))continue;
                // Target the far lip instead of stopping outside the breach.
                int sx=Math.Sign(f.X-c.X),sy=Math.Sign(f.Y-c.Y);
                if(Math.Abs(f.X-c.X)>=Math.Abs(f.Y-c.Y))sy=0;else sx=0;
                if(dx*sx+dy*sy<0)continue;
                var exit=Tile(c.X+sx,c.Y+sy);
                if(!Land(exit)||exit.hasBuilding()||!exit.isSameIsland(from))continue;
                best=exit;cost=d;
            }
            return best;
        }
        bool ExploitGap(Actor attacker,Barrier face){
            var destination=BreachExit(face.Fort,attacker.current_tile,100);
            if(destination==null)return false;
            attacker.goTo(destination);siegeDetail.Add(attacker);return true;
        }
        Actor FindGunner(BatteryCrew crew,WorldTile target,int era){
            int reach=FieldDoctrine.Reach(era);
            if(reach<=2||era<6&&crew.Wall.Cell.Gate)return null;
            IndexShoreUnits();Actor result=null;int best=reach*reach;
            for(int x=(target.x-reach)>>4;x<=(target.x+reach)>>4;x++)
            for(int y=(target.y-reach)>>4;y<=(target.y+reach)>>4;y++){
                List<Actor> units;
                if(!shoreUnits.TryGetValue(Site.Key(x,y),out units))continue;
                foreach(var u in units){
                    if(!Live(u)||u.kingdom==null||u.kingdom.id!=crew.Owner||siegeDetail.Contains(u)||dispatched.Contains(u.getID())||
                        FieldDoctrine.Branch(u.getID(),era)!=Arm.Sapper||Assigned(states[crew.Owner],u))continue;
                    int d=D(u.current_tile,target);
                    if(d>best||!u.current_tile.isSameIsland(target)||!FieldLane(u.current_tile,target))continue;
                    result=u;best=d;
                }
            }
            return result;
        }
        void LandSieges()
        {
            engines.Clear();obsolete.Clear();
            foreach(var team in teams.Values){team.Men=0;team.Lead=team.Engineer=null;team.Screen=false;}
            if(blocking!=null)
            foreach(var e in current)if(e.Error==null&&e.War)
            {
                foreach(var a in e.K.getUnits())
                {
                    if(!Soldier(a,e.K)||dispatched.Contains(a.getID())||Assigned(e,a)||!Land(a.current_tile))continue;
                    var t=a.current_tile;
                    if(!wallBlocks.Contains(Site.Key(t.x>>3,t.y>>3)))continue;
                    Barrier hit=null;int key=0,best=int.MaxValue;
                    for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)
                    {
                        var p=Tile(t.x+dx,t.y+dy);Barrier b;
                        if(p==null||!blocking.TryGetValue(p,out b)||!b.Enemies.Contains(e.K)||!b.Standing(p))continue;
                        int score=Fort.ApproachCost(dx*dx+dy*dy,b.Fort.Hp[b.Cell.Part],b.Fort.Strength(b.Cell.Part),b.Cell.Gate);
                        if(score>=best||!FieldLane(t,p))continue;
                        hit=b;key=b.Fort.Route[b.Fort.First(b.Cell.Part)];best=score;
                    }
                    if(hit==null)continue;
                    if((clock+a.getID())%4==0&&ExploitGap(a,hit))continue;
                    if(e.Army.Age<3||e.R.Tech[4]<3){
                        // Troops halted just short of a gate have no engine.
                        // Queue a contact strike, not a second independent attack.
                        if((clock+a.getID())%3==0){
                            lock(impacts)if(!impacts.ContainsKey(a))impacts.Add(a,hit);
                        }
                        continue;
                    }
                    BatteryCrew g;
                    if(!teams.TryGetValue(key,out g)||g.City!=hit.Fort.City||g.Owner!=e.K.id||g.Part!=hit.Cell.Part)
                    {
                        if(g!=null&&g.Men>0)continue;
                        teams[key]=g=new BatteryCrew{Owner=e.K.id,City=hit.Fort.City,Part=hit.Cell.Part};
                    }
                    if(g.Lead==null||hit.Cell.Gate){g.Lead=a;g.Wall=hit;}
                    var arm=FieldDoctrine.Branch(a.getID(),e.Army.Age);
                    if(arm==Arm.Sapper)g.Engineer=a;
                    if(arm==Arm.Line||arm==Arm.Pike)g.Screen=true;
                    siegeDetail.Add(a);g.Men++;
                }
            }
            foreach(var pair in teams)
            {
                var g=pair.Value;
                if(g.Men<1||!Live(g.Lead)){obsolete.Add(pair.Key);continue;}
                var b=g.Wall;var fort=b.Fort;
                Entry owner;
                if(!states.TryGetValue(b.Owner,out owner)||!Hostile(g.Owner,b.Owner)||fort.Hp[g.Part]<=0)continue;
                var faction=states[g.Owner];int tech=faction.Army.Age;
                var cell=b.Cell;var site=Tile(cell.X,cell.Y);
                if(g.Engineer==null){
                    g.Engineer=FindGunner(g,site,tech);
                    if(g.Engineer!=null){siegeDetail.Add(g.Engineer);g.Men++;}
                }
                if(g.Men<2){
                    if((clock+g.Lead.getID())%3==0){
                        lock(impacts)if(!impacts.ContainsKey(g.Lead))impacts.Add(g.Lead,b);
                    }
                    obsolete.Add(pair.Key);continue;
                }
                g.Turns++;
                bool trained=g.Engineer!=null;
                var machine=FieldDoctrine.Machine(tech,trained,cell.Gate);
                var start=trained?g.Engineer.current_tile:g.Lead.current_tile;
                // Only a ranged siege piece consumes ammunition. A ram must
                // get into contact and hold a crew together under fire.
                if(machine==Train.Ram){
                    if(D(start,site)>8||g.Turns<3)continue;
                }else if(g.Turns%3==0&&!DrawRounds(faction,g.Engineer??g.Lead,tech>=6?2:1))continue;
                engines.Add(new[]{start.x,start.y,cell.X,cell.Y,tech,g.Turns,(int)machine});
                if(g.Turns%3!=0)continue;
                int guard=0;
                foreach(var defender in owner.K.getUnits())
                {
                    if(!Soldier(defender,owner.K)||D(defender.current_tile,site)>49||!FieldLane(defender.current_tile,site))continue;
                    guard++;if(guard==4)break;
                }
                int blow=FieldDoctrine.SiegeForce(g.Men,tech,guard,cell.Gate,g.Turns,trained,g.Screen);
                var train=Carried(faction,g.Lead);if(train!=null)blow=train.Strength(blow);
                int before=fort.Hp[g.Part];
                blow=Fort.Ram(blow,trained,fort.Tier[g.Part]);
                fort.Contact(clock,cell);fort.StormHits++;
                fort.Assault(g.Part,cell.Gate,owner.R.Impact(cell.Gate,blow));
                WallImpact(fort,cell,before-fort.Hp[g.Part],true);
                SoundAt(start.x,start.y,machine==Train.Ram?Cue.Ram:machine==Train.Thrower?Cue.Bolt:Cue.Gun);
                faction.Army.Strikes++;
                FieldNote(faction,FieldDoctrine.Machine(machine)+" · "+TownName(owner,fort.City)+
                    (cell.Gate?" 城门":" 城墙")+" −"+(before-fort.Hp[g.Part]),site);
                owner.R.Note=TownName(owner,fort.City)+" 遭围攻 · "+g.Men+" 人 · 墙段 "+fort.Hp[g.Part]+"/"+fort.Strength(g.Part);
                if(guard>0&&!g.Lead.is_invincible)
                {
                    fort.ReturnFire(clock,fort.Tier[g.Part]);
                    g.Lead.changeHealth(-Math.Max(1,Math.Min(12,guard*2+fort.Tier[g.Part]/2)-(g.Screen?2:0)));
                    if(g.Lead.getHealth()<=0)g.Lead.checkDeath();
                }
                if(fort.Hp[g.Part]!=0)continue;
                breachCount++;
                string info=TownName(owner,fort.City)+(cell.Gate?" 城门被攻破":" 墙体被击穿");
                owner.R.Note=info;
                var attackers=states[g.Owner];
                attackers.R.BreachReward();attackers.R.Note=info;
                var war=Conflict(g.Owner,b.Owner);
                if(war!=null){
                    var j=ReadLog(war);j.Last=clock;
                    Remember(j.Rows,(clock/60+1)+"年  "+attackers.Name+" · "+info,24);changedWars.Add(war);
                }
                foreach(var a in attackers.K.getUnits())if(Soldier(a,attackers.K)&&D(a.current_tile,site)<=16&&
                    !dispatched.Contains(a.getID())&&!Assigned(attackers,a))a.goTo(site);
            }
            foreach(int key in obsolete)teams.Remove(key);
        }
    }
}
