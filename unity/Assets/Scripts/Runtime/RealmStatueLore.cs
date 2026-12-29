namespace SealUnity
{
    // Existing statue models become readable world records. This is purely
    // contextual lore; no inventory, blessing, XP, reward or save mutation.
    public enum RealmStatueKind { None, HarbourHistorian, HarbourSentinel, MoonstoneKeeper }
    public static class RealmStatueLore
    {
        public static string Title(RealmStatueKind kind)=>kind==RealmStatueKind.HarbourHistorian?"Летописец гавани":kind==RealmStatueKind.HarbourSentinel?"Страж гавани":kind==RealmStatueKind.MoonstoneKeeper?"Лунный хранитель":null;
        public static bool InArea(RealmStatueKind kind,DemoArea area)=>
            (kind==RealmStatueKind.HarbourHistorian||kind==RealmStatueKind.HarbourSentinel)&&area==DemoArea.Town||kind==RealmStatueKind.MoonstoneKeeper&&area==DemoArea.Ruins;
        public static string Read(RealmStatueKind kind,DemoArea area,bool accepted,bool sealFound,bool completed,bool guardianDefeated)
        {
            if(!InArea(kind,area))return null;
            if(kind==RealmStatueKind.HarbourHistorian){
                const string history="Летопись гавани: хранители спрятали Печать в руинах за этой аркой. ";
                return history+(completed?"Печать уже возвращена. Дорога в Берёзовую слободу открыта.":sealFound?"Печать найдена. Верни её Арине.":accepted?"Пройди за арку и отыщи реликварий.":"За поручением обратись к Арине у площади.");
            }
            if(kind==RealmStatueKind.HarbourSentinel){
                const string pledge="Надпись стража: «Не всякий, кто носит меч, достоин Печати». ";
                return pledge+(completed?"Ищи новое испытание в Берёзовой слободе.":sealFound?"Возвращайся к Арине, не оставляй Печать в руинах.":"Реликварий охраняет страж. Алтарь в глубине руин помогает восстановить силы.");
            }
            const string moon="Скрижаль Лунного хранителя: ";
            return moon+(completed?"Печать уже возвращена. Храм хранит память о твоём подвиге.":sealFound?"Ты забрал Печать. Выйди через портал напротив реликвария и вернись к Арине.":!accepted?"Право забрать Печать даёт поручение Арины. Вернись в гавань.":guardianDefeated?"Страж пал. Реликварий теперь доступен в конце зала.":"Печать лежит в реликварии в конце зала, но сначала победи стража. Алтарь слева восстановит силы.");
        }
    }
}
