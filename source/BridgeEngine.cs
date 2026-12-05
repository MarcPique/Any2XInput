using System.Diagnostics;
using System.Text.Json;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using MoveWindows.Core;
using MoveWindows.Hid;

namespace Any2XInput;

internal sealed class XboxOutput : IDisposable
{
    readonly IXbox360Controller pad;
    int rumble;
    public int Rumble => Volatile.Read(ref rumble);
    public int Slot { get {try{int slot=pad.UserIndex;return slot is >=0 and <4?slot:-1;}catch{return -1;}} }
    public XboxOutput(ViGEmClient client)
    {
        pad=client.CreateXbox360Controller();pad.AutoSubmitReport=false;
        pad.FeedbackReceived+=(_,e)=>Volatile.Write(ref rumble,e.LargeMotor|(e.SmallMotor<<8));
        try{pad.Connect();Submit(new());}catch{(pad as IDisposable)?.Dispose();throw;}
    }
    public void Submit(PadState p)
    {
        pad.SetButtonsFull(p.Buttons);pad.LeftThumbX=Mapper.Axis(p.LX);pad.LeftThumbY=Mapper.Axis(p.LY);pad.RightThumbX=Mapper.Axis(p.RX);pad.RightThumbY=Mapper.Axis(p.RY);
        pad.LeftTrigger=(byte)Math.Clamp((int)MathF.Round(p.LT*255),0,255);pad.RightTrigger=(byte)Math.Clamp((int)MathF.Round(p.RT*255),0,255);pad.SubmitReport();
    }
    public void Dispose(){try{Submit(new());}catch{}try{pad.Disconnect();}catch{}(pad as IDisposable)?.Dispose();}
}

internal sealed class BridgeEngine : IDisposable
{
    public AppSettings Settings { get; }
    public List<InputSource> Devices { get; }=[];
    public List<string> Log { get; }=[];
    public string BackendStatus { get; private set; }="Comprobando ViGEmBus…";
    public string SdlStatus { get; private set; }="SDL3 3.4.22";
    public bool Paused { get; set; }
    public int Outputs => outputs.Count;
    public long Frames { get; private set; }
    public double TickMs { get; private set; }
    readonly Dictionary<string,XboxOutput> outputs=new();
    readonly Dictionary<string,InputSource[]> outputSources=new();
    readonly Dictionary<string,string> ledColors=new();
    readonly Dictionary<string,DateTime> retry=new();
    readonly Dictionary<string,(int value,DateTime time)> feedback=new();
    readonly WindowsHidMoveDiscovery moves=new();
    readonly bool allowOutput,testDevicesOnly;
    ViGEmClient? client;
    Task<IReadOnlyList<IMoveDevice>>? discovery;
    DateTime scanAt=DateTime.MinValue,saveAt=DateTime.MinValue,backendRetry=DateTime.MinValue;
    bool sdlReady,disposed;
    public BridgeEngine(AppSettings settings,bool allowOutput=true,bool testDevicesOnly=false)
    {
        Settings=settings;this.allowOutput=allowOutput;this.testDevicesOnly=testDevicesOnly;
        try{Sdl.Init();sdlReady=true;AddLog("SDL3: HIDAPI PlayStation, Nintendo y genéricos inicializado.");}catch(Exception e){SdlStatus=e.Message;AddLog(e.Message);}
        TryBackend();if(SettingsStore.LoadWarning!=null)AddLog(SettingsStore.LoadWarning);
    }
    void TryBackend()
    {
        if(client!=null||DateTime.UtcNow<backendRetry)return;
        backendRetry=DateTime.UtcNow.AddSeconds(5);
        try{client=new ViGEmClient();BackendStatus="ViGEmBus disponible";AddLog(BackendStatus);}catch(Exception e){BackendStatus="Falta ViGEmBus o no está accesible";AddLog(BackendStatus+": "+e.Message);}
    }
    public void AddLog(string text){Log.Add($"{DateTime.Now:HH:mm:ss}  {text}");if(Log.Count>300)Log.RemoveRange(0,Log.Count-300);}
    public void Rescan()=>scanAt=DateTime.MinValue;
    public void Reapply(){ledColors.Clear();feedback.Clear();}
    public void Tick()
    {
        if(disposed)return;var sw=Stopwatch.StartNew();
        try
        {
            if(sdlReady){Sdl.SDL_PumpEvents();Sdl.SDL_UpdateJoysticks();Sdl.SDL_FlushEvents(0,0xffff);}
            if(DateTime.UtcNow>=scanAt){Scan();scanAt=DateTime.UtcNow.AddMilliseconds(750);}
            ConsumeMoves();
            foreach(var d in Devices.ToArray())
            {
                try{if(!d.Read()){Remove(d);continue;}}
                catch(Exception e){AddLog(d.Name+": "+e.Message);Remove(d);continue;}
                var c=Settings.For(d.Key);var p=Settings.Profile(c);
                bool native=d.NativeXInput&&!Settings.TranslateNativeXInput;
                d.Output=Mapper.Apply(d.Frame,p,d.TiltCenter);
                d.Status=!d.Frame.Live?"Sin datos recientes":!c.Enabled?"Desactivado":Paused?"Pausado":native?"XInput nativo":!allowOutput?"Solo diagnóstico":client==null?"Sin driver Xbox":"Listo";
                d.OutputName="—";
                string led=(c.Led??p.Led)+":"+c.LedBrightness;
                if(d.Frame.Live&&ledColors.GetValueOrDefault(d.Key)!=led)
                {
                    try{var color=ColorTranslator.FromHtml(c.Led??p.Led);float brightness=Math.Clamp(c.LedBrightness,0,100)/100f;d.Led(Color.FromArgb((int)(color.R*brightness),(int)(color.G*brightness),(int)(color.B*brightness)));ledColors[d.Key]=led;}catch(Exception e){AddLog("LED: "+e.Message);}
                }
            }
            if(client==null)TryBackend();
            var groups=Devices.Where(d=>d.Frame.Live&&Settings.For(d.Key).Enabled&&(!d.NativeXInput||Settings.TranslateNativeXInput))
                .GroupBy(d=>Settings.For(d.Key).Group>0?"group:"+Settings.For(d.Key).Group:d.Key).ToDictionary(g=>g.Key,g=>g.ToArray());
            if(Paused||!allowOutput||client==null)groups.Clear();
            foreach(var key in outputs.Keys.Except(groups.Keys).ToArray()){foreach(var d in outputSources.GetValueOrDefault(key,[]))d.Rumble(0,0);outputs[key].Dispose();outputs.Remove(key);outputSources.Remove(key);feedback.Remove(key);AddLog("Salida Xbox desconectada.");}
            foreach(var (key,devices) in groups)
            {
                if(!outputs.TryGetValue(key,out var output))
                {
                    if(retry.GetValueOrDefault(key)>DateTime.UtcNow)continue;
                    try{output=new XboxOutput(client!);outputs[key]=output;AddLog("Xbox virtual conectado: "+string.Join(" + ",devices.Select(d=>d.Name)));}
                    catch(Exception e){retry[key]=DateTime.UtcNow.AddSeconds(5);foreach(var d in devices)d.Status="No se pudo crear Xbox";AddLog(e.Message);continue;}
                }
                try
                {
                    outputSources[key]=devices;
                    output.Submit(PadState.Merge(devices.Select(d=>d.Output)));
                    int r=output.Rumble;var previous=feedback.GetValueOrDefault(key);
                    bool sendRumble=r!=previous.value||(r!=0&&(DateTime.UtcNow-previous.time).TotalMilliseconds>450);
                    foreach(var d in devices)
                    {
                        d.Status=output.Slot>=0?"Traduciendo":"Xbox virtual · sin plaza XInput";d.OutputName=output.Slot>=0?"Xbox "+(output.Slot+1):"Xbox virtual";
                        if(sendRumble)d.Rumble(Settings.Profile(Settings.For(d.Key)).Rumble?(byte)r:(byte)0,Settings.Profile(Settings.For(d.Key)).Rumble?(byte)(r>>8):(byte)0);
                    }
                    if(sendRumble)feedback[key]=(r,DateTime.UtcNow);
                }
                catch(Exception e){foreach(var d in devices){d.Status="Error de salida Xbox";d.Rumble(0,0);}AddLog("Salida: "+e.Message);output.Dispose();outputs.Remove(key);outputSources.Remove(key);retry[key]=DateTime.UtcNow.AddSeconds(5);}
            }
            Frames++;if(!testDevicesOnly&&DateTime.UtcNow>=saveAt){SaveStatus();saveAt=DateTime.UtcNow.AddSeconds(1);}
        }
        catch(Exception e){AddLog("Motor: "+e.Message);}
        TickMs=sw.Elapsed.TotalMilliseconds;
    }
    void Scan()
    {
        if(sdlReady)
        {
            nint list=Sdl.SDL_GetJoysticks(out int count);
            try
            {
                for(int i=0;i<count;i++)
                {
                    uint id=unchecked((uint)System.Runtime.InteropServices.Marshal.ReadInt32(list,i*4));
                    ushort vid=Sdl.SDL_GetJoystickVendorForID(id),pid=Sdl.SDL_GetJoystickProductForID(id);
                    if(testDevicesOnly && vid!=0xf00d)continue;
                    if((vid==0x045e&&pid==0x028e)||(vid==0x054c&&pid is 0x03d5 or 0x0c5e))continue;
                    if(Devices.OfType<SdlSource>().Any(d=>d.Id==id))continue;
                    try
                    {
                        var d=new SdlSource(id);
                        if(Devices.Any(x=>x.Key==d.Key)){d.Dispose();continue;}
                        if(vid==0x3537&&pid==0x1041)foreach(var legacy in Devices.OfType<NovaWinmmSource>().ToArray())Remove(legacy);
                        if(!Settings.Devices.ContainsKey(d.Key))foreach(string legacy in d.LegacyKeys)if(Settings.Devices.TryGetValue(legacy,out var config)){Settings.Devices[d.Key]=config;break;}
                        Devices.Add(d);AddLog("Detectado: "+d.Name+" · "+d.Family);
                    }
                    catch(Exception e){AddLog("No se pudo abrir mando: "+e.Message);}
                }
            }
            finally{if(list!=0)Sdl.SDL_free(list);}
        }
        if(!testDevicesOnly&&!Devices.Any(d=>d.Vid==0x3537&&d.Pid==0x1041)&&Winmm.FindNova() is uint nova){Devices.Add(new NovaWinmmSource(nova));AddLog("Nova Lite: respaldo WinMM activo.");}
        if(!testDevicesOnly&&discovery==null)discovery=Task.Run(()=>moves.FindAllAsync());
    }
    void ConsumeMoves()
    {
        if(discovery is not {IsCompleted:true})return;
        try
        {
            foreach(var d in discovery.GetAwaiter().GetResult())
            {
                if(Devices.Any(x=>x.Key=="move:"+d.Info.StableId)){_=d.DisposeAsync();continue;}
                Devices.Add(new MoveSource(d));AddLog("Detectado: "+d.Info.DisplayName+" · "+d.Info.Connection);
            }
        }
        catch(Exception e){AddLog("Detección Move: "+e.Message);}
        discovery=null;
    }
    void Remove(InputSource d)
    {
        Devices.Remove(d);ledColors.Remove(d.Key);d.Rumble(0,0);d.Dispose();AddLog("Desconectado: "+d.Name);
    }
    void SaveStatus()
    {
        try
        {
            Directory.CreateDirectory(SettingsStore.Root);var path=Path.Combine(SettingsStore.Root,"status.json");
            File.WriteAllText(path+".tmp",JsonSerializer.Serialize(new{updatedUtc=DateTime.UtcNow,pid=Environment.ProcessId,Paused,BackendStatus,Frames,outputs=Outputs,devices=Devices.Select(d=>new{d.Name,d.Family,d.Transport,d.Battery,d.Status,d.OutputName,live=d.Frame.Live,output=d.Output})},SettingsStore.Json));File.Move(path+".tmp",path,true);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) {AddLog("No se pudo escribir estado: "+e.Message);}
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        foreach(var o in outputs.Values)o.Dispose();outputs.Clear();
        foreach(var d in Devices.ToArray())Remove(d);
        if(discovery!=null)_=discovery.ContinueWith(async task=>{if(task.IsCompletedSuccessfully)foreach(var d in task.Result)await d.DisposeAsync();},TaskScheduler.Default);
        client?.Dispose();if(sdlReady)Sdl.SDL_Quit();
    }
}
