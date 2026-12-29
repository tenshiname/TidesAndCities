using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public static class Littoral
    {
        public static bool Ready(Contact a)
        {
            var v=a.Ship;
            if(!a.War||a.Target!=0||a.Passengers||a.LandingRun||a.Evading||a.Life-a.Pending<=25||
                v.Retreat||v.Ammo<2||v.Cooldown>0||v.Jammed>0||a.Range==0)return false;
            var k=Armament.Primary(a.Plan);
            return k==Battery.Bow||k==Battery.Ballista||k==Battery.Guns||k==Battery.Missile;
        }
        public static int Inland(Contact a)
        {
            int era=a.Plan.Hull.Era;
            return era<=5?1:era==6?3:Math.Min(16,6+(era-7)*4);
        }
        public static int SupportRange(Contact a)
        {
            return Math.Min(a.Range,Inland(a)+(a.Plan.Hull.Era<7?4:12));
        }
        public static int Volley(Contact a,int distance,int maxHealth)
        {
            if(!Ready(a)||distance>SupportRange(a)*SupportRange(a)||maxHealth<=0)return 0;
            int era=a.Plan.Hull.Era;
            int percent=era<=5?4:era==6?8:Math.Min(35,12+3*(era-7)+a.Plan.Guns*2+(a.Job==Duty.Line?4:0));
            a.Ship.Ammo-=era<7?1:2;
            a.Ship.Cooldown=era<7?6:4;
            a.Ship.Task=era<7?"掩护滩头":"炮击敌军";
            return Math.Max(1,maxHealth*percent/100);
        }
        // Only a local, combat-ready screen can deny an unloading attempt.
        public static bool Denied(Contact ship,long defender,List<Contact> fleet)
        {
            if(!ship.Passengers||!ship.War)return false;
            int cover=0,threat=0;
            foreach(var c in fleet){
                if(c.Sea!=ship.Sea||c.Range<=0||c.Life-c.Pending<=25||c.Ship.Retreat||c.Passengers||
                   c.Ship.Jammed>0||c.Ship.Ammo<=0||c.Job==Duty.Transport)continue;
                int radius=Math.Min(14,c.Range+2);
                if(ship.Distance(c)>radius*radius)continue;
                int weight=c.Job==Duty.Line?2:1;
                if(c.Nation==ship.Nation)cover+=weight;
                else if(c.Nation==defender)threat+=weight;
            }
            return threat>cover;
        }
        public static bool PortAttack(Contact a,BattleCommand.Watch port)
        {
            if(!Ready(a)||a.Plan.Hull.Era<7||a.Plan.Guns==0||port==null||port.Closed||
               port.Enemy!=a.Nation||port.Threat<=port.Defence||port.Pressure<=0)return false;
            port.Pressure=Math.Min(9,port.Pressure+2);
            a.Ship.Ammo-=2;a.Ship.Cooldown=5;a.Ship.Task="炮击港区";
            return true;
        }
    }
}
