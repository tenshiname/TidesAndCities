using System;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        static readonly int[] mainArt={0,15,1,3,4,5,6,17};
        static int LinkArt(int page){
            switch(page){
                case 10:return 5;
                case 11:case 14:return 10;
                case 12:return 9;
                case 24:return 19;
                case 15:return 18;
                case 17:return 4;
                case 16:return 3;
                case 18:case 22:return 11;
                case 19:return 15;
                case 20:return 3;
                case 21:return 2;
                case 25:return 12;
                case 23:return 16;
                case 26:return 1;
                case 27:return 17;
                default:return page;
            }
        }
        // Change cities only by stable ID. Page indices are projections, not identity.
        void SelectTown(long id){
            if(civicTown==id)return;
            civicTown=id;civicAxis=-1;localPerson=-1;
        }
        void OpenTown(Entry e,long id,int page){
            if(e==null||e.Error!=null||e.R.DistrictLife(id)==null)return;
            int k=current.IndexOf(e);if(k<0)return;
            CountryAt(k);SelectTown(id);GoDesk(page);
        }
        void GoDesk(int next){
            if(next==7){Navigate(7);return;}
            if(next==28)linePage=0;
            if(next==12)focusWar=-1;
            if(next==15)armyFocus=-1;
            if(next==16)motorPage=0;
            viewShip=-1;
            if(selected>=0&&selected<current.Count&&current[selected].Error==null){
                var r=current[selected].R;
                if(next==4)fortPage=Math.Max(0,r.Forts.FindIndex(f=>f.City==civicTown)/3);
                if(next==18)supplyPage=Math.Max(0,r.Depots.FindIndex(d=>d.City==civicTown)/4);
                if(next==3){pageOwner=r.Owner;cityPage=Math.Max(0,r.Shops.FindIndex(s=>s.City==civicTown)/3);}
            }
            Navigate(next);
        }
        bool Tab(int x,int y,int width,string label,int icon,bool active,string key){
            bool pressed=Chip(x,y,width,42,"",active?Teal:Slate,Paper,key);
            var w=pool[3][used[3]-1];w.Rect.name="Tides/"+label;
            if(active){
                w.Face.sprite=inset;
                Block(new Rect(x+9,y+37,width-18,2),Gold);
            }
            if(icon>=0)Emblem(x+6,y+5,31,icon);
            int left=icon>=0?38:4;
            PrintAt(x+left,y+1,width-left-4,38,label,active?Gold:Paper,15,true);
            return pressed;
        }
        void Tabs(int[] ids,int x,int pitch,string key){
            for(int i=0;i<ids.Length;i++){
                int n=ids[i];
                if(Tab(x+i*pitch,6,pitch-5,pages[n],-1,section==n,key+n)&&section!=n)GoDesk(n);
            }
        }
        void CityBar(Entry e){
            var list=e.R.Towns;
            int i=DeskMap.Resolve(list,civicTown,e.Hub);
            if(i>=0){
                if(Chip(18,6,41,42,"◀",Slate,Gold,"city:prev"))i=(i+list.Count-1)%list.Count;
                if(Chip(296,6,41,42,"▶",Slate,Gold,"city:next"))i=(i+1)%list.Count;
                SelectTown(list[i].City);
                if(Chip(63,6,230,42,TownName(e,civicTown)+"  ◎",Teal,Gold,"city:locate"))VisitCity(e,civicTown);
            }else PrintAt(20,6,309,42,"等待城市建立",Muted,17,true);
            Tabs(DeskMap.City,354,96,"town:");
        }
        void ScienceBar(){
            Emblem(21,6,42,LinkArt(section));
            string title=section==1?"科技树":section==2?"种族传承":"文化交流";
            PrintAt(75,6,168,42,title,Gold,20);
            if(civicTown>=0&&Chip(266,6,145,41,"返回城市",Slate,Paper,"science:city"))GoDesk(19);
            Tabs(DeskMap.Science,641,161,"study:");
        }
        void DefenceBar(){Tabs(DeskMap.Defence,559,113,"defence:");}
    }
}
