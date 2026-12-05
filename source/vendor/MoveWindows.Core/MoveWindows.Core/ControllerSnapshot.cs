namespace MoveWindows.Core;

public sealed record ControllerSnapshot(MoveDeviceInfo Device, MoveConnectionStatus Status, MoveControllerState? State, MotionState Motion, string FriendlyName, ControllerRole Role, string Profile, OutputMode OutputMode, RgbColor Led, string? LastError = null, byte LedBrightness = byte.MaxValue, int LedIdleTimeoutSeconds = 30, bool LedAutoOff = true, bool LedIsOn = true, bool IsFinding = false, bool LedMulticolor = false, bool UsbAvailable = false);
