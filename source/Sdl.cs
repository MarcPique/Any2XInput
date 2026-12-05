using System.Runtime.InteropServices;
namespace Any2XInput;
internal static class Sdl
{
    const string D="SDL3.dll";
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_Init(uint flags);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_Quit();
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetError();
    public static string Text(nint p)=>Marshal.PtrToStringUTF8(p)??"";
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)]string name,[MarshalAs(UnmanagedType.LPUTF8Str)]string value);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_PumpEvents();
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_FlushEvents(uint min,uint max);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_UpdateJoysticks();
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetJoysticks(out int count);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_free(nint ptr);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetJoystickNameForID(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetJoystickPathForID(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern ushort SDL_GetJoystickVendorForID(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern ushort SDL_GetJoystickProductForID(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetJoystickTypeForID(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetJoystickConnectionState(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_OpenJoystick(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_CloseJoystick(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_JoystickConnected(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_IsGamepad(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_OpenGamepad(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern void SDL_CloseGamepad(nint pad);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetGamepadJoystick(nint pad);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetGamepadType(nint pad);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetNumJoystickAxes(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetNumJoystickButtons(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetNumJoystickHats(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern short SDL_GetJoystickAxis(nint joystick,int axis);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetJoystickButton(nint joystick,int button);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern byte SDL_GetJoystickHat(nint joystick,int hat);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern short SDL_GetGamepadAxis(nint pad,int axis);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetGamepadButton(nint pad,int button);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_GetJoystickPowerInfo(nint joystick,out int percent);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RumbleJoystick(nint joystick,ushort low,ushort high,uint ms);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickLED(nint joystick,byte r,byte g,byte b);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GamepadHasSensor(nint pad,int type);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetGamepadSensorEnabled(nint pad,int type,[MarshalAs(UnmanagedType.I1)]bool enabled);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetGamepadSensorData(nint pad,int type,[Out]float[] data,int num);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern uint SDL_GetJoystickProperties(nint joystick);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetBooleanProperty(uint props,[MarshalAs(UnmanagedType.LPUTF8Str)]string key,[MarshalAs(UnmanagedType.I1)]bool fallback);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern nint SDL_GetGamepadMapping(nint pad);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern int SDL_AddGamepadMapping([MarshalAs(UnmanagedType.LPUTF8Str)]string mapping);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] public static extern uint SDL_AttachVirtualJoystick(ref VirtualDesc desc);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_DetachVirtualJoystick(uint id);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualAxis(nint joystick,int axis,short value);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualButton(nint joystick,int button,[MarshalAs(UnmanagedType.I1)]bool value);
    [DllImport(D,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualHat(nint joystick,int hat,byte value);
    [StructLayout(LayoutKind.Sequential)] public struct VirtualDesc
    {
        public uint Version;public ushort Type,Padding,Vendor,Product,Axes,Buttons,Balls,Hats,Touchpads,Sensors,Padding2,Padding3;public uint ButtonMask,AxisMask;
        public nint Name,TouchpadDesc,SensorDesc,Userdata,Update,SetPlayerIndex,Rumble,RumbleTriggers,SetLed,SendEffect,SetSensorsEnabled,Cleanup;
    }
    public static void Init()
    {
        foreach(var hint in new[]{"SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS","SDL_JOYSTICK_HIDAPI","SDL_JOYSTICK_HIDAPI_PS3","SDL_JOYSTICK_HIDAPI_PS4","SDL_JOYSTICK_HIDAPI_PS5","SDL_JOYSTICK_HIDAPI_SWITCH","SDL_JOYSTICK_HIDAPI_JOY_CONS","SDL_JOYSTICK_HIDAPI_COMBINE_JOY_CONS","SDL_JOYSTICK_HIDAPI_WII","SDL_JOYSTICK_HIDAPI_GAMECUBE"}) SDL_SetHint(hint,"1");
        // Exclude ViGEm's output to prevent recursive emulation. Genuine 360 pads remain on native XInput.
        SDL_SetHint("SDL_GAMECONTROLLER_IGNORE_DEVICES","0x045e/0x028e");
        foreach(var driver in new[]{"LUNA","NINTENDO_CLASSIC","SHIELD","STADIA","STEAM","STEAMDECK","STEAM_HORI","LG4FF","SWITCH2"})SDL_SetHint("SDL_JOYSTICK_HIDAPI_"+driver,"1");
        if(!SDL_Init(0x2000|0x200)) throw new InvalidOperationException("SDL3: "+Text(SDL_GetError()));
    }
}
