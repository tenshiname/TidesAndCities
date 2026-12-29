using System;
using System.Collections.Generic;

namespace Tides.Naval
{
    public enum ContactKind { Grain, Tools, Shipping, Migrant, Breach, City }
    public sealed class Insight
    {
        public int Topic,Available,Applied,Family;
        public long Source;
        public ContactKind Kind;
        public string Place;
        public static int Limit(int topic){return Knowledge.Cost(topic)/8;}
        public int Room(){return Limit(Topic)-Available-Applied;}
        public bool Valid(Realm r,int branch){
            return Topic>=0&&Topic<60&&Topic==6*r.Tech[branch]+branch&&Source>=0&&Source!=r.Owner&&
                (uint)Kind<6&&Family>=-1&&Family<Heritage.Peoples.Length&&Place!=null&&Place.Length<=48&&
                Available>=0&&Applied>=0&&Available<=Limit(Topic)-Applied;
        }
    }
    public sealed class TradeFriend
    {
        public long Owner;
        public int Last,Visits;
    }

    // Evidence can wait for prerequisites. No foreign branch levels or unique arts are copied.
    public sealed class Diffusion
    {
        public static readonly string[] Sources={"粮食贸易","器件贸易","远洋航线","移民传授","破城交锋","接管城镇"};
        public Insight[] Notes=new Insight[6];
        public List<TradeFriend> Partners=new List<TradeFriend>();
        public int Encounters,Contacts,Classes;
        public long Applied;
        public string Last="尚未获得外来经验";
        public bool Valid(Realm r){
            if(Notes==null||Notes.Length!=6||Partners==null||Partners.Count>8||Contacts<0||
                Encounters<0||Classes<0||Applied<0||Last==null)return false;
            for(int b=0;b<6;b++)if(Notes[b]!=null&&!Notes[b].Valid(r,b))return false;
            for(int i=0;i<Partners.Count;i++){
                var p=Partners[i];
                if(p==null||p.Owner<0||p.Owner==r.Owner||p.Last<0||p.Last>r.Tick||p.Visits<1||p.Visits>2)return false;
                for(int j=0;j<i;j++)if(p.Owner==Partners[j].Owner)return false;
            }
            return true;
        }
        public bool Familiar(long nation,int now){
            foreach(var p in Partners)if(p.Owner==nation&&p.Visits>=2&&now-p.Last<=600)return true;
            return false;
        }
        void RecordPartner(Realm r,long nation){
            Encounters++;
            var p=Partners.Find(x=>x.Owner==nation);
            if(p!=null)Partners.Remove(p);
            else p=new TradeFriend{Owner=nation};
            p.Visits=r.Tick-p.Last>600?1:Math.Min(2,p.Visits+1);p.Last=r.Tick;
            if(Partners.Count>=8)Partners.RemoveAt(0);
            Partners.Add(p);
        }
        static readonly int[][] Fields={
            new[]{0,2,3},new[]{1,3,2},new[]{5},new[]{2,3,0,1},new[]{4,1},new[]{3,1,0,2}
        };
        public static void Delivered(TradeNode a,TradeNode b,bool sea,bool parts){
            if(a.Realm.Owner==b.Realm.Owner)return;
            Teach(a,b,sea,parts);Teach(b,a,sea,parts);
        }
        static void Teach(TradeNode host,TradeNode guest,bool sea,bool parts){
            var r=host.Realm;var book=r.Contact;
            book.RecordPartner(r,guest.Realm.Owner);
            int value=2+Math.Min(2,host.Town.Plan.Tier(CivicPlan.School));
            book.Learn(r,guest.Realm,parts?ContactKind.Tools:ContactKind.Grain,guest.Name,value);
            if(sea)book.Learn(r,guest.Realm,ContactKind.Shipping,guest.Name,2);
        }
        public bool Learn(Realm r,Realm other,ContactKind kind,string place,int percent){
            if(other==null||other.Owner==r.Owner||other.SchoolId<0||r.SchoolId<0||
                other.SchoolId==r.SchoolId||percent<=0)return false;
            int best=-1,score=int.MinValue;
            foreach(int b in Fields[(int)kind]){
                int topic=r.Tech[b]*6+b;
                if(topic>=60||!Knowledge.Has(other.Tech,topic))continue;
                var prior=Notes[b];
                if(prior!=null&&prior.Room()<=0)continue;
                int value=(r.Research==topic?120:0)+(Knowledge.CanStart(r.Tech,topic)?30:0)+
                    (prior==null?15:0)+r.Lineage.Affinity(topic)+(Fields[(int)kind][0]==b?34:0);
                if(value>score){score=value;best=b;}
            }
            if(best<0)return false;
            var n=Notes[best]??(Notes[best]=new Insight{Topic=r.Tech[best]*6+best});
            n.Kind=kind;n.Source=other.Owner;n.Family=other.Lineage.Family;
            n.Place=string.IsNullOrEmpty(place)?"":place.Length<=48?place:place.Substring(0,char.IsHighSurrogate(place[47])?47:48);
            int amount=Math.Min(n.Room(),Knowledge.Cost(n.Topic)*Math.Min(10,percent)/100);
            n.Available+=amount;Contacts++;
            Last=Sources[(int)kind]+" · "+Knowledge.Topics[n.Topic]+"   新增 "+amount+" 点经验";
            return true;
        }
        public void Lesson(Realm r){
            for(int i=0;i<6;i++){
                int b=r.Research>=0?(r.Research+i)%6:i;
                var n=Notes[b];
                if(n==null||n.Room()<=0||!Knowledge.CanStart(r.Tech,n.Topic))continue;
                n.Available+=Math.Min(n.Room(),Knowledge.Cost(n.Topic)/100);
                Classes++;return;
            }
        }
        public int Draw(int topic,int extra){
            var n=Notes[topic%6];
            if(n==null||n.Topic!=topic||extra<=0)return 0;
            int used=Math.Min(n.Available,extra);
            n.Available-=used;n.Applied+=used;Applied+=used;
            return used;
        }
        public void Finish(int topic){
            var n=Notes[topic%6];
            if(n==null)return;
            Last=Knowledge.Topics[topic]+" · 已掌握，外来经验贡献 "+n.Applied+" 点";
            Notes[topic%6]=null;
        }
    }
}
