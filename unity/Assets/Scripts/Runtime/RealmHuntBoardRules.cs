using System;

namespace SealUnity
{
    // A view of the existing single daily hunt. No invented account, ranking,
    // external currency, tasks or persistence fields.
    public enum HuntBoardPhase { Locked,Available,Hunting,Ready,Claimed }
    public enum HuntBoardAction { None,Accept,Claim }
    public readonly struct RealmHuntBoardState
    {
        public readonly HuntBoardPhase Phase;
        public readonly HuntBoardAction Action;
        public readonly int Kills,Goal,RewardXp,RewardGold,ResetMinutes;
        public RealmHuntBoardState(HuntBoardPhase phase,int kills,int reset){
            Phase=phase;Kills=kills;Goal=DemoProgress.HuntGoal;RewardXp=DemoProgress.HuntRewardXp;RewardGold=DemoProgress.HuntRewardGold;
            ResetMinutes=reset;Action=phase==HuntBoardPhase.Available?HuntBoardAction.Accept:phase==HuntBoardPhase.Ready?HuntBoardAction.Claim:HuntBoardAction.None;
        }
        public string Status=>Phase==HuntBoardPhase.Available?"Доступен":Phase==HuntBoardPhase.Hunting?"В пути":
            Phase==HuntBoardPhase.Ready?"Награда готова":Phase==HuntBoardPhase.Claimed?"Исполнен":"Недоступен";
        public string Button=>Phase==HuntBoardPhase.Available?"Принять приказ":Phase==HuntBoardPhase.Ready?"Получить награду":
            Phase==HuntBoardPhase.Hunting?"Вернуться к охоте":Phase==HuntBoardPhase.Claimed?"Награда получена":"Приказ недоступен";
        public string Note=>Phase==HuntBoardPhase.Claimed?
            "Новый приказ через "+(ResetMinutes/60)+" ч "+(ResetMinutes%60).ToString("00")+" мин игрового времени.":
            Phase==HuntBoardPhase.Locked?"Присягни царству и подойди к доске.":Phase==HuntBoardPhase.Ready?"Верни приказ и забери награду здесь.":
            Phase==HuntBoardPhase.Hunting?"Прогресс сохранится до сдачи приказа.":"После сдачи новый приказ — на следующий игровой день.";
    }
    public static class RealmHuntBoardRules
    {
        public static RealmHuntBoardState Read(DemoProgress p,long minutes,bool atBoard)
        {
            if(p?.Character==null||!p.Enlisted||minutes<0||minutes>1000000000||minutes/1440<p.HuntDay)
                return new RealmHuntBoardState(HuntBoardPhase.Locked,0,0);
            if(!atBoard)return new RealmHuntBoardState(HuntBoardPhase.Locked,p.HuntActive||p.HuntClaimed&&minutes/1440==p.HuntDay?p.HuntKills:0,0);
            if(p.HuntActive)return new RealmHuntBoardState(p.HuntKills==DemoProgress.HuntGoal?HuntBoardPhase.Ready:HuntBoardPhase.Hunting,p.HuntKills,0);
            if(p.HuntClaimed&&minutes/1440==p.HuntDay)return new RealmHuntBoardState(HuntBoardPhase.Claimed,DemoProgress.HuntGoal,(int)(1440-minutes%1440));
            return new RealmHuntBoardState(HuntBoardPhase.Available,0,0);
        }
        // Re-evaluate the exact painted action at dispatch. A stale tap cannot
        // change from accept to claim, or pay out twice.
        public static bool Apply(DemoProgress p,long minutes,bool atBoard,HuntBoardAction expected)
        {
            if(expected==HuntBoardAction.None||Read(p,minutes,atBoard).Action!=expected)return false;
            return expected==HuntBoardAction.Accept?p.AcceptHunt(minutes):expected==HuntBoardAction.Claim&&p.ClaimHunt(minutes);
        }
    }
}
