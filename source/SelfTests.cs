using System.Runtime.InteropServices;
using System.Text.Json;
using MoveWindows.Core;
using MoveWindows.Hid;
using Nefarius.ViGEm.Client;

namespace Any2XInput;
internal static class SelfTests
{
    static readonly List<object> results=[];
    static int failures;
    static void Check(string name,Action test){try{test();results.Add(new{name,passed=true});}catch(Exception e){failures++;results.Add(new{name,passed=false,error=e.ToString()});}}
    static void Assert(bool condition,string message="Resultado inesperado"){if(!condition)throw new Exception(message);}
    static void Near(float value,float expected,float epsilon=.005f)=>Assert(Math.Abs(value-expected)<epsilon,$"{value} != {expected}");
    static int Finish(string path){File.WriteAllText(path,JsonSerializer.Serialize(new{passed=results.Count-failures,failed=failures,checks=results},SettingsStore.Json));return failures==0?0:1;}
    public static int Run(string path)
    {
        results.Clear();failures=0;
        Check("Language catalogs: identical complete key sets for ten languages",()=>{
            var root=Path.Combine(AppContext.BaseDirectory,"ui","locales");
            var baseline=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(root,"es.json")))!;
            string script=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"ui","locales.js")).Trim();
            var bundled=JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string>>>(script["window.AnyLocales=".Length..].TrimEnd(';'))!;
            Assert(Localization.Languages.Length==10);
            foreach(string code in Localization.Languages){var catalog=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(root,code+".json")))!;Assert(catalog.Keys.ToHashSet().SetEquals(baseline.Keys));Assert(catalog.Values.All(v=>!string.IsNullOrWhiteSpace(v)));Assert(Localization.Text(code,"Idioma")==catalog["Idioma"]);Assert(bundled[code].Count==catalog.Count&&catalog.All(pair=>bundled[code].GetValueOrDefault(pair.Key)==pair.Value));}
        });
        Check("Language validation and settings roundtrip preserve user data",()=>{
            Assert(Localization.Normalize("../../en")=="es");Assert(Localization.Normalize(null)=="es");
            foreach(string code in Localization.Languages){var original=new AppSettings{Language=code};original.Devices["test"]=new(){Nickname="Mandos",Led="#4D0070"};original.Profiles[0].Name="Ajustes";original.Profiles[0].MotionStick="Izquierdo";var copy=JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(original,SettingsStore.Json))!;Assert(copy.Language==code&&copy.Devices["test"].Nickname=="Mandos"&&copy.Devices["test"].Led=="#4D0070"&&copy.Profiles[0].Name=="Ajustes"&&copy.Profiles[0].MotionStick=="Izquierdo");}
        });
        Check("Input neutral al perder datos",()=>{var f=new InputFrame{Live=false,Standard=new(){Buttons=0xffff,RT=1,LX=1}};var p=Mapper.Apply(f,new());Assert(p.Buttons==0);Near(p.RT,0);Near(p.LX,0);});
        Check("Xbox: extremos firmados exactos",()=>{Assert(Mapper.Axis(-1)==short.MinValue);Assert(Mapper.Axis(1)==short.MaxValue);Assert(Mapper.Axis(0)==0);});
        Check("Zona muerta radial y reescalado",()=>{var(a,b)=Mapper.Stick(.04f,.04f,.08f,1);Near(a,0);Near(b,0);(a,b)=Mapper.Stick(.54f,0,.08f,1);Near(a,.5f);Near(b,0);});
        Check("Diagonal limitada a radio 1",()=>{var(a,b)=Mapper.Stick(1,1,.08f,1);Near(MathF.Sqrt(a*a+b*b),1);});
        Check("Botones físicos y entradas ausentes",()=>{var f=new InputFrame{Buttons=[false,true],Axes=[-.6f],Hats=[3]};Near(Mapper.Read("b1",f,"A"),1);Near(Mapper.Read("b8",f,"A"),0);Near(Mapper.Read("a9",f,"RT"),0);Near(Mapper.Read("h0:1",f,"Up"),1);Near(Mapper.Read("h0:2",f,"Right"),1);Near(Mapper.Read("h0:8",f,"Left"),0);});
        Check("Gatillo analógico y semiejes",()=>{var f=new InputFrame{Axes=[-1,0,1,-.6f]};Near(Mapper.Read("a0",f,"LT"),0);Near(Mapper.Read("a1",f,"LT"),.5f);Near(Mapper.Read("a2",f,"LT"),1);Near(Mapper.Read("-a3",f,"A"),.6f);Near(Mapper.Read("+a3",f,"A"),0);Near(Mapper.Read("a3~",f,"LX"),.6f);});
        Check("Remapeo canónico y desactivar botón",()=>{var f=new InputFrame{Standard=new(){Buttons=0x1000}};var p=new PadProfile{Bindings=new(){["A"]="none",["B"]="c:A"}};var r=Mapper.Apply(f,p);Assert(r.Buttons==0x2000);});
        Check("Etiquetas Nintendo",()=>{var p=Mapper.Apply(new(){Standard=new(){Buttons=0x5000}},new(){NintendoLabels=true});Assert(p.Buttons==0xa000);});
        Check("Inversión de ambos sticks",()=>{var p=Mapper.Apply(new(){Standard=new(){LY=.8f,RY=-.6f}},new(){DeadZone=0,InvertLY=true,InvertRY=true});Near(p.LY,-.8f);Near(p.RY,.6f);});
        Check("Entradas no válidas rechazadas",()=>{foreach(string s in new[]{"", "b-1","a-1","h0:3","c:Delete","evil","a999999999999999999999"})Assert(!Mapper.Valid(s),s);});
        Check("Esquema de asignaciones admitidas",()=>{foreach(string s in new[]{"auto","none","b255","a63","+a1","-a2","a1~","h0:8","c:RT","c:Guide"})Assert(Mapper.Valid(s),s);});
        Check("Cruceta opuesta neutralizada",()=>{Assert(Mapper.Apply(new(){Standard=new(){Buttons=15}},new()).Buttons==0);});
        Check("Combinación dual: botones, sticks y gatillos",()=>{var a=new PadState{Buttons=0x1000,LX=.8f,RT=.4f};var b=new PadState{Buttons=0x2000,RX=-1,RT=.9f};var r=PadState.Merge([a,b]);Assert(r.Buttons==0x3000);Near(r.LX,.8f);Near(r.RX,-1);Near(r.RT,.9f);});
        Check("Combinación dual: cruceta contradictoria",()=>{Assert(PadState.Merge([new(){Buttons=1},new(){Buttons=2}]).Buttons==0);});
        Check("Move ZCM1: botones y gatillo medio",()=>{var b=Report();b[2]=0x40;b[3]=1;b[4]=0x40;b[5]=100;b[6]=200;b[12]=3;Assert(PsMoveReportParser.TryParse(b,MoveModel.Zcm1,out var r));Assert(r.Buttons.HasFlag(MoveButtons.Cross));Assert(r.Buttons.HasFlag(MoveButtons.Ps));Assert(r.Buttons.HasFlag(MoveButtons.Move));Assert(r.Trigger==150);Assert(r.Battery.DisplayText=="60–79%");});
        Check("Move ZCM2: gatillo y sensor firmado",()=>{var b=Report();b[5]=77;b[6]=255;b[13]=0;b[14]=0x80;Assert(PsMoveReportParser.TryParse(b,MoveModel.Zcm2,out var r));Assert(r.Trigger==77);Near(r.Accelerometer.X,-32768);});
        Check("Move: informes incompletos y desconocidos",()=>{Assert(!PsMoveReportParser.TryParse(new byte[43],MoveModel.Zcm1,out _));var b=Report();b[0]=6;Assert(!PsMoveReportParser.TryParse(b,MoveModel.Zcm2,out _));Assert(!PsMoveReportParser.TryParse(Report(),MoveModel.Unknown,out _));});
        Check("Move: batería por rangos, carga y desconocida",()=>{Assert(BatteryInfo.FromPsMoveCode(1).DisplayText=="20–39%");Assert(BatteryInfo.FromPsMoveCode(0xee).Percent==null);Assert(BatteryInfo.FromPsMoveCode(0xef).DisplayText=="100%");Assert(BatteryInfo.FromPsMoveCode(0xa0).Percent==null);});
        Check("Move: centrado de inclinación",()=>{var f=new InputFrame{Accel=new(200,100,1000)};var p=new PadProfile{MotionStick="Derecho",DeadZone=0};var r=Mapper.Apply(f,p,Mapper.Tilt(f.Accel));Near(r.RX,0);Near(r.RY,0);});
        Check("Nova Android: huecos de botones y gatillos",()=>{var f=new InputFrame{Axes=[.5f,-.5f,.25f,-.25f],Buttons=new bool[15],Hats=[9]};foreach(int i in new[]{0,3,8,9,13})f.Buttons[i]=true;SdlSource.Nova(f);Assert((f.Standard.Buttons&0x5045)==0x5045);Near(f.Standard.LT,1);Near(f.Standard.RT,1);Near(f.Standard.LY,.5f);});
        Check("Nova SDL6: mover el izquierdo no mueve el derecho",()=>{var f=new InputFrame{Axes=[.7f,-.6f,-.6f,0,0,0]};SdlSource.Nova(f);Near(f.Standard.LX,.7f);Near(f.Standard.LY,.6f);Near(f.Standard.RX,0);Near(f.Standard.RY,0);});
        Check("Nova SDL6: mover el derecho no mueve el izquierdo",()=>{var f=new InputFrame{Axes=[0,0,0,-.8f,.4f,.4f]};SdlSource.Nova(f);Near(f.Standard.LX,0);Near(f.Standard.LY,0);Near(f.Standard.RX,-.8f);Near(f.Standard.RY,-.4f);});
        Check("Nova SDL6: muestra física capturada coincide con WinMM",()=>{var f=new InputFrame{Axes=[-.6484375f,-.625f,-.625f,-.640625f,-.734375f,-.734375f]};SdlSource.Nova(f);var p=Mapper.Apply(f,new(){DeadZone=0});Near(p.LX,(11520-32767)/32768f);Near(p.LY,-(12288-32767)/32768f);Near(p.RX,(11776-32767)/32768f);Near(p.RY,-(8704-32767)/32768f);});
        Check("Nova WinMM4 mantiene sus cuatro ejes originales",()=>{var f=new InputFrame{Axes=[.1f,.2f,.3f,.4f]};SdlSource.Nova(f);Near(f.Standard.LX,.1f);Near(f.Standard.LY,-.2f);Near(f.Standard.RX,.3f);Near(f.Standard.RY,-.4f);});
        Check("Telemetría separa entrada física y salida del perfil",()=>{using var source=new TelemetrySource(new(){Standard=new(){LX=.8f},Axes=[.8f,0,0,0]});source.Output=new(){RX=-.6f};var p=InputTelemetry.Capture(source,new(){Nickname="Mi mando"},7,false);Near(p.Input.LX,.8f);Near(p.Input.RX,0);Near(p.Output.LX,0);Near(p.Output.RX,-.6f);Assert(p.Raw==null&&p.Sequence==7&&p.Name=="Mi mando");});
        Check("Telemetría neutraliza fuentes sin datos vivos",()=>{using var source=new TelemetrySource(new(){Live=false,Standard=new(){LX=1,RT=1}});source.Output=new(){RY=1};var p=InputTelemetry.Capture(source,null,8,true);Near(p.Input.LX,0);Near(p.Output.RY,0);Assert(!p.Live&&p.Raw!=null);});
        Check("Clonar perfil conserva reglas y aísla cambios",()=>{var p=new PadProfile{Bindings=new(){["A"]="b1"},MotionStick="Izquierdo"};var c=p.Clone("Copia");c.Bindings["A"]="b2";Assert(c.Id!=p.Id);Assert(p.Bindings["A"]=="b1");Assert(c.MotionStick=="Izquierdo");});
        Check("Persistencia JSON: grupos y asignaciones",()=>{var s=new AppSettings();s.For("pad").Group=2;s.Profiles[0].Bindings["LT"]="a4";var r=JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s))!;Assert(r.For("pad").Group==2);Assert(r.Profile(r.For("pad")).Bindings["LT"]=="a4");});
        Check("LED por mando: color y brillo persistentes",()=>{var s=new AppSettings();s.For("one").Led="#FF76A4";s.For("one").LedBrightness=37;var r=JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s))!;Assert(r.For("one").Led=="#FF76A4"&&r.For("one").LedBrightness==37);Assert(r.For("two").Led==null&&r.For("two").LedBrightness==100);});
        Check("Nova: respuesta vacía no crea una conexión falsa",()=>{Assert(Winmm.IsEmpty(default));Assert(!Winmm.IsEmpty(new(){X=32767,Y=32767,Z=32767,R=32767,Pov=65535}));});
        Check("Nombre comercial de GameSir aunque SDL devuelva números",()=>{Assert(ControllerCatalog.Resolve(0x3537,0x1041,"0x3537/0x1041").Name=="GameSir Nova Lite");});
        Check("Mandos desconocidos no muestran identificadores como nombre",()=>{foreach(string raw in new[]{"0x9999/0xabcd","9999:abcd","VID_9999&PID_ABCD",""})Assert(ControllerCatalog.Resolve(0x9999,0xabcd,raw).Name=="Mando genérico");});
        Check("Nombres 8BitDo, Backbone, Stadia y Luna",()=>{Assert(ControllerCatalog.Resolve(0x2dc8,0x6003,"").Name=="8BitDo Pro 2");Assert(ControllerCatalog.Resolve(0x358a,0x0104,"").Name.Contains("Backbone"));Assert(ControllerCatalog.Resolve(0x18d1,0x9400,"").Name.Contains("Stadia"));Assert(ControllerCatalog.Resolve(0x1949,0x0419,"").Name.Contains("Luna"));});
        Check("Nombres de Switch 2 y DualSense Edge",()=>{Assert(ControllerCatalog.Resolve(0x057e,0x2069,"").Name=="Nintendo Switch 2 Pro");Assert(ControllerCatalog.Resolve(0x054c,0x0df2,"").Name=="Sony DualSense Edge");});
        Check("Tipos volante, HOTAS, arcade e instrumentos",()=>{Assert(ControllerCatalog.Resolve(0x9999,1,"",0,2).Kind=="Volante y pedales");Assert(ControllerCatalog.Resolve(0x9999,1,"",0,4).Kind=="Joystick / HOTAS");Assert(ControllerCatalog.Resolve(0x9999,1,"",0,3).Kind.Contains("Arcade"));Assert(ControllerCatalog.Resolve(0x9999,1,"",0,6).Kind=="Guitarra");});
        Check("Nombre útil del fabricante se conserva",()=>{Assert(ControllerCatalog.Resolve(0x9999,1,"  Mi mando USB  ").Name=="Mi mando USB");});
        Check("Nombre personalizado persistente e independiente",()=>{var s=new AppSettings();s.For("pad").Nickname="Mi mando de carreras";var r=JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s))!;Assert(r.For("pad").Nickname=="Mi mando de carreras");Assert(r.For("other").Nickname==null);});
        Check("Perfiles base de volante, HOTAS y arcade disponibles",()=>{var s=new AppSettings();Assert(new[]{"wheel","hotas","arcade"}.All(id=>s.Profiles.Any(p=>p.Id==id)));});
        Check("Cerrar con mandos mantiene el motor en segundo plano",()=>{Assert(ClosePolicy.KeepRunning(false,CloseReason.UserClosing,true,false));Assert(ClosePolicy.KeepRunning(false,CloseReason.UserClosing,true,true));});
        Check("Cerrar sin mandos depende de la preferencia de bandeja",()=>{Assert(!ClosePolicy.KeepRunning(false,CloseReason.UserClosing,false,false));Assert(ClosePolicy.KeepRunning(false,CloseReason.UserClosing,false,true));});
        Check("Salir explícito y apagado de Windows terminan la aplicación",()=>{Assert(!ClosePolicy.KeepRunning(true,CloseReason.UserClosing,true,true));Assert(!ClosePolicy.KeepRunning(false,CloseReason.WindowsShutDown,true,true));Assert(!ClosePolicy.KeepRunning(false,CloseReason.ApplicationExitCall,true,true));});
        return Finish(path);
    }
    static byte[] Report(){var b=new byte[64];b[0]=1;foreach(int i in new[]{13,15,17,19,21,23,25,27,29,31,33,35})b[i+1]=0x80;return b;}
    sealed class TelemetrySource : InputSource
    {
        public TelemetrySource(InputFrame f){Key="test";Name="Telemetry test";Frame=f;}
        public override bool Read()=>true;public override void Rumble(byte a,byte b){}public override void Led(Color c){}public override void Dispose(){}
    }
    [StructLayout(LayoutKind.Sequential)] struct XState{public uint Packet;public ushort Buttons;public byte LT,RT;public short LX,LY,RX,RY;}
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index,out XState state);
    public static int Integration(string path)
    {
        results.Clear();failures=0;uint id=0;nint handle=0,name=0;XboxOutput? output=null;ViGEmClient? client=null;SdlSource? source=null;bool ready=false;
        try
        {
            Check("SDL3 nativo carga y enumera",()=>{Sdl.Init();ready=true;var p=Sdl.SDL_GetJoysticks(out _);if(p!=0)Sdl.SDL_free(p);});
            if(!ready)return Finish(path);
            Check("ABI x64 SDL VirtualJoystickDesc",()=>Assert(Marshal.SizeOf<Sdl.VirtualDesc>()==136));
            Check("Joystick SDL virtual con ejes, botones y cruceta",()=>
            {
                name=Marshal.StringToCoTaskMemUTF8("GXI Integration Test");var desc=new Sdl.VirtualDesc{Version=(uint)Marshal.SizeOf<Sdl.VirtualDesc>(),Type=1,Vendor=0xf00d,Product=0x1234,Axes=6,Buttons=15,Hats=1,ButtonMask=0x7fff,AxisMask=0x3f,Name=name};
                id=Sdl.SDL_AttachVirtualJoystick(ref desc);Assert(id!=0,Sdl.Text(Sdl.SDL_GetError()));handle=Sdl.SDL_OpenJoystick(id);Assert(handle!=0);source=new SdlSource(id);
            });
            if(source==null)return Finish(path);
            Check("SDL → fuente → perfil: entrada real del backend",()=>
            {
                Sdl.SDL_SetJoystickVirtualAxis(handle,0,16384);Sdl.SDL_SetJoystickVirtualAxis(handle,1,-24576);Sdl.SDL_SetJoystickVirtualAxis(handle,4,short.MinValue);Sdl.SDL_SetJoystickVirtualAxis(handle,5,short.MaxValue);Sdl.SDL_SetJoystickVirtualButton(handle,0,true);Sdl.SDL_SetJoystickVirtualHat(handle,0,3);Sdl.SDL_UpdateJoysticks();
                Assert(source.Read());var p=Mapper.Apply(source.Frame,new(){DeadZone=0});Assert((p.Buttons&0x1000)!=0);Near(p.LX,.5f);Near(p.LY,.75f);Near(p.RT,1);
            });
            Check("ViGEmBus crea un Xbox 360 visible por XInput",()=>{client=new ViGEmClient();output=new XboxOutput(client);for(int i=0;i<100&&output.Slot<0;i++)Thread.Sleep(20);Assert(output.Slot>=0&&output.Slot<4);});
            if(output!=null)
            {
                Check("SDL → perfil → ViGEm → XInput: botones, ejes y gatillo",()=>
                {
                    var p=Mapper.Apply(source.Frame,new(){DeadZone=0,Bindings=new(){["B"]="c:A",["A"]="none"}});output.Submit(p);XState state=default;uint err=1;
                    for(int i=0;i<40;i++){Thread.Sleep(15);err=XInputGetState((uint)output.Slot,out state);if(err==0&&(state.Buttons&0x2000)!=0)break;}
                    Assert(err==0);Assert((state.Buttons&0x2000)!=0);Assert((state.Buttons&0x1000)==0);Assert(Math.Abs(state.LX-16384)<100);Assert(Math.Abs(state.LY-24576)<100);Assert(state.RT==255);
                });
                Check("Nova SDL6 → XInput: izquierdo independiente",()=>{var f=new InputFrame{Axes=[.7f,-.6f,-.6f,0,0,0]};SdlSource.Nova(f);output.Submit(Mapper.Apply(f,new(){DeadZone=0}));Thread.Sleep(45);Assert(XInputGetState((uint)output.Slot,out var s)==0);Assert(s.LX>20000&&s.LY>18000&&s.RX==0&&s.RY==0);});
                Check("Nova SDL6 → XInput: derecho independiente",()=>{var f=new InputFrame{Axes=[0,0,0,-.8f,.4f,.4f]};SdlSource.Nova(f);output.Submit(Mapper.Apply(f,new(){DeadZone=0}));Thread.Sleep(45);Assert(XInputGetState((uint)output.Slot,out var s)==0);Assert(s.LX==0&&s.LY==0&&s.RX<-25000&&s.RY<-12000);});
                Check("Neutralizar libera todos los controles Xbox",()=>{output.Submit(new());Thread.Sleep(40);Assert(XInputGetState((uint)output.Slot,out var s)==0);Assert(s.Buttons==0&&s.LX==0&&s.LY==0&&s.RT==0);});
                Check("Desconexión elimina la salida XInput",()=>{int slot=output.Slot;output.Dispose();output=null;Thread.Sleep(60);Assert(XInputGetState((uint)slot,out _)==1167);});
            }
            Check("SDL desconexión detectada por la fuente",()=>{Sdl.SDL_DetachVirtualJoystick(id);id=0;Sdl.SDL_UpdateJoysticks();Assert(!source.Read());});
        }
        catch(Exception e){failures++;results.Add(new{name="Integration harness",passed=false,error=e.ToString()});}
        finally{output?.Dispose();client?.Dispose();source?.Dispose();if(handle!=0)Sdl.SDL_CloseJoystick(handle);if(id!=0)Sdl.SDL_DetachVirtualJoystick(id);if(name!=0)Marshal.FreeCoTaskMem(name);if(ready)Sdl.SDL_Quit();}
        EngineLifecycle();
        return Finish(path);
    }
    static void EngineLifecycle()
    {
        var ids=new uint[2];var handles=new nint[2];var names=new nint[2];
        using var engine=new BridgeEngine(new(),true,true);
        void Pump(int n=12){for(int i=0;i<n;i++){engine.Tick();Thread.Sleep(20);}}
        try
        {
            Check("Motor: detección de dos fuentes, sin tomar mandos físicos",()=>
            {
                for(int i=0;i<2;i++)
                {
                    names[i]=Marshal.StringToCoTaskMemUTF8("GXI Engine Test "+i);var desc=new Sdl.VirtualDesc{Version=136,Type=1,Vendor=0xf00d,Product=(ushort)(0x1234+i),Axes=6,Buttons=15,Hats=1,ButtonMask=0x7fff,AxisMask=0x3f,Name=names[i]};
                    ids[i]=Sdl.SDL_AttachVirtualJoystick(ref desc);Assert(ids[i]!=0);handles[i]=Sdl.SDL_OpenJoystick(ids[i]);Sdl.SDL_SetJoystickVirtualButton(handles[i],i,true);Sdl.SDL_SetJoystickVirtualAxis(handles[i],4,short.MinValue);Sdl.SDL_SetJoystickVirtualAxis(handles[i],5,short.MinValue);
                }
                engine.Rescan();Pump();Assert(engine.Devices.Count==2,string.Join("\n",engine.Log));Assert(engine.Outputs==2);
            });
            if(engine.Devices.Count!=2)return;
            Check("Motor: dos fuentes combinadas en una salida Xbox",()=>
            {
                foreach(var d in engine.Devices)engine.Settings.For(d.Key).Group=1;Pump();Assert(engine.Outputs==1);
                var slot=int.Parse(engine.Devices[0].OutputName[5..])-1;Assert(XInputGetState((uint)slot,out var s)==0);Assert((s.Buttons&0x3000)==0x3000);
            });
            Check("Motor: pausar desconecta salidas y conserva detección",()=>{engine.Paused=true;Pump(3);Assert(engine.Outputs==0);Assert(engine.Devices.Count==2);Assert(engine.Devices.All(d=>d.Status=="Pausado"));});
            Check("Motor: reanudar recrea una sola salida",()=>{engine.Paused=false;Pump();Assert(engine.Outputs==1);Assert(engine.Devices.All(d=>d.Status=="Traduciendo"));});
            Check("Motor: desconectar un miembro libera sus botones",()=>
            {
                Sdl.SDL_DetachVirtualJoystick(ids[0]);ids[0]=0;Pump();Assert(engine.Devices.Count==1&&engine.Outputs==1);
                int slot=int.Parse(engine.Devices[0].OutputName[5..])-1;Assert(XInputGetState((uint)slot,out var s)==0);Assert((s.Buttons&0x1000)==0);Assert((s.Buttons&0x2000)!=0);
            });
            Check("Motor: desconexión total elimina la salida y las fuentes",()=>{Sdl.SDL_DetachVirtualJoystick(ids[1]);ids[1]=0;Pump();Assert(engine.Devices.Count==0&&engine.Outputs==0);});
            Check("Motor: salida ViGEm excluida, sin realimentación",()=>{engine.Rescan();Pump();Assert(engine.Devices.All(d=>!(d.Vid==0x045e&&d.Pid==0x028e)));Assert(engine.Outputs==0);});
            Check("Motor: seis fuentes simultáneas sin límite de cuatro entradas",()=>
            {
                var extraIds=new List<uint>();var extraHandles=new List<nint>();var extraNames=new List<nint>();
                try
                {
                    for(int i=0;i<6;i++){nint n=Marshal.StringToCoTaskMemUTF8("GXI Unlimited "+i);extraNames.Add(n);var desc=new Sdl.VirtualDesc{Version=136,Type=1,Vendor=0xf00d,Product=(ushort)(0x2000+i),Axes=6,Buttons=15,Hats=1,ButtonMask=0x7fff,AxisMask=0x3f,Name=n};uint extra=Sdl.SDL_AttachVirtualJoystick(ref desc);Assert(extra!=0);extraIds.Add(extra);nint h=Sdl.SDL_OpenJoystick(extra);extraHandles.Add(h);Sdl.SDL_SetJoystickVirtualButton(h,i,true);}
                    // Enumerate while paused so all six inputs can be assigned to one output before starting it.
                    engine.Paused=true;engine.Rescan();Pump(4);Assert(engine.Devices.Count==6);foreach(var d in engine.Devices)engine.Settings.For(d.Key).Group=12;engine.Paused=false;Pump();Assert(engine.Outputs==1);Assert(engine.Devices.Count==6);Assert(engine.Devices.All(d=>d.Frame.Live));
                }
                finally{foreach(uint extra in extraIds)Sdl.SDL_DetachVirtualJoystick(extra);foreach(nint h in extraHandles)Sdl.SDL_CloseJoystick(h);foreach(nint n in extraNames)Marshal.FreeCoTaskMem(n);Pump(3);}
            });
        }
        finally{for(int i=0;i<2;i++){if(handles[i]!=0)Sdl.SDL_CloseJoystick(handles[i]);if(ids[i]!=0)Sdl.SDL_DetachVirtualJoystick(ids[i]);if(names[i]!=0)Marshal.FreeCoTaskMem(names[i]);}}
    }
}
