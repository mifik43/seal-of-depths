namespace SealUnity
{
    // Independent demo state. Deliberately never reads or writes production saves.
    public sealed class DemoProgress
    {
        public bool Accepted { get; private set; }
        public bool SealFound { get; private set; }
        public bool Completed { get; private set; }
        public int Gold { get; private set; }
        public bool Accept()
        {
            if (Accepted) return false;
            Accepted = true;
            return true;
        }
        public bool OpenChest()
        {
            if (!Accepted || SealFound) return false;
            SealFound = true;
            Gold += 25;
            return true;
        }
        public bool Complete()
        {
            if (!Accepted || !SealFound || Completed) return false;
            Completed = true;
            Gold += 30;
            return true;
        }
        public string Quest => !Accepted ? "Поговори с хранительницей Ариной" :
            !SealFound ? "Войди в руины и отыщи печать" :
            !Completed ? "Вернись к Арине с печатью" : "Печать возвращена!";
    }
}
