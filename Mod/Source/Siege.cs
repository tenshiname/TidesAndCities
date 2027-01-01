using System;
using System.Collections.Generic;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static bool OnCoast(Contact a,WallCell c)
        {
            var sea=Tile(a.X,a.Y);if(sea==null)return false;
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
            {
                var t=Tile(c.X+dx,c.Y+dy);
                if(t!=null&&t.Type.ocean&&sea.isSameIsland(t))return true;
            }
            return false;
        }
        readonly Dictionary<int,List<Actor>> shoreUnits=new Dictionary<int,List<Actor>>();
        readonly HashSet<Actor> shelled=new HashSet<Actor>();
        int troopFire,wallFire,portFire,denials;

        // Walk from navigable water toward the objective. Islands, ridges and
        // intact intermediate masonry screen the troops or the second wall.
        bool ClearLane(Contact a,int x,int y)
        {
            int dx=x-a.X,dy=y-a.Y,n=Math.Max(Math.Abs(dx),Math.Abs(dy)),land=0;
            for(int i=1;i<=n;i++){
                var t=Tile(a.X+(int)Math.Round((double)i*dx/n),a.Y+(int)Math.Round((double)i*dy/n));
                if(t==null||t.Type.mountains)return false;
                if(t.Type.ocean){if(land>0)return false;continue;}
                if(++land>Littoral.Inland(a)||i<n&&HighWall(t.building))return false;
            }
            return true;
        }
        readonly HashSet<Kingdom> raiders=new HashSet<Kingdom>();
        int shoreIndexTick=-1;
        // A collision in the 64-bit mask only costs a full search; diplomacy
        // and line of sight are still verified on the exact actors.
        readonly Dictionary<int,ulong> warCells=new Dictionary<int,ulong>();
        bool NearArmy(Entry e,WorldTile p,int radius){
            if(shoreIndexTick!=clock)return true;
            for(int x=(p.x-radius)>>4;x<=(p.x+radius)>>4;x++)
            for(int y=(p.y-radius)>>4;y<=(p.y+radius)>>4;y++)
                if(warCells.TryGetValue(Site.Key(x,y),out ulong ids)&&(ids&e.Opponents)!=0)return true;
            return false;
        }
        void IndexShoreUnits()
        {
            if(shoreIndexTick==clock)return;
            shoreIndexTick=clock;shelled.Clear();warCells.Clear();
            foreach(var bucket in shoreUnits.Values)bucket.Clear();
            foreach(var k in raiders)foreach(var unit in k.getUnits()){
                if(!Live(unit)||unit.kingdom!=k||unit.asset.is_boat||unit.asset.flying||unit.isInsideSomething()||!Land(unit.current_tile))continue;
                var t=unit.current_tile;int key=Site.Key(t.x>>4,t.y>>4);
                if(!shoreUnits.TryGetValue(key,out var bucket))shoreUnits[key]=bucket=new List<Actor>();
                bucket.Add(unit);
            }
            foreach(var e in current)if(e.Error==null&&(e.War||e.UnderRaid))
            foreach(var unit in e.Troops){
                if(!Soldier(unit,e.K)||!Land(unit.current_tile))continue;
                var t=unit.current_tile;int key=Site.Key(t.x>>4,t.y>>4);
                warCells.TryGetValue(key,out ulong mask);
                warCells[key]=mask|(1UL<<(int)(e.K.id&63));
                List<Actor> bucket;
                if(!shoreUnits.TryGetValue(key,out bucket))shoreUnits[key]=bucket=new List<Actor>();
                bucket.Add(unit);
            }
        }
        Actor ShoreTarget(Contact a)
        {
            int range=Littoral.SupportRange(a),best=int.MaxValue;
            Actor target=null;
            for(int i=(a.X-range)>>4;i<=(a.X+range)>>4;i++)
            for(int j=(a.Y-range)>>4;j<=(a.Y+range)>>4;j++){
                List<Actor> bucket;
                if(!shoreUnits.TryGetValue(Site.Key(i,j),out bucket))continue;
                foreach(var u in bucket){
                    if(shelled.Contains(u)||!Live(u)||u.is_invincible||u.kingdom==null||!Hostile(a.Nation,u.kingdom.id))continue;
                    var t=u.current_tile;
                    int dx=t.x-a.X,dy=t.y-a.Y,d=dx*dx+dy*dy;
                    if(d>range*range||d>=best||HighWall(t.building)||!ClearLane(a,t.x,t.y))continue;
                    target=u;best=d;
                }
            }
            return target;
        }
        void ShoreReport(Contact a,long enemy,string order,int x,int y)
        {
            rounds++;hits++;a.Ship.Hits++;
            string line=(1+clock/60)+"年  "+a.Ship.CallSign+" → "+order+" ("+x+","+y+")";
            Remember(a.Ship.Log,line,7);Remember(liveEvents,line,32);
            var war=Conflict(a.Nation,enemy);
            if(war!=null){
                var j=ReadLog(war);j.Shots++;j.Hits++;j.Last=clock;
                Remember(j.Rows,line,24);changedWars.Add(war);
            }
            actions.Record(clock,war==null?-1:war.id,a.Nation,enemy,a,null,true,false,true).Latest=line;
            if(a.Plan.Hull.Era>=7)coastalFire.Add(new[]{a.X,a.Y,x,y});
            else TraceBeach(a,x,y);
            SoundAt(a.X,a.Y,a.Plan.Hull.Era<7?Cue.Bow:Cue.Gun);
        }
        bool FireOnTroops(Contact a)
        {
            var u=ShoreTarget(a);if(u==null)return false;
            var t=u.current_tile;long enemy=u.kingdom.id;
            int d=(a.X-t.x)*(a.X-t.x)+(a.Y-t.y)*(a.Y-t.y);
            int damage=Littoral.Volley(a,d,u.getMaxHealth());
            if(damage==0)return false;
            damage=Math.Min(damage,u.getHealth());shelled.Add(u);
            HurtTroop(u,damage,false,a.Nation,"舰炮");
            if(Live(u))u.stopMovement();
            troopFire++;
            ShoreReport(a,enemy,a.Ship.Task+" · "+SideName(enemy)+" −"+damage,t.x,t.y);
            return true;
        }
        bool FireOnFort(Contact a)
        {
            if(a.Plan.Hull.Era<7||a.Job!=Duty.Line&&a.Job!=Duty.Escort)return false;
            int best=int.MaxValue,index=-1,range=Littoral.SupportRange(a);
            Fort chosen=null;Entry target=null;
            var op=states[a.Nation].R.Expedition;
            foreach(var e in current){
                if(e.Error!=null||!e.War||!Hostile(a.Nation,e.K.id))continue;
                foreach(var f in e.R.Forts){
                    if(f.Cells==null||f.Earthwork||Math.Abs(f.X-a.X)>f.Radius+range||Math.Abs(f.Y-a.Y)>f.Radius+range)continue;
                    for(int i=0;i<f.Cells.Length;i++){
                        var c=f.Cells[i];int dx=c.X-a.X,dy=c.Y-a.Y,d=dx*dx+dy*dy;
                        if(d>range*range||!f.Intact(i))continue;
                        bool beach=op!=null&&op.Enemy==e.K.id&&f.Route[i]==op.Beach;
                        bool gun=batteries.Contains(f.Route[i]);
                        int score=d+f.Hp[c.Part]*3-(beach?6000:gun?3000:c.Gate?600:0);
                        if(score>=best||!Occupied(Point(f.Route[i]))||!ClearLane(a,c.X,c.Y))continue;
                        best=score;index=i;chosen=f;target=e;
                    }
                }
            }
            if(chosen==null)return false;
            int damage=CoastalCombat.Bombard(a,chosen,index);
            if(damage<=0)return false;
            var cell=chosen.Cells[index];bool breach=chosen.Hp[cell.Part]==0;
            if(breach){
                breachCount++;
                for(int i=chosen.First(cell.Part);i<chosen.End(cell.Part);i++)batteries.Remove(chosen.Route[i]);
            }
            WallImpact(chosen,cell,damage,true,a.Nation);wallFire++;
            ShoreReport(a,target.K.id,TownName(target,chosen.City)+(breach?" 海防线被击穿":" 压制岸防")+" −"+damage,cell.X,cell.Y);
            return true;
        }
        void ReturnFire()
        {
            bool indexed=false;
            foreach(var a in fleet){
                if(!Littoral.Ready(a))continue;
                if(FireOnFort(a))continue;
                if(!indexed){IndexShoreUnits();indexed=true;}
                if(FireOnTroops(a))continue;
                foreach(var port in admiral.Ports){
                    BattleCommand.Watch state;
                    if(port.Sea!=a.Sea||!Hostile(a.Nation,port.Nation)||
                        !admiral.Watches.TryGetValue(port.Id,out state))continue;
                    int dx=port.X-a.X,dy=port.Y-a.Y,range=Littoral.SupportRange(a);
                    if(dx*dx+dy*dy>range*range||!ClearLane(a,port.X,port.Y)||!Littoral.PortAttack(a,state))continue;
                    portFire++;
                    ShoreReport(a,port.Nation,"炮击港区 · "+(state.Closed?"港口封锁":"封锁进度 "+state.Pressure+"/6"),port.X,port.Y);
                    break;
                }
            }
        }
        readonly List<long> retired=new List<long>();
        readonly Dictionary<long,int> lastImpact=new Dictionary<long,int>();
        void CleanLedger()
        {
            // Release stale actor references immediately, including a kill just before a save.
            foreach(var e in current)if(e.Error==null)
                e.R.Ships.RemoveAll(v=>!actors.ContainsKey(v.Id)||!Live(actors[v.Id]));
            retired.Clear();
            foreach(var pair in lastImpact)
                if(clock-pair.Value>16||!actors.ContainsKey(pair.Key))retired.Add(pair.Key);
            foreach(long id in retired){lastImpact.Remove(id);lastEnemy.Remove(id);lastGunner.Remove(id);}
            if(clock%120!=0)return;
            retired.Clear();
            foreach(var pair in previousCities)
            {
                Entry e;
                if(!states.TryGetValue(pair.Value,out e)||!e.K.cities.Exists(c=>c.id==pair.Key))retired.Add(pair.Key);
            }
            foreach(long id in retired)previousCities.Remove(id);
            // Historical rows live on war.data. Evict only idle cache entries.
            retired.Clear();
            foreach(var pair in journals)
                if(pair.Key!=focusWar&&clock-pair.Value.Last>1200)retired.Add(pair.Key);
            foreach(long id in retired)journals.Remove(id);
        }
    }
}
