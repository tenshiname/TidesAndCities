using System;
using System.Collections.Generic;
using HarmonyLib;
using ai.behaviours;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        // Only the choice of tree is special. WorldBox runs the walk, swings,
        // resource extraction, falling animation and return to the stockpile.
        sealed class Felling
        {
            public Actor Worker;
            public Building Tree;
            public WorldTile Site;
            public Fort Fort;
            public City Town;
            public int Until,Index;
            public bool Selected,Harvested,Finished;
        }
        readonly Dictionary<Actor,Felling> cutters=new Dictionary<Actor,Felling>();
        readonly List<Actor> released=new List<Actor>();
        static readonly System.Reflection.FieldInfo TreeTarget=AccessTools.Field(typeof(Actor),"beh_building_target");
        static bool WoodTree(Building b)
        {
            if(b==null)return false;
            var model=AssetField.GetValue(b) as BuildingAsset;
            return model!=null&&!model.city_building&&model.can_be_chopped_down&&model.hasResourceGiven("wood");
        }
        static bool StillNeeded(Felling job)
        {
            var f=job.Fort;var t=job.Site;
            return f.Route!=null&&job.Index<f.Route.Length&&f.Route[job.Index]==Site.Key(t.x,t.y)&&
                t.building==job.Tree&&Land(t)&&(t.zone_city==null||t.zone_city==job.Town)&&
                WoodTree(t.building)&&job.Tree.isUsable()&&job.Tree.hasResourcesToCollect()&&
                Live(job.Worker)&&job.Worker.city==job.Town&&!job.Worker.is_profession_warrior&&
                !job.Worker.is_unconscious&&job.Worker.current_tile.isSameIsland(t);
        }
        void EnableForestry()
        {
            const string id="tides.cities.felling";
            var find=AccessTools.Method(typeof(BehCityActorFindBuilding),"execute",new[]{typeof(Actor)});
            var take=AccessTools.Method(typeof(BehExtractResourcesFromBuilding),"execute",new[]{typeof(Actor)});
            if(find==null||take==null||TreeTarget==null)throw new MissingMethodException("WorldBox forestry API mismatch");
            var patch=new Harmony(id);
            var prior=Harmony.GetPatchInfo(find);
            if(prior!=null&&System.Linq.Enumerable.Contains(prior.Owners,id))return;
            patch.Patch(find,prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(PickWallTree)));
            patch.Patch(take,prefix:new HarmonyMethod(typeof(TidesRuntime),nameof(GuardAxe)),
                postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(AfterAxe)));
        }
        static bool PickWallTree(Actor __0,ref BehResult __result)
        {
            Felling job;
            if(live==null||!live.cutters.TryGetValue(__0,out job)||!__0.isTask("chop_trees"))return true;
            if(!job.Selected&&StillNeeded(job))
            {
                TreeTarget.SetValue(__0,job.Tree);
                job.Selected=true;__result=BehResult.Continue;
            }
            else{job.Finished=true;__result=BehResult.Stop;}
            return false;
        }
        static bool GuardAxe(Actor __0,ref BehResult __result,out Felling __state)
        {
            __state=null;
            Felling job;
            if(live==null||!live.cutters.TryGetValue(__0,out job)||!__0.isTask("chop_trees"))return true;
            if(job.Selected&&!job.Harvested&&StillNeeded(job)&&TreeTarget.GetValue(__0)==job.Tree&&D(__0.current_tile,job.Site)<=9)
            {__state=job;return true;}
            job.Finished=true;__result=BehResult.Stop;return false;
        }
        static void AfterAxe(Felling __state)
        {
            if(__state==null)return;
            __state.Harvested=true;
            live.TraceClearing(__state,"extract");
        }
        partial void TraceClearing(Felling job,string stage);
        void ResetForestry(){cutters.Clear();released.Clear();}
        void CheckFelling()
        {
            released.Clear();
            foreach(var kv in cutters)
            {
                var job=kv.Value;var a=kv.Key;
                if(job.Finished||!Live(a)||a.city!=job.Town||clock>job.Until||!a.isTask("chop_trees"))
                {released.Add(a);continue;}
                if(!job.Harvested)marks.Add(new Mark(a.current_tile,"伐木",Gold));
            }
            foreach(var a in released)cutters.Remove(a);
        }
        bool ClearFrontage(Entry e,City city,Fort f,int part,Works shop,int offset)
        {
            if(city.isInDanger())return false;
            if((e.R.Tick+offset)%3!=0)return true;
            int index=f.Trees[part];
            var c=f.Cells[index];var site=Tile(c.X,c.Y);
            foreach(var order in cutters.Values)
                if(!order.Harvested&&order.Site==site)return true;
            var worker=Volunteer(e,city,site,shop==null?0:shop.Worker);
            if(worker==null||cutters.ContainsKey(worker))return false;
            var job=new Felling{Worker=worker,Tree=site.building,Site=site,Fort=f,Town=city,Index=index,
                Until=clock+45+2*(int)Math.Sqrt(D(worker.current_tile,site))};
            if(!StillNeeded(job))return false;
            cutters[worker]=job;
            worker.setTask("chop_trees");
            e.R.Note=worker.getName()+" · 清理墙线 ("+c.X+", "+c.Y+")";
            TraceClearing(job,"assign");return true;
        }
    }
}
