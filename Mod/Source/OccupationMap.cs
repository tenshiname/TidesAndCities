using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
namespace Tides.Naval {
    public sealed partial class TidesRuntime {
        sealed class Assault {
            public int Men,Guards,Rivals;
            public Kingdom By;
            public Actor Lead;
        }
        readonly Dictionary<City,Assault> pressure=new Dictionary<City,Assault>();
        static readonly System.Reflection.FieldInfo captureMeter=AccessTools.Field(typeof(City),"_capture_ticks");
        void HoldObjectives(){
            pressure.Clear();
            foreach(var e in current)if(e.Error==null)
                foreach(var c in e.K.cities)jurisdiction[c]=e.K;
            foreach(var e in current)if(e.Error==null&&e.War){
                foreach(var a in e.Troops){
                    if(!Soldier(a,e.K)||Driving(a))continue;
                    var t=a.current_tile;var c=t.zone_city;
                    if(c==null||!jurisdiction.TryGetValue(c,out var k)||k==e.K)continue;
                    var heart=c.getTile();
                    if(heart==null||D(t,heart)>49||!Hostile(e.K.id,k.id)||!OpenApproach(t,heart))continue;
                    if(!pressure.TryGetValue(c,out var s))pressure[c]=s=new Assault{By=e.K,Lead=a};
                    if(s.By!=e.K){s.Rivals++;continue;}
                    s.Men++;
                }
            }
            foreach(var pair in pressure){
                var c=pair.Key;var s=pair.Value;
                if(s.Men<3||s.Rivals>0||!states.TryGetValue(jurisdiction[c].id,out var owner))continue;
                var heart=c.getTile();
                foreach(var a in owner.Troops)
                    if(Soldier(a,owner.K)&&D(a.current_tile,heart)<=121)s.Guards++;
                int bonus=OccupationPace.Bonus(s.Men,s.Guards);
                if(bonus<=0||Occupation(c,s.Lead,1)<=0)continue;
                c.addCapturePoints(s.By,Math.Min(32,s.Men*2));
                // Vanilla selects the claimant, resolves opposition and executes the transfer.
                // Accelerate once per simulation second, never once per warrior or per frame.
                float ticks=c.getCaptureTicks();
                if(ticks>0&&ticks<99&&captureMeter!=null&&c.getCapturingKingdom()==s.By&&c.isGettingCapturedBy(s.By))
                    captureMeter.SetValue(c,Math.Min(99f,ticks+bonus));
            }
        }
        void DrawOccupation(float scale){
            if(scale<.38f)return;
            foreach(var e in current)if(e.Error==null)foreach(var city in e.K.cities){
                if(city?.data==null)continue;
                float ticks=city.getCaptureTicks();if(ticks<=0||city.getCapturingKingdom()==null)continue;
                var t=city.getTile();if(t==null||!bounds.Contains(new Vector2(t.x,t.y)))continue;
                float u=Mathf.Clamp01(ticks*.01f),w=Mathf.Clamp(85/scale,3.8f,44),h=w*.09f;
                float x=t.x+.5f,y=t.y+Math.Max(3.2f,3*h);
                void Bar(float at,float width,float height,Color ink,int z){
                    effects.Put(sceneRoot,"EffectsTop",Sign(0),at,y,.1f,ink,width,height,0,z);
                }
                Bar(x,w+h*.46f,h*1.48f,new Color(.06f,.03f,.06f,.95f),92);
                Bar(x,w,h,new Color(.26f,.36f,.43f),93);
                Bar(x-w*(1-u)/2,w*u,h,u>.75f?Gold:new Color(1,.34f,.17f),94);
                for(int n=1;n<=3;n++)Bar(x+w*(n*.25f-.5f),h*.16f,h,Color.black,95);
            }
        }
    }
}
