using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public enum WarAim { Standby, Relief, March, Beachhead, Regroup }
    public sealed class Strategy
    {
        public WarAim Aim;
        public long Base=-1,Target=-1,Enemy=-1,Guard=-1,Avoid=-1;
        public int Since,Next,Best=int.MaxValue,Progress,AvoidUntil;
        public bool Advancing;
        public List<long> Column=new List<long>();
        public List<string> Diary=new List<string>();
        [JsonIgnore] public int Threat,Second,Ready,Reserve,Sent,Escorts,Hostiles;
        [JsonIgnore] public string Reason;
        [JsonIgnore] public string Label { get {
            switch(Aim){
                case WarAim.Relief:return "本土驰援";
                case WarAim.March:return Advancing?"向敌城推进":"前线集结";
                case WarAim.Beachhead:return "两栖远征";
                case WarAim.Regroup:return "退守整补";
                default:return "本土警戒";
            }
        }}
        public static int Priority(int distance,int population,int defenders,int walls,bool port,bool hungry,int techLead){
            return 135+Math.Min(40,population/4)+(port?32:0)+(hungry?16:0)
                +Math.Max(-30,Math.Min(30,techLead*6))-distance/2-Math.Min(96,defenders*4)-Math.Min(36,walls*2);
        }
        public static int Danger(int attackers,int local,bool siege,bool landing,bool alarm){
            return (landing?75:0)+(siege?55:0)+(alarm?15:0)+Math.Min(90,attackers*10)-Math.Min(24,Math.Min(local,attackers)*4);
        }
        public static int Force(int eligible,bool relief,bool secondary){
            if(eligible<=0)return 0;
            int keep=relief&&!secondary?0:Math.Max(1,(eligible+(secondary?2:3))/(secondary?3:4));
            int n=Math.Min(72,eligible-keep);
            return !relief&&n<3?0:n;
        }
        public static bool Launch(int escorts,int opposition){
            return escorts>0&&escorts>=opposition;
        }
        public void Set(WarAim aim,long home,long enemy,long town,int tick){
            if(aim==Aim&&home==Base&&enemy==Enemy&&town==Target)return;
            Aim=aim;Base=home;Enemy=enemy;Target=town;Since=Progress=tick;
            Advancing=false;Best=int.MaxValue;Column.Clear();Ready=Sent=Reserve=0;
        }
        // The original roll remains fixed through the march. Replacing losses
        // every review would conceal a routed column and exhaust the garrison.
        public bool Advance(int tick,int alive,int near,int distance){
            if(Aim!=WarAim.March)return false;
            if(alive<2||alive*2<Column.Count||tick-Since>=210)return BreakOff(tick);
            if(!Advancing){
                if(near*5<alive*3&&tick-Since<18)return false;
                Advancing=true;Progress=tick;
            }
            if(distance<Best){Best=distance;Progress=tick;}
            if(tick-Progress>=55)return BreakOff(tick);
            return true;
        }
        bool BreakOff(int tick){
            Avoid=Target;AvoidUntil=tick+80;
            Set(WarAim.Regroup,Base,-1,-1,tick);
            return false;
        }
        public void Peace(int tick){
            Set(WarAim.Standby,-1,-1,-1,tick);
            Guard=Avoid=-1;Next=Threat=Second=Escorts=Hostiles=AvoidUntil=0;Reason=null;
        }
    }
    public sealed partial class Realm
    {
        public Strategy Council=new Strategy();
    }
}
