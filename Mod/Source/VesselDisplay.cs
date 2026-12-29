using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Tides.Naval
{
    public sealed partial class TidesRuntime
    {
        sealed class Skin
        {
            public Texture2D Texture;
            public Sprite Image,Bow,Stern;
            public int Seen;
            public MapShip Layout;
        }
        sealed class ExchangeLog
        {
            public long From,To;
            public string Text;
            public bool Hit;
        }
        readonly List<ExchangeLog> salvos=new List<ExchangeLog>();
        readonly Dictionary<Blueprint,Skin> skins=new Dictionary<Blueprint,Skin>();
        sealed class PaintState
        {
            public Contact Unit;
            public Rig Machine;
            public Sprite Image;
        }
        volatile Dictionary<Actor,PaintState> paint;
        int painted,rounds,hits;
        static Texture2D Paint(Blueprint plan,MapShip layout=null)
        {
            int w=layout==null?ShipArt.W:MapShip.FW,h=layout==null?ShipArt.H:MapShip.FH;
            int[] pixels=layout==null?new ShipArt(plan).Pixels:layout.FinePixels();
            var colors=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int c=pixels[y*w+x];
                if(c!=0)colors[(h-y-1)*w+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
            image.name="Tides/"+plan.Name;image.filterMode=FilterMode.Point;image.wrapMode=TextureWrapMode.Clamp;
            image.SetPixels32(colors);image.Apply(false,true);
            return image;
        }
        void EnableShips()
        {
            var method=AccessTools.Method(typeof(ActorManager),"calculateVisibleActors",Type.EmptyTypes);
            const string id="tides.cities.vessel-art";
            if(method==null)throw new MissingMethodException("ActorManager.calculateVisibleActors");
            var prior=Harmony.GetPatchInfo(method);
            if(prior==null||!System.Linq.Enumerable.Contains(prior.Owners,id))
                new Harmony(id).Patch(method,postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(OnVesselSprite)));
        }
        // Swap this frame's render buffers after the normal and parallel batches are both complete.
        static void OnVesselSprite(ActorManager __instance)
        {
            var sim=live;
            if(ReferenceEquals(sim,null))return;
            var map=sim.paint;
            if(map==null)return;
            var visible=__instance.visible_units;var data=__instance.render_data;
            if(visible==null||data==null||data.main_sprites==null||data.main_sprite_colored==null)return;
            int n=Math.Min(visible.count,Math.Min(data.main_sprites.Length,data.main_sprite_colored.Length));
            for(int i=0;i<n;i++)
            {
                var unit=visible.array[i];
                PaintState state;
                if(ReferenceEquals(unit,null)||!map.TryGetValue(unit,out state))continue;
                if(state.Machine!=null){
                    if(state.Machine.HP<=0||state.Machine.Driver!=unit.getID())continue;
                    if(data.flip_x_states!=null&&i<data.flip_x_states.Length){
                        if(state.Machine.Cool>0&&!unit.is_moving)data.flip_x_states[i]=state.Machine.Left;
                        else state.Machine.Left=data.flip_x_states[i];
                    }
                    sim.motorPaint++;
                }
                data.main_sprites[i]=state.Image;
                data.main_sprite_colored[i]=state.Image;
                if(state.Unit!=null)state.Unit.Flipped=data.flip_x_states!=null&&i<data.flip_x_states.Length&&data.flip_x_states[i];
                sim.painted++;
            }
        }
        Sprite civilian;
        static void DisposeSkin(Skin skin)
        {
            if(skin.Bow!=null){Destroy(skin.Bow);Destroy(skin.Stern);}
            Destroy(skin.Image);Destroy(skin.Texture);
        }
        void ClearPaint()
        {
            paint=null;
            if(civilian!=null){Destroy(civilian.texture);Destroy(civilian);civilian=null;}
            foreach(var pair in skins)DisposeSkin(pair.Value);
            skins.Clear();salvos.Clear();painted=rounds=hits=0;
            if(previewArt!=null)Destroy(previewArt);
            previewArt=null;drawing=null;draft=null;navyOwner=-1;
        }
        void PublishShips()
        {
            var next=new Dictionary<Actor,PaintState>(fleet.Count);
            foreach(var c in fleet)
            {
                Actor a;
                if(!actors.TryGetValue(c.Ship.Id,out a)||!Live(a))continue;
                Skin skin;
                if(!skins.TryGetValue(c.Plan,out skin))
                {
                    var layout=new MapShip(c.Plan);
                    var tex=Paint(c.Plan,layout);
                    var pivot=new Vector2(.5f,1f-MapShip.Water/(float)MapShip.H);
                    var sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),pivot,layout.Density*2,0,SpriteMeshType.FullRect);
                    sprite.name="Tides/"+c.Plan.Key;
                    skins[c.Plan]=skin=new Skin{Image=sprite,Texture=tex,Layout=layout};
                }
                next[a]=new PaintState{Image=skin.Image,Unit=c};skin.Seen=clock;
                if(c.Target==0)continue;
                rounds++;if(c.Hit)hits++;
                Actor target;
                long other=actors.TryGetValue(c.Target,out target)&&target.kingdom!=null?target.kingdom.id:-1;
                string receiver=other>=0&&states.ContainsKey(other)?states[other].Name:"敌方";
                string action=c.Group!=null&&c.Group.Focus==c.Target?"集火·"+c.Weapon:c.Weapon;
                string text=states[c.Nation].Name+" #"+c.Ship.Number+"  "+action+" → "+receiver+"   "+c.Outcome+
                    (c.Hit?"  "+c.Zone+" −"+c.Impact+"%":"");
                salvos.Insert(0,new ExchangeLog{From=c.Nation,To=other,Text=text,Hit=c.Hit});
                if(salvos.Count>40)salvos.RemoveAt(40);
            }
            foreach(var f in admiral.Fire.Resolved)
            {
                if(f.Damage>0)hits++;
                if(!states.ContainsKey(f.From)||!states.ContainsKey(f.To))continue;
                string text=states[f.From].Name+" #"+f.Number+"  "+(f.Focus?"集火·":"")+Armament.Names[(int)f.Kind]+
                    " → "+states[f.To].Name+"   "+f.End+(f.Damage>0?"  "+f.Zone+" −"+f.Damage+"%":"");
                salvos.Insert(0,new ExchangeLog{From=f.From,To=f.To,Text=text,Hit=f.Damage>0});
                if(salvos.Count>40)salvos.RemoveAt(40);
            }
            // Stateless boats (e.g. the sole survivor of an extinct kingdom) get only a
            // civilian silhouette, never an invented class, weapon, owner or new hit points.
            foreach(var a in actors.Values)if(Live(a)&&!next.ContainsKey(a))unassigned.Add(a);
            foreach(var a in unassigned)
            {
                if(!Live(a)||next.ContainsKey(a))continue;
                if(civilian==null)
                {
                    var neutral=new Blueprint(new Country(0,2,1,4,0,0,0),Yard.Hulls[1],0,0,0,0,0);
                    var tex=Paint(neutral,new MapShip(neutral));
                    civilian=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),
                        new Vector2(.5f,1f-MapShip.Water/(float)MapShip.H),MapShip.PPU*2,0,SpriteMeshType.FullRect);
                    civilian.name="Tides/Civilian";
                }
                next[a]=new PaintState{Image=civilian};
            }
            foreach(var pair in mounted){
                var a=World.world.units.get(pair.Key);
                if(!Live(a)||pair.Value.HP<=0)continue;
                next[a]=new PaintState{Machine=pair.Value,Image=MotorSprite(pair.Value,a.is_moving&&(clock&1)!=0)};
            }
            paint=next.Count>0?next:null;
            if(clock%30!=0)return;
            var stale=new List<Blueprint>();
            foreach(var kv in skins)if(clock-kv.Value.Seen>120)stale.Add(kv.Key);
            foreach(var p in stale){DisposeSkin(skins[p]);skins.Remove(p);}
        }
    }
}
