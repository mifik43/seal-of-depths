namespace SealUnity
{
    /// Presentation only: an explicit weapon replaces the class's starter
    /// model. Jewellery occupies the existing attack slot but is not a weapon.
    public static class RealmWeaponLook
    {
        public static string Key(RealmClass cls,string equipped)
        {
            switch(equipped){
                case "sword":
                case "steel_sword":return "saber";
                case "bow":return "bow";
                case "hammer":
                case "mace":return "hammer";
                case "staff":return "staff";
            }
            return cls==RealmClass.Archer?"bow":cls==RealmClass.Tank?"hammer":
                cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman?"staff":"saber";
        }

        // Reuse the authored upper-body animation for the held shape, without
        // ever passing this visual class to attack, stats or reach calculations.
        public static RealmClass PoseClass(RealmClass cls,string equipped)
        {
            switch(Key(cls,equipped)){
                case "bow":return RealmClass.Archer;
                case "hammer":return RealmClass.Tank;
                case "staff":return cls==RealmClass.Healer||cls==RealmClass.Shaman?cls:RealmClass.Mage;
                default:return cls==RealmClass.Duelist?RealmClass.Duelist:RealmClass.Warrior;
            }
        }
    }
}
