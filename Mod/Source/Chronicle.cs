using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        class Journal
        {
            public int Shots,Hits,LostA,LostB,Last;
            public List<string> Rows=new List<string>();
        }
        const string LedgerKey="tides.action.1";
        readonly Dictionary<long,Journal> journals=new Dictionary<long,Journal>();
        readonly Dictionary<long,long> lastEnemy=new Dictionary<long,long>();
        readonly Dictionary<long,long> lastGunner=new Dictionary<long,long>();
        readonly HashSet<War> changedWars=new HashSet<War>();
        readonly List<string> liveEvents=new List<string>();
        long focusWar=-1;
        readonly Engagements actions=new Engagements();
        readonly List<Engagement> actionRows=new List<Engagement>();
        int actionPage,historyReturn=8;
        bool showLedger;
        void BeginActions()
        {
            actions.Begin(clock);
            // SeaAt indices are rebuilt every tick. Rebind using an actual water tile.
            foreach(var e in actions.Active){
                var t=Tile(e.AnchorX,e.AnchorY);
                e.Sea=t!=null&&t.Type.ocean?SeaAt(t):-1;
            }
        }
        Journal ReadLog(War war)
        {
            Journal j;
            if(!journals.TryGetValue(war.id,out j))
            {
                string raw;war.data.get(LedgerKey,out raw,"");
                try{if(!string.IsNullOrEmpty(raw))j=JsonConvert.DeserializeObject<Journal>(raw);}catch(JsonException){}
                journals[war.id]=j=j??new Journal();
            }
            return j;
        }
        War Conflict(long x,long y)
        {
            Entry a,b;
            if(!states.TryGetValue(x,out a)||!states.TryGetValue(y,out b)||a.K?.data==null||b.K?.data==null)return null;
            return World.world.wars.getWar(a.K,b.K,false);
        }
        static void Remember(List<string> log,string message,int cap)
        {
            log.Insert(0,message);if(log.Count>cap)log.RemoveRange(cap,log.Count-cap);
        }
        void Incident(long nation,Contact b,Contact a,int damage,string action,bool arrival=false)
        {
            if(b==null)return;
            var w=Conflict(nation,b.Nation);
            Entry source;
            string label=a!=null?a.Ship.CallSign:states.TryGetValue(nation,out source)?source.Name:"离队舰";
            string line=(1+clock/60)+"年  "+label+" → "+b.Ship.CallSign+"  "+action+(damage>0?"  −"+damage+"%":"");
            if(a!=null)
            {
                if(damage>0)a.Ship.Hits++;
                Remember(a.Ship.Log,line,7);
            }
            if(damage>0)
            {
                lastImpact[b.Ship.Id]=clock;lastEnemy[b.Ship.Id]=nation;lastGunner[b.Ship.Id]=a==null?-1:a.Ship.Id;
                Remember(b.Ship.Log,line,7);
            }
            Remember(liveEvents,line,32);
            if(w!=null)
            {
                var j=ReadLog(w);if(!arrival)j.Shots++;if(damage>0)j.Hits++;
                j.Last=clock;Remember(j.Rows,line,24);changedWars.Add(w);
            }
            actions.Record(clock,w==null?-1:w.id,nation,b.Nation,a,b,damage>0,arrival).Latest=line;
        }
        void ReportCombat()
        {
            damageLeads.Clear();
            foreach(var a in fleet)if(a.Target!=0){
                SalvoSound(a);
                var target=Tracked(a.Target);
                if(target!=null&&OarTrace.Early(a.Battery))TraceOars(a,target);
                Incident(a.Nation,target,a,a.Impact,a.Weapon+" · "+a.Outcome);
            }
            foreach(var f in admiral.Fire.Resolved)
                {if(f.End!="失联")SoundAt((int)f.X,(int)f.Y,f.Damage>0?Cue.Gun:Cue.Water);Recall(f);Incident(f.From,Tracked(f.Target),Tracked(f.Source),f.Damage,Armament.Names[(int)f.Kind]+" · "+f.End,true);}
        }
        void Lost(Contact victim)
        {
            long id=victim.Ship.Id,enemy;BreakApart(victim);SoundAt(victim.X,victim.Y,Cue.Sink);
            if(!lastEnemy.TryGetValue(id,out enemy)||!lastImpact.ContainsKey(id)||clock-lastImpact[id]>16)return;
            lastImpact.Remove(id);
            Engagement nearest=null;
            foreach(var battle in actions.Active)if(battle.Saw(id)&&(nearest==null||battle.Last>nearest.Last))nearest=battle;
            if(nearest!=null){
                nearest.Sunk++;
                if(victim.Nation==nearest.SideA)nearest.LostA++;
                else if(victim.Nation==nearest.SideB)nearest.LostB++;
            }
            var w=Conflict(victim.Nation,enemy);lastEnemy.Remove(id);
            string line=(1+clock/60)+"年  "+states[victim.Nation].Name+" · "+victim.Ship.CallSign+"  沉没";
            if(nearest!=null)nearest.Latest=line;
            Remember(liveEvents,line,32);
            long gun;
            if(lastGunner.TryGetValue(id,out gun))
            {
                var a=Tracked(gun);
                if(a!=null&&a.Nation==enemy){a.Ship.Sunk++;Remember(a.Ship.Log,line,7);}
                lastGunner.Remove(id);
            }
            if(w!=null)
            {
                var j=ReadLog(w);if(w.isAttacker(states[victim.Nation].K))j.LostA++;else j.LostB++;
                Remember(j.Rows,line,24);changedWars.Add(w);
            }
        }

        void Follow(long id)
        {
            Actor ship;
            if(!actors.TryGetValue(id,out ship)||!Live(ship))return;
            ScrollWindow.moveAllToRightAndRemove(false);
            SelectedUnit.clear();SelectedUnit.select(ship,true);
            World.world.followUnit(ship);
        }
        void BattlePanel()
        {
            var war=SelectedMetas.selected_war;
            if(war!=null&&war.id!=focusWar)war=null;
            Journal j;
            if(war!=null)j=ReadLog(war);
            else if(focusWar<0||!journals.TryGetValue(focusWar,out j))j=null;
            var list=j==null?liveEvents:j.Rows;
            PrintAt(26,9,725,44,j==null?"海战现场   /   最近接触":"战争档案   /   "+(war==null?"#"+focusWar:war.name),Gold,22);
            if(Chip(815,9,280,43,showLedger?"选择海战":"查看交战记录",Teal,Mint)){
                showLedger=!showLedger;dirty=true;return;
            }
            if(!showLedger){ActionList();return;}
            Metric(24,65,255,war==null?"开火":"进攻方阵亡",war!=null?war.getDeadAttackers().ToString():j==null?rounds.ToString():j.Shots.ToString(),Paper);
            Metric(298,65,255,war==null?"命中":"防守方阵亡",war!=null?war.getDeadDefenders().ToString():j==null?hits.ToString():j.Hits.ToString(),Mint);
            Metric(572,65,255,j==null?"在途":"进攻方沉没",j==null?admiral.Fire.Active.Count.ToString():j.LostA.ToString(),Gold);
            Metric(846,65,255,j==null?"当前舰队":"防守方沉没",j==null?admiral.Groups.Count.ToString():j.LostB.ToString(),Gold);
            Block(new Rect(24,155,1077,486),Sea);
            for(int i=0;i<Math.Min(12,list.Count);i++)PrintAt(49,170+i*38,1030,34,list[i],i==0?Gold:Paper,16);
            if(list.Count==0)PrintAt(62,282,990,62,"暂未记录海上交火。旧存档从本版加载后开始统计。",Muted,16,true);
        }
        void HistoryPanel()
        {
            var a=Tracked(viewShip);
            if(a==null){Navigate(6);return;}
            var v=a.Ship;
            PrintAt(25,18,700,42,v.CallSign+"    "+a.Plan.Name+"    "+Realm.Roles[(int)a.Job],Gold,21);
            if(Chip(864,18,230,40,"返回本舰",Slate,Paper)){Navigate(historyReturn);return;}
            Metric(25,80,340,"命中",v.Hits.ToString(),Mint);Metric(387,80,340,"击沉",v.Sunk.ToString(),Gold);
            Metric(749,80,340,"船体",a.Life+"%",Paper);
            Block(new Rect(25,182,1064,413),Sea);
            PrintAt(48,197,900,40,"最近战历  /  最新在前",Gold,18);
            for(int i=0;i<v.Log.Count;i++)PrintAt(51,246+45*i,1000,40,v.Log[i],Paper,16);
            if(v.Log.Count==0)PrintAt(50,256,800,41,"尚未交火",Muted);
        }
    }
}
