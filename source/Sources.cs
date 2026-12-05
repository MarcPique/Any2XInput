using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using MoveWindows.Core;

namespace Any2XInput;

internal abstract class InputSource : IDisposable
{
    public string Key { get; protected set; }="";
    public string Name { get; protected set; }="";
    public string Family { get; protected set; }="";
    public string Kind { get; protected set; }="Mando";
    public string Mapping { get; protected set; }="";
    public string[] LegacyKeys { get; protected set; }=[];
    public string Transport { get; protected set; }="";
    public string Battery { get; protected set; }="—";
    public string Status { get; set; }="Detectado";
    public string OutputName { get; set; }="—";
    public ushort Vid { get; protected set; }
    public ushort Pid { get; protected set; }
    public bool NativeXInput { get; protected set; }
    public bool HasRumble { get; protected set; }
    public bool HasLed { get; protected set; }
    public InputFrame Frame { get; protected set; }=new(){Live=false};
    public PadState Output { get; set; }=new();
    public Vector2 TiltCenter { get; set; }
    public abstract bool Read();
    public abstract void Rumble(byte low,byte high);
    public abstract void Led(Color color);
    public abstract void Dispose();
    public override string ToString()=>Name;
    protected static string Hash(string v)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(v)))[..24];
    protected static void Digital(PadState p, bool[] b, int source,string target) {if(source>=0&&source<b.Length&&b[source])p.Set(target,1);}
    protected static void Hat(PadState p, byte h) {if((h&1)!=0)p.Set("Up",1);if((h&2)!=0)p.Set("Right",1);if((h&4)!=0)p.Set("Down",1);if((h&8)!=0)p.Set("Left",1);}
}

internal sealed class SdlSource : InputSource
{
    public uint Id { get; }
    readonly nint joystick,gamepad;
    readonly bool gyro,accel;
    public bool Mapped => gamepad!=0;
    public SdlSource(uint id)
    {
        Id=id;Vid=Sdl.SDL_GetJoystickVendorForID(id);Pid=Sdl.SDL_GetJoystickProductForID(id);
        string rawName=Sdl.Text(Sdl.SDL_GetJoystickNameForID(id));var path=Sdl.Text(Sdl.SDL_GetJoystickPathForID(id));
        string previousName=Vid==0x3537&&Pid==0x1041?"GameSir Nova Lite":rawName;
        LegacyKeys=["sdl:"+Hash($"{Vid:x4}:{Pid:x4}:{path}:{previousName}"),"sdl:"+Hash($"{Vid:x4}:{Pid:x4}:{path}:{rawName}")];
        Key="sdl:"+Hash($"{Vid:x4}:{Pid:x4}:{path}:{(path.Length==0?rawName:"")}");
        if(Sdl.SDL_IsGamepad(id)) gamepad=Sdl.SDL_OpenGamepad(id);
        joystick=gamepad!=0?Sdl.SDL_GetGamepadJoystick(gamepad):Sdl.SDL_OpenJoystick(id);
        if(joystick==0)throw new IOException(Sdl.Text(Sdl.SDL_GetError()));
        int type=gamepad!=0?Sdl.SDL_GetGamepadType(gamepad):0;
        if(gamepad!=0){nint mapping=Sdl.SDL_GetGamepadMapping(gamepad);try{Mapping=Sdl.Text(mapping);}finally{if(mapping!=0)Sdl.SDL_free(mapping);}}else Mapping="raw joystick · "+path;
        NativeXInput=type is 2 or 3;
        var identity=ControllerCatalog.Resolve(Vid,Pid,rawName,type,Sdl.SDL_GetJoystickTypeForID(id));Name=identity.Name;Family=identity.Family;Kind=identity.Kind;
        HasRumble=Sdl.SDL_GetBooleanProperty(Sdl.SDL_GetJoystickProperties(joystick),"SDL.joystick.cap.rumble",false);
        HasLed=Sdl.SDL_GetBooleanProperty(Sdl.SDL_GetJoystickProperties(joystick),"SDL.joystick.cap.rgb_led",false);
        if(gamepad!=0) {gyro=Sdl.SDL_GamepadHasSensor(gamepad,2)&&Sdl.SDL_SetGamepadSensorEnabled(gamepad,2,true);accel=Sdl.SDL_GamepadHasSensor(gamepad,1)&&Sdl.SDL_SetGamepadSensorEnabled(gamepad,1,true);}
    }
    public override bool Read()
    {
        if(!Sdl.SDL_JoystickConnected(joystick))return false;
        var f=new InputFrame {Axes=new float[Math.Clamp(Sdl.SDL_GetNumJoystickAxes(joystick),0,64)],Buttons=new bool[Math.Clamp(Sdl.SDL_GetNumJoystickButtons(joystick),0,256)],Hats=new byte[Math.Clamp(Sdl.SDL_GetNumJoystickHats(joystick),0,16)]};
        for(int i=0;i<f.Axes.Length;i++){short a=Sdl.SDL_GetJoystickAxis(joystick,i);f.Axes[i]=a/(a<0?32768f:32767f);}
        for(int i=0;i<f.Buttons.Length;i++)f.Buttons[i]=Sdl.SDL_GetJoystickButton(joystick,i);
        for(int i=0;i<f.Hats.Length;i++)f.Hats[i]=Sdl.SDL_GetJoystickHat(joystick,i);
        var p=f.Standard;
        if(gamepad!=0)
        {
            string[] names=["A","B","X","Y","Back","Guide","Start","L3","R3","LB","RB","Up","Down","Left","Right"];
            for(int i=0;i<names.Length;i++)if(Sdl.SDL_GetGamepadButton(gamepad,i))p.Set(names[i],1);
            for(int i=0;i<6;i++){short a=Sdl.SDL_GetGamepadAxis(gamepad,i);float v=a/(a<0?32768f:32767f);if(i is 1 or 3)v=-v;p.Set(Controls.Axes[i],v);}
        }
        else if(Vid==0x3537 && Pid==0x1041) Nova(f);
        else
        {
            string[] names=["A","B","X","Y","LB","RB","Back","Start","L3","R3","Guide"];
            for(int i=0;i<names.Length;i++)Digital(p,f.Buttons,i,names[i]);
            for(int i=0;i<Math.Min(4,f.Axes.Length);i++)p.Set(Controls.Axes[i],f.Axes[i]*(i is 1 or 3?-1:1));
            if(f.Axes.Length>=6){p.LT=(f.Axes[4]+1)/2;p.RT=(f.Axes[5]+1)/2;}
            if(f.Hats.Length>0)Hat(p,f.Hats[0]);
        }
        float[] v3=new float[3];if(accel&&Sdl.SDL_GetGamepadSensorData(gamepad,1,v3,3))f.Accel=new(v3[0],v3[1],v3[2]);
        if(gyro&&Sdl.SDL_GetGamepadSensorData(gamepad,2,v3,3))f.Gyro=new(v3[0],v3[1],v3[2]);
        int power=Sdl.SDL_GetJoystickPowerInfo(joystick,out int percent);
        Battery=power switch {3=>percent>=0?$"{percent}% · cargando":"Cargando",4=>"100%",2=>percent>=0?$"{percent}%":"Batería",1=>"Cable",_=>"—"};
        Transport=Sdl.SDL_GetJoystickConnectionState(joystick) switch {1=>"USB / cable",2=>"Bluetooth / radio",_=>"SDL3"};
        Frame=f;return true;
    }
    internal static void Nova(InputFrame f)
    {
        string[] names=["A","B","","X","Y","","LB","RB","","","Back","Start","Guide","L3","R3"];
        for(int i=0;i<names.Length;i++)if(names[i]!="")Digital(f.Standard,f.Buttons,i,names[i]);
        // Nova Lite Home+A: Windows SDL exposes X,Y,Y,Z,R,R. WinMM exposes X,Y,Z,R.
        // Use the distinct physical stick axes; a2 is a duplicate of left Y on the six-axis route.
        int[] axes=f.Axes.Length>=6?[0,1,3,4]:[0,1,2,3];
        for(int i=0;i<axes.Length;i++)if(axes[i]<f.Axes.Length)f.Standard.Set(Controls.Axes[i],f.Axes[axes[i]]*(i is 1 or 3?-1:1));
        f.Standard.LT=f.Buttons.Length>8&&f.Buttons[8]?1:0;f.Standard.RT=f.Buttons.Length>9&&f.Buttons[9]?1:0;
        if(f.Hats.Length>0)Hat(f.Standard,f.Hats[0]);
    }
    public override void Rumble(byte low,byte high) {if(HasRumble)Sdl.SDL_RumbleJoystick(joystick,(ushort)(low*257),(ushort)(high*257),1000);}
    public override void Led(Color c) {if(HasLed)Sdl.SDL_SetJoystickLED(joystick,c.R,c.G,c.B);}
    public override void Dispose() {if(gamepad!=0)Sdl.SDL_CloseGamepad(gamepad);else if(joystick!=0)Sdl.SDL_CloseJoystick(joystick);}
}

internal sealed class MoveSource : InputSource
{
    readonly IMoveDevice device;
    readonly CancellationTokenSource stop=new();
    readonly Task reader;
    MoveControllerState? latest;
    string? fault;
    Color led=Color.CornflowerBlue;
    public MoveSource(IMoveDevice d)
    {
        device=d;Key="move:"+d.Info.StableId;Name=d.Info.DisplayName;Family="PlayStation · Move "+d.Info.Model;Vid=d.Info.VendorId;Pid=d.Info.ProductId;Transport=d.Info.Connection.ToString();HasLed=true;HasRumble=true;
        d.StateChanged+=(_,s)=>Volatile.Write(ref latest,s);
        reader=Task.Run(async()=>{try{await d.StartAsync(stop.Token);}catch(OperationCanceledException){}catch(Exception e){fault=e.Message;}});
    }
    public override bool Read()
    {
        if(fault!=null){Status=fault;return false;}
        var s=Volatile.Read(ref latest);
        bool live=s!=null&&(DateTimeOffset.UtcNow-s.Timestamp).TotalSeconds<1.5;
        var f=new InputFrame {Live=live};
        if(live&&s!=null)
        {
            MoveButtons[] buttons=[MoveButtons.Cross,MoveButtons.Circle,MoveButtons.Square,MoveButtons.Triangle,MoveButtons.Select,MoveButtons.Start,MoveButtons.Ps,MoveButtons.Move,MoveButtons.Trigger];
            f.Buttons=buttons.Select(s.IsPressed).ToArray();f.Axes=[s.Trigger/127.5f-1];f.Accel=s.Motion.Accelerometer;f.Gyro=s.Motion.Gyroscope;
            string[] names=["A","B","X","Y","Back","Start","Guide","LB"];
            for(int i=0;i<names.Length;i++)Digital(f.Standard,f.Buttons,i,names[i]);f.Standard.RT=s.Trigger/255f;
            Battery=s.Battery.DisplayText.Replace("Charging","Cargando").Replace("Unknown","—");
        }
        else Battery="—";
        Frame=f;return !reader.IsCompleted || live;
    }
    public override void Led(Color c){led=c;Send(0);}
    public override void Rumble(byte low,byte high)=>Send(Math.Max(low,high));
    void Send(byte rumble)
    {
        _=Task.Run(async()=>{try{using var timeout=new CancellationTokenSource(500);await device.SetOutputAsync(new(new(led.R,led.G,led.B),rumble),timeout.Token);}catch(Exception e){fault=e.Message;}});
    }
    public override void Dispose()
    {
        stop.Cancel();
        // Disposing the stream also releases a pending read on a sleeping USB endpoint.
        try{device.DisposeAsync().AsTask().Wait(800);}catch{}
        try{reader.Wait(800);}catch{}
        stop.Dispose();
    }
}

internal sealed class NovaWinmmSource : InputSource
{
    readonly uint id;
    public NovaWinmmSource(uint id){this.id=id;Key="nova:winmm";Name="GameSir Nova Lite";Family="GameSir · respaldo WinMM";Vid=0x3537;Pid=0x1041;Transport="Home + A · Bluetooth";}
    public override bool Read()
    {
        var j=Winmm.Read(id,out var error);if(error!=0)return false;
        if(Winmm.IsEmpty(j)){Frame=new(){Live=false};return true;}
        var f=new InputFrame {Axes=[(j.X-32767f)/32768,(j.Y-32767f)/32768,(j.Z-32767f)/32768,(j.R-32767f)/32768],Buttons=Enumerable.Range(0,32).Select(i=>(j.Buttons&(1u<<i))!=0).ToArray(),Hats=[0]};
        if(j.Pov<36000){int d=((int)j.Pov+2250)/4500%8;f.Hats[0]=new byte[]{1,3,2,6,4,12,8,9}[d];}SdlSource.Nova(f);Frame=f;return true;
    }
    public override void Rumble(byte low,byte high){}
    public override void Led(Color c){}
    public override void Dispose(){}
}
internal static class Winmm
{
    [StructLayout(LayoutKind.Sequential)]internal struct JoyInfo{public uint Size,Flags,X,Y,Z,R,U,V,Buttons,ButtonNumber,Pov,Reserved1,Reserved2;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Caps
    {
        public ushort Mid,Pid;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;
        public uint Xmin,Xmax,Ymin,Ymax,Zmin,Zmax,NumButtons,PeriodMin,PeriodMax,Rmin,Rmax,Umin,Umax,Vmin,Vmax,Capabilities,MaxAxes,NumAxes,MaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string RegKey;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Oem;
    }
    [DllImport("winmm.dll")]static extern uint joyGetNumDevs();
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern uint joyGetDevCapsW(UIntPtr id,out Caps caps,uint size);
    [DllImport("winmm.dll")]static extern uint joyGetPosEx(uint id,ref JoyInfo info);
    public static bool IsEmpty(JoyInfo j)=>j.X==0&&j.Y==0&&j.Z==0&&j.R==0&&j.U==0&&j.V==0&&j.Buttons==0&&j.Pov==0;
    public static uint? FindNova(){for(uint i=0;i<joyGetNumDevs();i++)if(joyGetDevCapsW((UIntPtr)i,out var c,(uint)Marshal.SizeOf<Caps>())==0&&c.Mid==0x3537&&c.Pid==0x1041){var j=Read(i,out var r);if(r==0&&!IsEmpty(j))return i;}return null;}
    public static JoyInfo Read(uint id,out uint result){var j=new JoyInfo{Size=(uint)Marshal.SizeOf<JoyInfo>(),Flags=255};result=joyGetPosEx(id,ref j);return j;}
}
