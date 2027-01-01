namespace SealUnity
{
    // The closed beta has one owner-approved destination and one shared party.
    // Invitations are personal; never interpret clipboard text as a URL.
    public static class RealmCoopInvite
    {
#if SEAL_SKY_0596_CLOSED_QA
        public static string Server => RealmSkyClosedQaPermit.PresenceEndpoint;
#else
        public const string Server = "wss://coop.sssmall75.ru/rpg";
#endif
        public const string Room = "ZLATO";
        public static bool ValidKey(string key){
            if(key==null||key.Length!=64)return false;
            foreach(char c in key)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;
            return true;
        }
        public static bool TryClipboard(string raw,out string invite){
            invite=null;if(raw==null||raw.Length>256)return false;
            string candidate=raw.Trim();if(!ValidKey(candidate))return false;
            invite=candidate;return true;
        }
    }
}
