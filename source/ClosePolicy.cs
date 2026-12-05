namespace Any2XInput;
internal static class ClosePolicy
{
    public static bool KeepRunning(bool exiting,CloseReason reason,bool connected,bool keepWithoutControllers)=>!exiting&&reason==CloseReason.UserClosing&&(connected||keepWithoutControllers);
}
