using UnityEngine;
namespace SealUnity
{
    public static class RealmInventoryArt
    {
        // Every ID in the real local economy has a visible original icon.
        public static string Key(string id)
        {
            switch(id){
                case "herbs":return "herbs";case "iron_ore":return "ore";case "crystal":return "crystal";
                case "leather_armor":return "hide";case "iron_armor":return "plate";case "reinforced_armor":return "reinforced";case "wooden_armor":return "wooden_armor";
                case "linen_clothing":return "vest";case "healing_potion":return "health";case "mana_potion":return "mana";
                case "deep_ointment":return "tonic";case "pearl_infusion":return "pearl_infusion";case "wing_balm":return "wing_balm";case "salt_tincture":return "elixir";
                case "sword":return "sword";case "steel_sword":return "steel_sword";case "staff":return "staff";case "ring":return "jewel";case "pearl_ring":return "pearl_ring";
                case "realm_relic":return "arcane";case "seal_fragment":return "medal";
                case "cloth":case "silk":case "web":case "wood":case "leather":case "charcoal":case "stone":case "resin":case "feathers":case "scales":case "salt":case "pearl":case "sand":case "ash":case "grain":case "iron_ingot":case "steel_ingot":case "nails":case "leather_strips":case "plank":case "glass":case "brick":case "shield":case "wing_lining":case "scale_cape":case "boots":case "ash_smoke":case "fantasy_venom":case "glass_lens":case "ship_hull":case "ship_plank":case "bread":case "travel_bread":case "stone_arch":case "cut_crystal":return id;
                default:return "medal"; // a new, unrecognized item still has artwork
            }
        }
        public static Color Rarity(RealmMarketItem item,CraftGearView gear)
        {
            if(gear!=null){switch(gear.Quality){case CraftQuality.Strong:return new Color(.30f,.68f,.42f);case CraftQuality.Rare:return new Color(.31f,.64f,.95f);case CraftQuality.Crown:return new Color(.71f,.42f,.92f);case CraftQuality.Sky:return new Color(1,.74f,.26f);}}
            if(item.Category=="quest"||item.Category=="relic")return new Color(.94f,.74f,.37f);
            return new Color(.43f,.50f,.60f);
        }
        public static string Quality(RealmMarketItem item,CraftGearView gear)=>gear!=null?RealmCraftHud.QualityName(gear.Quality):item.Category=="quest"?"Квестовый":item.Category=="relic"?"Реликвия":"Обычный";
        // Same pre-critical, pre-rune, pre-resistance formula as DemoBootstrap.Attack.
        public static int HitPower(DemoProgress p,bool magic)
        {
            var c=p.Character;if(c==null)return 0;
            if(magic&&c.Class==RealmClass.Healer)return 25+c.Intellect*3+p.MagicTalentDamage;
            int d=(magic?31:24)+p.Strength+p.Level*2+p.EquipmentAttack+(magic?p.MagicTalentDamage:p.PhysicalTalentDamage);
            return d+(magic?c.Intellect+(c.Class==RealmClass.Mage?8:c.Class==RealmClass.Shaman?4:0):c.Class==RealmClass.Archer?c.Awareness+c.Agility/2:c.Class==RealmClass.Duelist?c.Agility:c.Strength);
        }
    }
}
