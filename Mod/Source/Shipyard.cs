using System;
namespace Tides.Naval
{
    public sealed partial class Realm
    {
        // 0 = automatic, otherwise a one-based immutable archive index for the duty.
        public int[] Patterns=new int[8];
        public int Doctrine;
        public bool Manual;
        public long SchoolId=-1;
        public static readonly string[] Tactics={"大舰队决战","突破近战","保持距离","护航优先","分散游猎"};
        public static readonly string[] Roles={"运输","护航","袭击","主力","侦察","补给","航空","水下"};
        public void CheckPatterns()
        {
            if(Doctrine<0||Doctrine>=Tactics.Length||Patterns==null||Patterns.Length!=8)throw new FormatException("Doctrine");
            for(int i=0;i<8;i++)
            {
                int n=Patterns[i]-1;
                if(n< -1||n>=Plans.Count||n>=0&&((int)Plans[n].Hull.Duty!=i||Plans[n].Revision==0))
                    throw new FormatException("Ship pattern");
            }
        }
        public int NextRevision(Duty role)
        {
            int rev=0;
            foreach(var a in Plans)if(a.Hull.Duty==role)rev=Math.Max(rev,a.Revision);
            return rev+1;
        }
        public string CheckDesign(Country c,Blueprint p)
        {
            var h=p.Hull;
            if(c.Id!=Owner||p.Nation!=Owner||Array.IndexOf(Yard.Hulls,h)<0)return "非本国设计";
            if(h.Era<6)return "早期船型使用通型制";
            if(c.Era<6||c.Era<h.Era||Tech[5]<h.Era)return "等待 "+Knowledge.Topics[(h.Era-1)*6+5];
            if(h.Dock>c.Dock)return "需要 "+h.Dock+" 级船坞";
            if(p.Guns<0||p.Plate<0||p.Drive<0||p.Stores<0||p.Guns>4||p.Plate>4||p.Drive>3||p.Stores>10||
                p.Guns+p.Plate+p.Drive+p.Stores>h.Slots)return "超出模块容量";
            if(p.Guns>0&&(h.Duty==Duty.Transport||h.Duty==Duty.Support||h.Duty==Duty.Scout))return "非战斗船型不安装武器";
            if(h.Duty==Duty.Transport&&p.Stores==0)return "运输舰至少需要 1 格储备";
            if(p.Cost>c.Budget)return "超出本国设计预算";
            if(Plans.Count>=4096)return "设计档案已满";
            return null;
        }
        public int Adopt(Country c,Blueprint proposed)
        {
            if(CheckDesign(c,proposed)!=null)return -1;
            var h=proposed.Hull;
            int role=(int)h.Duty;
            int prior=Patterns[role]-1;
            if(prior>=0&&Plans[prior].SameFit(proposed))return prior;
            var plan=new Blueprint(c,h,NextRevision(h.Duty),proposed.Guns,proposed.Plate,proposed.Drive,proposed.Stores);
            Plans.Add(plan);Archive.Add(new PlanRecord(plan));Designer.Restore(plan);Patterns[role]=Plans.Count;
            Note="国定图纸 · "+plan.Name;
            return Plans.Count-1;
        }
    }
}
