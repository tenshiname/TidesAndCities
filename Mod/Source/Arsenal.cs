using HarmonyLib;
using NeoModLoader.General;
using UnityEngine;
namespace Tides.Naval {
    internal sealed partial class TownArt {
        internal static Sprite LongGun(int age){
            var a=new TownArt(22,12);
            int wood=age<8?board:age==10?0x39dde4:0x738176;
            int length=age==8?17:age==9?22:20;
            a.B(0,2,6,5,line);a.B(1,3,4,3,wood);
            a.B(4,4,10,4,line);a.B(5,5,8,2,wood);
            a.B(8,6,length-8,3,line);a.B(8,7,length-9,1,age==10?0x97faff:stone);
            a.B(7,3,3,2,line);a.B(8,4,1,1,straw);
            if(age==6){a.B(6,7,2,3,timber);a.B(7,9,1,1,straw);}
            if(age==7)a.B(9,5,2,2,rim);
            if(age>=8){a.B(10,2,3,3,line);a.B(11,3,1,2,steel);}
            if(age==9){a.B(8,9,7,2,line);a.B(14,9,1,2,0x7cb2cd);}
            if(age==10){a.B(13,4,5,6,line);a.B(14,5,3,4,wood);a.B(15,6,1,3,rim);}
            return a.Make("Tides/Arms/"+age,6,14);
        }
    }
    public sealed partial class TidesRuntime {
        static readonly Sprite[] gunImages=new Sprite[11];
        static readonly EquipmentAsset[] guns=new EquipmentAsset[11];
        static int GunTier(Item item){
            if(item==null)return 0;
            var asset=item.getAsset();
            if(asset!=null)for(int i=6;i<=10;i++)if(asset==guns[i])return i;
            return 0;
        }
        static void GunIcon(Item __instance,ref Sprite __result){
            int tier=GunTier(__instance);if(tier>0)__result=gunImages[tier];
        }
        internal static void RegisterArsenal(){
            var frames=AccessTools.Field(typeof(ItemAsset),"gameplay_sprites");
            for(int n=6;n<=10;n++){
                var gun=guns[n]=(EquipmentAsset)AssetManager.items.clone("tides_rifle_"+n,"bow_steel");
                gun.is_pool_weapon=false;gun.pool_rate=0;
                gun.projectile=n==10?"plasma_ball":"shotgun_bullet";
                gun.translation_key=gun.id;
                gun.base_stats=new BaseStats();
                gun.base_stats["damage"]=9+(n-6)*4;
                gun.base_stats["range"]=FieldDoctrine.Range(n);
                gun.base_stats["attack_speed"]=(n-7)*3;
                gun.equipment_value=30+(n-6)*9;
                gunImages[n]=TownArt.LongGun(n);
                frames.SetValue(gun,new[]{gunImages[n]});
                LM.AddToCurrentLocale(gun.getLocaleID(),KitName(n));
                LM.AddToCurrentLocale(gun.getDescriptionID(),"军械工坊制 · 射程 "+FieldDoctrine.Range(n)+" 格");
            }
            new Harmony("tides.armory").Patch(AccessTools.Method(typeof(Item),"getSprite"),postfix:new HarmonyMethod(typeof(TidesRuntime),nameof(GunIcon)));
        }
        static int Issued(Actor a)=>GunTier(a?.equipment?.weapon?.getItem());
        bool IssueGun(Entry e,Works shop,City city,Actor actor,int tier){
            var slot=actor.equipment.weapon;
            if(slot==null||!slot.canChangeSlot()||shop.Parts<2||tier<6||tier>10)return false;
            var old=slot.getItem();int prev=GunTier(old);
            if(prev>=tier||old!=null&&(old.isEternal()||!old.isDestroyable()||old.data.created_by_player||old.data.favorite||
                prev==0&&old.getAsset().equipment_value>=guns[tier].equipment_value))return false;
            var maker=city.leader??actor;
            var item=World.world.items.generateItem(guns[tier],e.K,maker.getName(),1,maker);
            if(item==null)return false;
            item.data.name=KitName(tier);
            if(old!=null){slot.takeAwayItem();city.tryToPutItem(old);}
            actor.equipment.setItem(item,actor);actor.setStatsDirty();
            shop.Spend(2);kitCount++;gearMade++;return true;
        }
    }
}
