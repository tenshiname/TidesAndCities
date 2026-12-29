using UnityEngine;
namespace Tides.Naval {
    internal sealed partial class TownArt {
        public static Sprite Street(int kind,int frame){
            var a=new TownArt(16,22);
            switch(kind){
                case 0: // local delivery cart; replace canvas and wheels with a van at motor age
                case 1:
                    a.B(1,1,14,2,line,100);
                    a.B(1,3,14,5,line);a.B(2,4,12,3,kind==1?blue:board);
                    if(kind==0){a.B(3,8,9,2,timber);a.B(4,9,7,2,straw);a.B(5,10,5,2,rim);}
                    else{a.B(9,7,5,4,steel);a.B(10,8,3,2,ice);a.B(2,5,6,4,clay);a.B(14,5,1,1,window);}
                    for(int x=3;x<13;x+=7){a.B(x,1,3,3,line);a.B(x+1,2,1,1,rock);}break;
                case 2: // powered street light
                    a.B(7,1,2,12,deep);a.B(8,4,1,7,steel);a.B(6,1,4,2,rock);
                    a.B(6,10,4,5,line);a.B(7,11,2,3,window);a.B(7,12,1,2,rim);a.B(5,14,6,1,steel);
                    a.B(6,15,4,1,ice);break;
                case 3: // quayside derrick
                    a.B(1,2,8,3,deep);a.B(3,5,3,9,steel);a.B(3,6,1,9,stone);
                    for(int i=0;i<10;i++){a.B(4+i,11+i/2,2,3,deep);a.B(4+i,13+i/2,2,1,board);}
                    a.B(1,8,7,4,deep);a.B(2,9,4,2,window);a.B(2,11,5,1,clay);
                    a.B(13,10-frame,1,6+frame,steel);a.B(11,7-frame,5,4,timber);a.B(12,8-frame,3,2,board);break;
                case 4: // field pennant
                    a.B(3,2,1,16,timber);a.B(4,10,9,7,rim);a.B(11,9+frame,4,6,rim);
                    a.B(5,13,5,1,deep);a.B(7,11,1,5,deep);break;
            }
            return a.Make("Tides/Street/"+kind,2);
        }
    }
    public sealed partial class TidesRuntime {
        Sprite StreetPart(int kind,int frame=0){
            int key=900+kind*4+frame;
            if(!art.TryGetValue(key,out var s))art[key]=s=TownArt.Street(kind,frame);
            return s;
        }
        void DrawLife(float scale,float phase){
            float now=clock+phase;
            if(scale>=7){
                int frame=(int)(now*3)%2;
                foreach(var f in diary.Active){
                    if(!f.Announced||!bounds.Contains(new Vector2(f.X,f.Y)))continue;
                    float size=Mathf.Clamp(19/scale,.68f,2.4f);
                    effects.Put(sceneRoot,"EffectsTop",StreetPart(4,frame),f.X-size,f.Y+1,.1f,Ensign(f.A),size,size);
                    if(!f.Siege)effects.Put(sceneRoot,"EffectsTop",StreetPart(4,1-frame),f.X+size,f.Y+1,.1f,Ensign(f.B),-size,size);
                }
            }
            if(scale<13)return;
            int budget=64;
            foreach(var e in current){
                if(e.Error!=null)continue;
                foreach(var shop in e.R.Shops){
                    if(shop.X<0||shop.Relocating||shop.Tier<3||!bounds.Contains(new Vector2(shop.X,shop.Y)))continue;
                    var b=Tile(shop.X,shop.Y);if(b==null||b.hasBuilding()||b.zone_city?.id!=shop.City)continue;
                    float x=shop.X+1.45f,y=shop.Y+(shop.Tier>=7?2.75f:2.23f);
                    if(shop.Tier>=9){
                        if(Mathf.Repeat(now,1.5f)<.55f)Dot(x,y,.17f,spray);
                    }else{
                        for(int j=0;j<(shop.Tier>=7?4:2);j++){
                            float progress=Mathf.Repeat(now*.57f+j*.25f,1);
                            Dot(x+progress*.66f,y+progress*1.24f,.15f+progress*.32f,new Color(.75f,.73f,.68f,.7f*(1-progress)));
                        }
                    }
                }
                foreach(var town in e.R.Towns){
                    var lot=town.Plan.Lots[CivicPlan.Market]??town.Plan.Lots[CivicPlan.Housing];
                    if(lot==null)continue;
                    var t=Point(lot.Tile);if(t==null||!bounds.Contains(new Vector2(t.x,t.y)))continue;
                    float x=t.x+.5f,y=t.y-1;
                    if(town.Office.Service>0||town.Level(TownLife.Power)>=7)
                        effects.Put(sceneRoot,"Objects",StreetPart(2),x+1.35f,y,-.2f,Color.white,.72f,.72f);
                    if(town.Market.Outgoing!=null&&town.Market.Outgoing.Wait==0){
                        float u=Mathf.PingPong(now*.34f+town.City%3,1);
                        int kind=town.Level(TownLife.Road)>=7&&town.Level(TownLife.Industry)>=6?1:0;
                        if(Land(Tile(t.x,t.y-1)))effects.Put(sceneRoot,"Objects",StreetPart(kind),x+2*u-1,y,-.2f,Color.white,.68f,.68f);
                    }
                    if(--budget<=0)return;
                }
                if(e.R.Tech[5]>=7)foreach(var p in e.Ports){
                    var t=p.current_tile;if(t==null||!bounds.Contains(new Vector2(t.x,t.y)))continue;
                    int f=admiral.Closed(p.getID())?0:(int)(Mathf.PingPong(now,2.99f));
                    effects.Put(sceneRoot,"Objects",StreetPart(3,f),t.x+1.6f,t.y+.35f,-.1f,Color.white);
                    if(--budget<=0)return;
                }
            }
        }
    }
}