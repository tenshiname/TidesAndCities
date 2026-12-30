using System;
using Newtonsoft.Json;

namespace Tides.Naval
{
    public sealed partial class Realm
    {
        public Diffusion Contact=new Diffusion();
        [JsonIgnore] public int ForeignRate;
        public int StudyVersion,Goal=-1,Pace=1;
        // One unfinished technology per branch. Active work lives in Progress, not both.
        public int[] Bank=new int[6];
        [JsonIgnore] public int Rate,Scholarship;
        [JsonIgnore] public bool Shared,Frontier;
        public string Motive="自主探索";
        [JsonIgnore] int[] peers;

        public void Inherit(int[] levels)
        {
            if(Tick!=0||Research>=0||levels==null||levels.Length!=6)return;
            // Some prerequisites point forward within an era (e.g. node 20 requires 21).
            for(int pass=0;pass<60;pass++)
            {
                bool gained=false;
                for(int n=0;n<60;n++)if(n/6<levels[n%6]&&Knowledge.CanStart(Tech,n))
                {Contact.Finish(n);Tech[n%6]++;gained=true;}
                if(!gained)break;
            }
        }
        void ReadStudies()
        {
            if(Contact==null||!Contact.Valid(this))throw new FormatException("Foreign study");
            if(StudyVersion<0||StudyVersion>1||Goal< -1||Goal>=60||Bank==null||Bank.Length!=6||
                (Pace!=1&&Pace!=2&&Pace!=4))throw new FormatException("Study settings");
            if(StudyVersion==0&&Research>=0)
            {
                int old=24+8*(Research/6);
                if(Progress>=old)throw new FormatException("Legacy research");
                Progress=(int)((long)Progress*Knowledge.Cost(Research)/old);
            }
            StudyVersion=1;
            if(Research<0?Progress!=0:Progress>=Knowledge.Cost(Research))throw new FormatException("Research progress");
            if(Goal>=0&&Knowledge.Has(Tech,Goal))Goal=-1;
            for(int i=0;i<6;i++)
            {
                int next=Tech[i]*6+i;
                if(Bank[i]!=0&&(Bank[i]<0||!Knowledge.CanStart(Tech,next)||next==Research||Bank[i]>=Knowledge.Cost(next)))
                    throw new FormatException("Suspended study");
            }
        }
        public int WorkDone(int node)
        {
            if(Knowledge.Has(Tech,node))return Knowledge.Cost(node);
            if(node==Research)return Progress;
            return node/6==Tech[node%6]?Bank[node%6]:0;
        }
        public int Steps(int branch)
        {
            int n=Tech[branch]*6+branch;
            return n>=60?30:3*Tech[branch]+Knowledge.Stage(WorkDone(n),n);
        }
        public void Direct(int goal)
        {
            if(goal< -1||goal>=60||goal>=0&&Knowledge.Has(Tech,goal))return;
            if(Goal==goal)return;
            Goal=goal;Suspend();
        }
        void Suspend()
        {
            if(Research>=0)Bank[Research%6]=Progress;
            Research=-1;Progress=0;ForeignRate=Rate=0;Shared=Frontier=false;
        }
        public void Exchange(int[] culture){peers=culture;}
        int Urgent(bool port,bool war,bool hungry)
        {
            if(hungry&&Tech[0]<2)return 6;
            if(war&&Tech[4]<2)return 10;
            if(hungry&&Tech[0]<Tech[1])return Tech[0]*6;
            if(war&&Tech[4]<Tech[1])return Tech[4]*6+4;
            if(port&&Tech[5]==0)return 5;
            return -1;
        }
        int Decide(bool port,bool war,bool hungry)
        {
            if(Goal>=0&&(port||Goal%6!=5)){Motive="指定路线";return Knowledge.Next(Tech,Goal);}
            int urgent=Urgent(port,war,hungry);
            if(urgent>=0)
            {
                Motive=urgent%6==0?"保障口粮":urgent%6==4?"筑墙自保":"开辟航路";
                return Knowledge.Next(Tech,urgent);
            }
            if(Goal<0&&Lineage.Target>=0&&(port||Lineage.Target%3!=2))
            {
                int need=Lineage.At(Lineage.Next(Lineage.Target)).Gate;
                if(!Knowledge.Has(Tech,need)){Motive="传承前置";return Knowledge.Next(Tech,need);}
            }
            int n=Knowledge.Select(Tech,port,war,hungry,Owner,Lineage,Contact);
            Motive=n<0?"暂无课题":n%6==0&&hungry?"缓解饥荒":n%6==4&&war?"巩固边防":
                n%6==5?"扩建海军":n>=0&&Lineage.Affinity(n)>0?"传承偏好":"均衡发展";
            return n;
        }
        public void Develop(bool port,bool war,bool hunger,int population)
        {
            Tick++;ForeignRate=0;
            Mobilized=war;
            Lineage.Advance(this,port,war,hunger);
            if(!hunger&&war&&Has(Art.Drum))Credits=Math.Min(600,Credits+1);
            int food=Steps(0);
            int slot=Tick%15;
            if(!hunger)Credits=Math.Min(600,Credits+1+Math.Min(4,population/100)+
                (slot+1)*food/15-slot*food/15);
            if(Research>=0&&((Research%6==5&&!port)||(Goal>=0&&Goal%6==5&&port&&Research!=Knowledge.Next(Tech,Goal))))
                Suspend();
            // Reassess major shortages yearly, not on every fluctuation in city stock.
            if(Research>=0&&Tick%60==0&&Goal<0)
            {
                int urgent=Urgent(port,war,hunger);
                if(urgent>=0&&Research!=Knowledge.Next(Tech,urgent))Suspend();
            }
            if(Research<0)
            {
                Research=Decide(port,war,hunger);
                if(Research<0){peers=null;return;}
                Progress=Bank[Research%6];Bank[Research%6]=0;
            }
            Shared=peers!=null&&Knowledge.Has(peers,Research);
            peers=null;
            Frontier=Knowledge.Frontier(Tech,Research);
            int points=40+Scholarship+Math.Min(3,population/60)*4+Steps(3)+(Lessons>0?(Has(Art.College)?7:4):0)+(Shared?(Has(Art.Script)?14:10):0);
            int divisor=Pace*(Frontier?2:1);
            Rate=Math.Min(105,points)/divisor;
            if(!Shared){
                int margin=Math.Min(105,points+8)/divisor-Rate;
                ForeignRate=Contact.Draw(Research,Math.Min(margin,Knowledge.Cost(Research)-Progress-Rate));
                Rate+=ForeignRate;
            }
            if(Lessons>0)Lessons--;
            int old=Knowledge.Stage(Progress,Research);
            Progress+=Rate;
            if(Progress>=Knowledge.Cost(Research))
            {
                Contact.Finish(Research);ForeignRate=0;
                Tech[Research%6]++;
                if(Goal==Research)Goal=-1;
                Note="掌握 "+Knowledge.Topics[Research];Research=-1;Progress=0;Rate=0;Shared=Frontier=false;
            }
            else if(old<Knowledge.Stage(Progress,Research))
                Note=Knowledge.Topics[Research]+(old==0?" · 完成试验":" · 推广试点");
        }
    }
}
