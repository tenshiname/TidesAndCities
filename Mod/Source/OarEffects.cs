using System.Collections.Generic;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        readonly List<OarTrace> exchanges=new List<OarTrace>(OarTrace.Capacity);
        readonly Dictionary<long,int> damageLeads=new Dictionary<long,int>();
        int oarSprites;
        void AdvanceOars()
        {
            if(exchanges.Count==0)return;
            int n=0;
            for(int i=0;i<exchanges.Count;i++){
                var shot=exchanges[i];
                if(shot.Advance(Time.unscaledDeltaTime,Config.paused))exchanges[n++]=shot;
            }
            exchanges.RemoveRange(n,exchanges.Count-n);
        }
        void TraceBeach(Contact a,int x,int y)
        {
            if(exchanges.Count>=OarTrace.Capacity)return;
            exchanges.Add(new OarTrace{Kind=Armament.Primary(a.Plan),X=a.X+.5f,Y=a.Y+.5f,
                EndX=x+.5f,EndY=y+.5f,Hit=true,Side=1});
        }
        void TraceOars(Contact a,Contact target)
        {
            // Snapshot before Commit: sinking or leaving render range cannot erase a volley.
            if(exchanges.Count>=OarTrace.Capacity)return;
            Actor source,foe;
            if(!actors.TryGetValue(a.Ship.Id,out source)||!actors.TryGetValue(a.Target,out foe))return;
            var shot=new OarTrace{Kind=a.Battery,Target=a.Target,Side=(a.Ship.Number&1)==0?1:-1,
                X=source.current_position.x,Y=source.current_position.y,
                EndX=foe.current_position.x,EndY=foe.current_position.y,Hit=a.Hit};
            if(a.Hit&&a.Impact>0){
                int i;
                if(damageLeads.TryGetValue(a.Target,out i)){
                    var lead=exchanges[i];
                    lead.Damage=Mathf.Min(target.Life,lead.Damage+a.Impact);
                    exchanges[i]=lead;
                }else{
                    damageLeads[a.Target]=exchanges.Count;
                    shot.Damage=Mathf.Min(target.Life,a.Impact);
                }
            }
            exchanges.Add(shot);
        }
        void Stroke(Vector2 p,float length,float width,float angle,Color color,int order=2)
        {
            effects.Put(sceneRoot,"EffectsTop",Sign(0),p.x,p.y,0,color,length,width,angle,order);
        }
        void BowWash(float x,float y,float dx,float dy,float t)
        {
            var dir=new Vector2(dx,dy).normalized;
            var normal=new Vector2(-dir.y,dir.x);
            float heading=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<3;i++){
                    float p=(i+t)/3;
                    var point=new Vector2(x,y)+dir*(1.15f-p*2.1f)+normal*side*(.23f+1.16f*p);
                    Stroke(point,.79f,.17f*(1-p*.6f),heading-side*29,new Color(.76f,.98f,1,1-p*.7f));
                }
        }
        void DrawOars(float scale)
        {
            int before=effects.Count;
            float boost=Mathf.Clamp(17/scale,1,2.5f);
            for(int n=exchanges.Count-1;n>=0;n--){
                var shot=exchanges[n];
                var start=new Vector2(shot.X,shot.Y);
                var end=new Vector2(shot.EndX,shot.EndY);
                if(!bounds.Contains(start)&&!bounds.Contains(end))continue;
                if(effects.Count-before>=640)break;
                bool detail=scale>5&&effects.Count-before<450;
                bool ram=shot.Kind==Battery.Ram,bolt=shot.Kind==Battery.Ballista;
                var dir=(end-start).normalized;
                if(dir.sqrMagnitude<.01f)dir=Vector2.right;
                var beam=new Vector2(-dir.y,dir.x);
                var point=ram?(start+end)*.5f:end-dir*.35f;
                if(!shot.Hit)point+=beam*shot.Side*(ram?.76f:1.33f)+dir*(ram?0:.95f);
                else point+=Vector2.up*(ram?.28f:.63f);
                float impact=shot.Age-shot.ContactTime;
                if(ram&&impact<0){
                    float u=shot.Age/shot.ContactTime;
                    var wave=Vector2.Lerp(start,point,u);
                    for(int j=-1;j<=1;j+=2)
                        Stroke(wave+beam*j*.32f,.92f*boost,.22f*boost,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg-j*34,Color.white);
                }
                if(!ram){
                    start+=dir*.6f+Vector2.up*.62f;
                    float lift=bolt?2.8f:Mathf.Clamp(Vector2.Distance(start,point)*1.35f,4,9);
                    for(int i=0;i<shot.Count;i++){
                        if(!detail&&i%2==1)continue;
                        float u=shot.Progress(i);
                        if(u<0||u>1)continue;
                        float spread=bolt?0:(i%2==0?i:-i-1)*.15f;
                        var a=start+beam*spread;
                        var b=point-beam*spread*.84f;
                        float arc=lift*(1+spread*.47f);
                        var arrow=Vector2.Lerp(a,b,u)+Vector2.up*(arc*u*(1-u));
                        var v=(b-a+Vector2.up*(arc*(1-2*u))).normalized;
                        float angle=Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg;
                        float length=(bolt?1.95f:1.22f)*boost;
                        if(detail)Stroke(arrow-v*length*.78f,length*.9f,.088f*boost,angle,new Color(1,.89f,.62f,.68f));
                        effects.Put(sceneRoot,"EffectsTop",Sign(bolt?15:14),arrow.x,arrow.y,0,Color.white,length,length,angle,3);
                    }
                }
                if(impact<0)continue;
                float size=(ram?1.58f:bolt?1.23f:.96f)*boost;
                if(impact<.62f){
                    float t=impact/.62f;
                    if(!shot.Hit||ram)Splash(point.x,point.y,t,size*1.27f);
                    if(shot.Hit)TimberStrike(point,t,size,detail);
                }
                if(overlay&&shot.Damage>0&&scale>=8){
                    Sprite sprite;
                    int key=512+shot.Damage;
                    if(!art.TryGetValue(key,out sprite))art[key]=sprite=TownArt.HullLoss(shot.Damage);
                    float u=impact/.8f;
                    float k=Mathf.Clamp(21/scale,.76f,2.25f);
                    effects.Put(sceneRoot,"EffectsTop",sprite,end.x,end.y+2.1f+u*1.34f,0,
                        new Color(1,1,1,Mathf.Clamp01((1-u)*4)),k,k,0,6);
                }
            }
            oarSprites=effects.Count-before;
        }
        void TimberStrike(Vector2 at,float t,float size,bool detail)
        {
            // The light cross reads against dark timber; splinters, not powder smoke.
            if(t<.46f){
                float r=size*(1-t/.46f);
                for(int i=0;i<4;i++)
                    Stroke(at,r*(i%2==0?2.4f:1.6f),r*.24f,12+i*45,i%2==0?Gold:Color.white,4);
                Stroke(at,r,r*.85f,12,Color.white,5);
            }
            for(int i=0;i<(detail?9:4);i++){
                float angle=i*2.4f;
                float reach=size*(.22f+t*(1.1f+.27f*(i%4)));
                var p=at+new Vector2(Mathf.Cos(angle)*reach,Mathf.Sin(angle)*reach*.63f+size*3*t*(1-t));
                var color=i%3==0?new Color(.64f,.28f,.1f):i%3==1?Gold:Paper;
                color.a=1-t*t;
                Stroke(p,size*.35f,size*.14f,angle*Mathf.Rad2Deg+150*t,color,3);
            }
        }
    }
}
