namespace SealUnity
{
    // Auto sprint may assist an untouched joystick, but an explicit mobile
    // button choice always wins. The HUD uses the same requested state as
    // movement; stamina and collisions affect actual running, not the choice.
    public sealed class RealmRunMode
    {
        enum Mode { Automatic, Walk, Run }
        Mode mode;
        public bool Requested(bool autoSprint,float magnitude)
            =>mode==Mode.Run||mode==Mode.Automatic&&autoSprint&&magnitude>.95f;
        public void Toggle(bool autoSprint,float magnitude)
            =>mode=Requested(autoSprint,magnitude)?Mode.Walk:Mode.Run;
        public void Reset()=>mode=Mode.Automatic;
        public static bool IsRunning(float magnitude,float stamina,bool shift,bool mobileRequested)
            =>magnitude>.1f&&stamina>3&&(shift||mobileRequested);
        public static float BaseSpeed(bool running)=>running?6f:3.3f;
    }
}
