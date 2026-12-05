using System.Text.Json;

namespace Any2XInput;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if(args.Contains("--trace-gamesir"))
        {
            using var traceEngine=new BridgeEngine(SettingsStore.Load(),false);
            var watch=System.Diagnostics.Stopwatch.StartNew();var samples=new List<object>();
            while(watch.Elapsed.TotalSeconds<35)
            {
                traceEngine.Tick();var source=traceEngine.Devices.FirstOrDefault(d=>d.Vid==0x3537&&d.Pid==0x1041);var joy=Winmm.FindNova();Winmm.JoyInfo j=default;uint error=0;if(joy.HasValue)j=Winmm.Read(joy.Value,out error);
                if(source!=null)samples.Add(new{ms=watch.Elapsed.TotalMilliseconds,source.Mapping,raw=source.Frame.Axes,standard=source.Frame.Standard,winmm=new{joy,error,j.X,j.Y,j.Z,j.R,j.U,j.V,j.Buttons,j.Pov}});
                Thread.Sleep(8);
            }
            File.WriteAllText(args.Last(),JsonSerializer.Serialize(samples,SettingsStore.Json));return;
        }
        if (args.Contains("--self-test")) { Environment.ExitCode = SelfTests.Run(args.Last()); return; }
        if (args.Contains("--integration-test")) { Environment.ExitCode = SelfTests.Integration(args.Last()); return; }
        if (args.Contains("--ui-test")) { using var uiShow=new EventWaitHandle(false,EventResetMode.AutoReset);Application.Run(new HubWindow(uiShow,args.Last()));return; }
        if (args.Contains("--diagnose"))
        {
            using var e = new BridgeEngine(SettingsStore.Load(), false);
            for (int i = 0; i < 30; i++) { e.Tick(); Thread.Sleep(30); }
            var nova=Winmm.FindNova();Winmm.JoyInfo novaInfo=default;uint novaError=0;if(nova.HasValue)novaInfo=Winmm.Read(nova.Value,out novaError);
            File.WriteAllText(args.Last(), JsonSerializer.Serialize(new { e.BackendStatus, e.Log, winmm=new{nova,novaError,novaInfo.X,novaInfo.Y,novaInfo.Z,novaInfo.R,novaInfo.U,novaInfo.V,novaInfo.Buttons,novaInfo.Pov},devices = e.Devices.Select(x => new { x.Key, x.Name, x.Family, x.Transport, x.Battery, x.Status,x.Mapping,raw=x.Frame.Axes,standard=x.Frame.Standard,output=x.Output }) }, SettingsStore.Json));
            return;
        }
        using var mutex = new Mutex(true, @"Local\GameSirNovaLiteXInput", out bool first);
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Any2XInput.Show");
        if (!first) { show.Set(); return; }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(e.Exception.Message, "Any2XInput · Error");
        Application.Run(new HubWindow(show));
    }
}
