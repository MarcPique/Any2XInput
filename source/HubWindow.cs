using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace Any2XInput;

internal sealed class HubWindow : Form
{
    readonly AppSettings settings=SettingsStore.Load();
    readonly BridgeEngine engine;
    readonly WebView2 web=new(){Dock=DockStyle.Fill,DefaultBackgroundColor=Color.FromArgb(24,13,32)};
    readonly System.Windows.Forms.Timer timer=new(){Interval=8};
    readonly NotifyIcon tray;
    readonly ToolStripMenuItem trayState=new("Any2XInput"){Enabled=false};
    readonly ToolStripMenuItem trayOpen=new(),trayPause=new(),trayExit=new();
    readonly EventWaitHandle show;
    static readonly JsonSerializerOptions Json=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,Converters={new JsonStringEnumConverter()}};
    DateTime publishAt=DateTime.MinValue;
    string currentPage="controllers",inputKey="";
    bool inputRaw,inputInFlight,inputBlankSent;
    long inputSequence;
    DateTime inputSentAt;
    readonly Dictionary<InputSource,DateTime> rumbleStop=new();
    bool ready,exiting;
    readonly string? uiTestDir;
    string? learnKey,learnTarget;
    InputFrame? learnBaseline;
    DateTime learnUntil;
    public HubWindow(EventWaitHandle show,string? uiTestDir=null)
    {
        this.uiTestDir=uiTestDir;if(uiTestDir!=null)settings=new();
        this.show=show;Text="Any2XInput";AutoScaleMode=AutoScaleMode.None;
        Icon=new Icon(Path.Combine(AppContext.BaseDirectory,"ui","assets","any2xinput.ico"));
        float scale=DeviceDpi/96f;Size=new((int)(1320*scale),(int)(880*scale));MinimumSize=new((int)(900*scale),(int)(650*scale));StartPosition=FormStartPosition.CenterScreen;BackColor=web.DefaultBackgroundColor;
        engine=new(settings,uiTestDir==null);Controls.Add(web);
        var menu=new ContextMenuStrip();menu.Items.Add(trayState);menu.Items.Add(new ToolStripSeparator());menu.Items.Add(trayOpen);menu.Items.Add(trayPause);menu.Items.Add(new ToolStripSeparator());menu.Items.Add(trayExit);
        trayOpen.Click+=(_,_)=>ShowWindow();trayPause.Click+=(_,_)=>engine.Paused=!engine.Paused;trayExit.Click+=(_,_)=>{exiting=true;Close();};
        tray=new(){Icon=Icon,Visible=true,Text="Any2XInput",ContextMenuStrip=menu};tray.DoubleClick+=(_,_)=>ShowWindow();UpdateTray();
        tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)ShowWindow();};
        Shown+=async(_,_)=>{if(Environment.GetCommandLineArgs().Contains("--tray"))Hide();await Initialize();};
        timer.Tick+=(_,_)=>
        {
            if(show.WaitOne(0))ShowWindow();engine.Tick();CaptureBinding();
            foreach(var d in rumbleStop.Keys.ToArray())if(DateTime.UtcNow>=rumbleStop[d]){if(engine.Devices.Contains(d))d.Rumble(0,0);rumbleStop.Remove(d);}
            if(ready&&DateTime.UtcNow>=publishAt){Publish();publishAt=DateTime.UtcNow.AddMilliseconds(250);}
            if(ready)PublishInput();
        };
        FormClosing+=(_,e)=>
        {
            if(ClosePolicy.KeepRunning(exiting,e.CloseReason,engine.Devices.Any(d=>d.Frame.Live),settings.KeepTrayWithoutControllers)){e.Cancel=true;Hide();return;}
            timer.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();engine.Dispose();web.Dispose();
        };
    }
    async Task Initialize()
    {
        try
        {
            var env=await CoreWebView2Environment.CreateAsync(null,uiTestDir==null?Path.Combine(SettingsStore.Root,"WebView"):Path.Combine(uiTestDir,"WebView-test"));await web.EnsureCoreWebView2Async(env);
            web.CoreWebView2.SetVirtualHostNameToFolderMapping("gxi.local",Path.Combine(AppContext.BaseDirectory,"ui"),CoreWebView2HostResourceAccessKind.DenyCors);
            web.CoreWebView2.Settings.AreDefaultContextMenusEnabled=false;web.CoreWebView2.Settings.AreDevToolsEnabled=false;web.CoreWebView2.Settings.IsStatusBarEnabled=false;web.CoreWebView2.Settings.IsZoomControlEnabled=false;
            web.CoreWebView2.NavigationStarting+=(_,e)=>{if(!e.Uri.StartsWith("https://gxi.local/",StringComparison.Ordinal))e.Cancel=true;};
            web.CoreWebView2.NewWindowRequested+=(_,e)=>e.Handled=true;
            web.CoreWebView2.WebMessageReceived+=OnMessage;
            web.CoreWebView2.NavigationCompleted+=async(_,e)=>{ready=e.IsSuccess;if(!ready)engine.AddLog("Interfaz: "+e.WebErrorStatus);else if(uiTestDir!=null)await RunUiTests(uiTestDir);};
            web.CoreWebView2.Navigate("https://gxi.local/index.html");timer.Start();
        }
        catch(Exception e){MessageBox.Show(this,"No se pudo abrir la interfaz. Requiere Microsoft Edge WebView2 Runtime.\n"+e.Message,"Any2XInput");exiting=true;Close();}
    }
    void Publish()
    {
        UpdateTray();
        bool startup;using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))startup=k?.GetValue("Any2XInput")!=null;
        var payload=new{type="state",paused=engine.Paused,backend=engine.BackendStatus,outputs=engine.Outputs,profiles=settings.Profiles,settings=new{closeToTray=settings.KeepTrayWithoutControllers,settings.TranslateNativeXInput,startup,settings.Language},log=engine.Log,
            devices=engine.Devices.Select(d=>new{d.Key,name=settings.For(d.Key).Nickname??d.Name,d.Family,d.Kind,d.Transport,d.Battery,d.Status,d.OutputName,d.HasLed,d.HasRumble,vid=d.Vid.ToString("X4"),pid=d.Pid.ToString("X4"),live=d.Frame.Live,config=settings.For(d.Key),output=d.Output,raw=new{d.Frame.Axes,d.Frame.Buttons,d.Frame.Hats,accel=new[]{d.Frame.Accel.X,d.Frame.Accel.Y,d.Frame.Accel.Z},gyro=new[]{d.Frame.Gyro.X,d.Frame.Gyro.Y,d.Frame.Gyro.Z}}})};
        web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload,Json));
    }
    void UpdateTray()
    {
        string T(string value)=>Localization.Text(settings.Language,value);
        trayOpen.Text=T("Abrir Any2XInput");trayPause.Text=T("Pausar / reanudar");trayExit.Text=T("Salir");
        int connected=engine.Devices.Count(d=>d.Frame.Live);
        trayState.Text=$"{connected} {T("mandos con datos")} · {engine.Outputs} {T("salidas virtuales")}";
        string tooltip=$"Any2XInput · {connected} · {T(engine.Paused?"Pausado":"Activo")}";
        tray.Text=tooltip.Length>63?tooltip[..63]:tooltip;
    }
    void PublishInput()
    {
        if(!ready||!Visible||WindowState==FormWindowState.Minimized||currentPage!="input")return;
        if(inputInFlight&&(DateTime.UtcNow-inputSentAt).TotalMilliseconds<250)return;
        var d=engine.Devices.FirstOrDefault(x=>x.Key==inputKey);
        if(d==null&&inputBlankSent)return;
        var packet=InputTelemetry.Capture(d,d==null?null:settings.For(d.Key),++inputSequence,inputRaw);
        if(d==null)packet=packet with {Key=inputKey};
        inputBlankSent=d==null;
        inputInFlight=true;inputSentAt=DateTime.UtcNow;
        web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(packet,Json));
    }
    void Reply(string text,string type="notice")=>web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new{type,text},Json));
    void Save(){SettingsStore.Save(settings);engine.Reapply();}
    void OnMessage(object? sender,CoreWebView2WebMessageReceivedEventArgs e)
    {
        if(e.Source!="https://gxi.local/index.html")return;
        try
        {
            using var doc=JsonDocument.Parse(e.WebMessageAsJson);var m=doc.RootElement;string action=m.GetProperty("action").GetString()??"";
            string Get(string k)=>m.TryGetProperty(k,out var p)?p.GetString()??"":"";
            var d=engine.Devices.FirstOrDefault(x=>x.Key==Get("key"));
            switch(action)
            {
                case "view":currentPage=Get("page");inputKey=Get("key");inputRaw=m.TryGetProperty("raw",out var requestedRaw)&&requestedRaw.GetBoolean();inputInFlight=false;inputBlankSent=false;PublishInput();return;
                case "inputAck":if(m.GetProperty("sequence").GetInt64()==inputSequence){inputInFlight=false;PublishInput();}return;
                case "language":
                    settings.Language=Localization.Normalize(Get("language"));
                    if(uiTestDir==null)SettingsStore.Save(settings);
                    Publish();Reply("Idioma actualizado");return;
                case "pause":engine.Paused=!engine.Paused;break;
                case "scan":engine.Rescan();Reply("Buscando mandos…");break;
                case "assign":if(d!=null){var c=settings.For(d.Key);string profile=Get("profile");if(settings.Profiles.Any(p=>p.Id==profile))c.ProfileId=profile;c.Group=Math.Max(0,m.GetProperty("group").GetInt32());Save();Reply("Configuración aplicada");}break;
                case "toggle":if(d!=null){var c=settings.For(d.Key);c.Enabled=!c.Enabled;Save();}break;
                case "rename":if(d!=null){string name=Get("name").Trim();if(name.Length>80)throw new InvalidDataException("Usa un nombre de hasta 80 caracteres");settings.For(d.Key).Nickname=string.IsNullOrWhiteSpace(name)?null:name;Save();Reply("Nombre del mando guardado");}break;
                case "led":if(d!=null&&d.HasLed){string color=Get("color");_ = ColorTranslator.FromHtml(color);var c=settings.For(d.Key);c.Led=color;c.LedBrightness=Math.Clamp(m.GetProperty("brightness").GetInt32(),0,100);Save();Reply("Color del LED actualizado");}break;
                case "center":if(d is {Frame.Live:true}&&d.Frame.Accel.LengthSquared()>1){d.TiltCenter=Mapper.Tilt(d.Frame.Accel);Reply("Inclinación centrada");}else Reply("Necesitas datos recientes del acelerómetro");break;
                case "rumble":if(d!=null&&d.HasRumble){d.Rumble(110,110);rumbleStop[d]=DateTime.UtcNow.AddMilliseconds(500);}break;
                case "profileSave":
                    var p=m.GetProperty("profile").Deserialize<PadProfile>(Json)??throw new InvalidDataException("Perfil vacío");
                    if(string.IsNullOrWhiteSpace(p.Name)||p.Name.Length>80||p.Bindings==null||p.Bindings.Any(b=>!Any2XInput.Controls.All.Contains(b.Key)||!Mapper.Valid(b.Value)))throw new InvalidDataException("Revisa el nombre o las asignaciones del perfil");
                    p.DeadZone=Math.Clamp(p.DeadZone,0,.95f);p.Sensitivity=Math.Clamp(p.Sensitivity,.1f,3);p.MotionSensitivity=Math.Clamp(p.MotionSensitivity,.1f,4);_ = ColorTranslator.FromHtml(p.Led);
                    int index=settings.Profiles.FindIndex(x=>x.Id==p.Id);if(index>=0)settings.Profiles[index]=p;else{p.Id=Guid.NewGuid().ToString("N");settings.Profiles.Add(p);}Save();Reply("Perfil guardado");Reply(p.Id,"savedProfile");break;
                case "profileNew":
                    var basis=settings.Profiles.FirstOrDefault(x=>x.Id==Get("id"));var clone=basis?.Clone(basis.Name+" · "+Localization.Text(settings.Language,"copia"))??new PadProfile{Name=Localization.Text(settings.Language,"Nuevo perfil")};settings.Profiles.Add(clone);Save();Reply(clone.Id,"savedProfile");break;
                case "learn":if(d!=null){learnKey=d.Key;learnTarget=Get("target");learnBaseline=d.Frame;learnUntil=DateTime.UtcNow.AddSeconds(10);Reply("Pulsa un botón o mueve un eje del mando");}break;
                case "settings":
                    settings.KeepTrayWithoutControllers=m.GetProperty("closeToTray").GetBoolean();settings.TranslateNativeXInput=m.GetProperty("translateNativeXInput").GetBoolean();
                    using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(m.GetProperty("startup").GetBoolean())key.SetValue("Any2XInput","\""+Environment.ProcessPath+"\" --tray");else key.DeleteValue("Any2XInput",false);}Save();Reply("Ajustes guardados");break;
                case "hidhide":OpenExisting(@"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideClient.exe");break;
                case "authorize":
                    string cli=@"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe";if(!File.Exists(cli))throw new FileNotFoundException("HidHide no está instalado");
                    using(var proc=Process.Start(new ProcessStartInfo(cli){Arguments="--app-reg \""+Environment.ProcessPath+"\"",UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true})){if(proc!=null){string err=proc.StandardError.ReadToEnd();proc.WaitForExit();if(proc.ExitCode!=0)throw new IOException(err);}}engine.Rescan();Reply("Aplicación autorizada en HidHide");break;
                case "moveHelp":Process.Start(new ProcessStartInfo("https://github.com/MarcPique/MoveWindows"){UseShellExecute=true});break;
                case "exit":exiting=true;Close();break;
                case "export":using(var dialog=new SaveFileDialog{Filter=Localization.Text(settings.Language,"Diagnóstico")+"|*.txt",FileName="Any2XInput-diagnostics.txt"})if(dialog.ShowDialog(this)==DialogResult.OK){File.WriteAllText(dialog.FileName,engine.BackendStatus+"\n\n"+string.Join("\n",engine.Log));Reply("Diagnóstico exportado");}break;
                case "uiError":engine.AddLog("Interfaz: "+Get("text"));break;
                case "ready":Publish();break;
            }
            if(ready)Publish();
        }
        catch(Exception error){engine.AddLog(error.Message);if(ready)Reply(error.Message,"error");}
    }
    void CaptureBinding()
    {
        if(learnKey==null)return;if(DateTime.UtcNow>learnUntil){learnKey=null;Reply("Captura finalizada sin entrada");return;}
        var d=engine.Devices.FirstOrDefault(x=>x.Key==learnKey);if(d==null||!d.Frame.Live||learnBaseline==null)return;
        string? expr=null;var f=d.Frame;for(int i=0;i<f.Buttons.Length;i++)if(f.Buttons[i]&&(i>=learnBaseline.Buttons.Length||!learnBaseline.Buttons[i])){expr="b"+i;break;}
        if(expr==null)for(int i=0;i<f.Axes.Length;i++)if(i<learnBaseline.Axes.Length&&Math.Abs(f.Axes[i]-learnBaseline.Axes[i])>.6f){expr=(Any2XInput.Controls.Buttons.ContainsKey(learnTarget??"")?(f.Axes[i]>=0?"+":"-"):"")+"a"+i;break;}
        if(expr==null)for(int i=0;i<f.Hats.Length;i++){int changed=f.Hats[i]&~(i<learnBaseline.Hats.Length?learnBaseline.Hats[i]:0);if(changed!=0){expr="h"+i+":"+new[]{1,2,4,8}.First(x=>(changed&x)!=0);break;}}
        if(expr!=null){web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new{type="learned",target=learnTarget,expression=expr},Json));learnKey=null;}
    }
    void OpenExisting(string path){if(!File.Exists(path))throw new FileNotFoundException("No se encuentra "+path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    void ShowWindow(){Show();WindowState=FormWindowState.Normal;Activate();}
    async Task RunUiTests(string directory)
    {
        var checks=new List<object>();Directory.CreateDirectory(directory);
        try
        {
            for(int i=0;i<120;i++){await Task.Delay(100);var loaded=await web.ExecuteScriptAsync("Boolean(window.gxiModelInfo?.loaded)");if(loaded=="true")break;}
            var model=await web.ExecuteScriptAsync("window.gxiModelInfo || null");var modelInfo=JsonSerializer.Deserialize<JsonElement>(model);checks.Add(new{check="TRELLIS original model",result=modelInfo,passed=modelInfo.ValueKind==JsonValueKind.Object&&modelInfo.GetProperty("triangles").GetDouble()==1507888});
            foreach(int width in new[]{1320,1000,900})
            {
                ClientSize=new((int)(width*DeviceDpi/96f),(int)(810*DeviceDpi/96f));
                foreach(string page in new[]{"controllers","profiles","input","settings","logs"})
                {
                    await web.ExecuteScriptAsync("navigate('"+page+"');document.querySelector('main').scrollTop=0");await Task.Delay(150);
                    string layout=await web.ExecuteScriptAsync("(()=>{const nodes=[...document.querySelectorAll('.page.active h1,.page.active h2,.page.active h3,.page.active p,.page.active label,.page.active button,.page.active small,header h1,#pageSubtitle')];const clips=nodes.filter(e=>{const r=e.getBoundingClientRect();return r.width>0&&r.height>0&&(e.scrollWidth>e.clientWidth+2||e.scrollHeight>e.clientHeight+2)}).map(e=>({text:e.textContent.slice(0,90),width:e.clientWidth,scroll:e.scrollWidth,height:e.clientHeight,contentHeight:e.scrollHeight}));return {viewport:innerWidth,bodyOverflow:document.documentElement.scrollWidth>innerWidth,clips};})()");
                    var result=JsonSerializer.Deserialize<JsonElement>(layout);bool passed=!result.GetProperty("bodyOverflow").GetBoolean()&&result.GetProperty("clips").GetArrayLength()==0;checks.Add(new{check="Layout",page,width,result,passed});
                    if(width==1320){using var file=File.Create(Path.Combine(directory,"ui-"+page+".png"));await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,file);}
                }
            }
            await RunLanguageUiTests(checks,directory);
            Activate();await web.ExecuteScriptAsync("navigate('input');AnyInputTest.resetStats()");await Task.Delay(1600);
            string performance=await web.ExecuteScriptAsync("(()=>{const s=AnyInputTest.stats,a=[...s.ages].sort((x,y)=>x-y);return {fps:s.painted/((performance.now()-s.started)/1000),received:s.received,painted:s.painted,p95AgeMs:a[Math.floor(a.length*.95)]??null,unpainted:s.received-s.painted};})()");
            var perf=JsonSerializer.Deserialize<JsonElement>(performance);checks.Add(new{check="Canal de entrada rápido sin cola de estados antiguos",result=perf,passed=perf.GetProperty("fps").GetDouble()>=25&&perf.GetProperty("p95AgeMs").ValueKind==JsonValueKind.Number&&perf.GetProperty("p95AgeMs").GetDouble()<75&&perf.GetProperty("unpainted").GetInt32()<=2});
            currentPage="testing";await Task.Delay(100);
            foreach(var axisTest in new[]{(name:"izquierdo",lx:.8,ly:-.6,rx:0.0,ry:0.0),(name:"derecho",lx:0.0,ly:0.0,rx:-.5,ry:.75)})
            {
                string js=$"AnyInputTest.update({{type:'input',key:AnyInputTest.key,sequence:-1,sentAt:Date.now(),name:'Prueba aislada',live:true,status:'Prueba',input:{{buttons:0,lx:{axisTest.lx.ToString(System.Globalization.CultureInfo.InvariantCulture)},ly:{axisTest.ly.ToString(System.Globalization.CultureInfo.InvariantCulture)},rx:{axisTest.rx.ToString(System.Globalization.CultureInfo.InvariantCulture)},ry:{axisTest.ry.ToString(System.Globalization.CultureInfo.InvariantCulture)},lt:0,rt:0}},output:{{buttons:0,lx:0,ly:0,rx:0,ry:0,lt:0,rt:0}}}})";
                await web.ExecuteScriptAsync(js);await Task.Delay(60);
                string visual=await web.ExecuteScriptAsync("(()=>{const a=new DOMMatrixReadOnly(getComputedStyle(document.querySelector('#stickL .stick-thumb')).transform),b=new DOMMatrixReadOnly(getComputedStyle(document.querySelector('#stickR .stick-thumb')).transform);return {lx:a.m41,ly:a.m42,rx:b.m41,ry:b.m42};})()");
                var v=JsonSerializer.Deserialize<JsonElement>(visual);bool correct=Math.Abs(v.GetProperty("lx").GetDouble()-axisTest.lx*39)<.05&&Math.Abs(v.GetProperty("ly").GetDouble()+axisTest.ly*39)<.05&&Math.Abs(v.GetProperty("rx").GetDouble()-axisTest.rx*39)<.05&&Math.Abs(v.GetProperty("ry").GetDouble()+axisTest.ry*39)<.05;
                checks.Add(new{check="Vista: mover solo el stick "+axisTest.name,result=v,passed=correct});
            }
            currentPage="input";inputInFlight=false;PublishInput();
            if(engine.Devices.Any(d=>d.Frame.Live))
            {
                long before=engine.Frames;Close();await Task.Delay(250);
                checks.Add(new{check="Cerrar con mando conectado oculta la ventana y conserva motor y tray",passed=!Visible&&tray.Visible&&engine.Frames>before});ShowWindow();
            }
            File.WriteAllText(Path.Combine(directory,"ui-results.json"),JsonSerializer.Serialize(checks,SettingsStore.Json));
        }
        catch(Exception e){File.WriteAllText(Path.Combine(directory,"ui-test-error.txt"),e.ToString());}
        finally{exiting=true;Close();}
    }
    async Task RunLanguageUiTests(List<object> checks,string directory)
    {
        await web.ExecuteScriptAsync("navigate('profiles');document.querySelector('#profileName').value='Mandos';dirty=true;document.querySelector('#startup').checked=!state.settings.startup");
        foreach(string language in Localization.Languages)
        {
            await web.ExecuteScriptAsync("send('language',{language:'"+language+"'})");await Task.Delay(100);
            string info=await web.ExecuteScriptAsync("({language:document.documentElement.lang,label:document.querySelector('.nav[data-page=settings] b').textContent,select:document.querySelector('#languageSelect').value,name:document.querySelector('#profileName').value,motion:[...document.querySelector('#profileMotion').options].map(o=>o.value),draft:document.querySelector('#startup').checked!==state.settings.startup})");
            var v=JsonSerializer.Deserialize<JsonElement>(info);
            checks.Add(new{check="Language switches UI and tray without changing editor or settings drafts",language,result=v,passed=v.GetProperty("language").GetString()==language&&v.GetProperty("label").GetString()==Localization.Text(language,"Ajustes")&&v.GetProperty("select").GetString()==language&&v.GetProperty("name").GetString()=="Mandos"&&v.GetProperty("motion")[1].GetString()=="Izquierdo"&&v.GetProperty("draft").GetBoolean()&&settings.Language==language&&trayExit.Text==Localization.Text(language,"Salir")});
        }
        foreach(string language in Localization.Languages)
        {
            await web.ExecuteScriptAsync("send('language',{language:'"+language+"'})");await Task.Delay(70);
            foreach(int width in new[]{1320,900})
            {
                ClientSize=new((int)(width*DeviceDpi/96f),(int)(810*DeviceDpi/96f));
                foreach(string page in new[]{"controllers","profiles","input","settings","logs"})
                {
                    await web.ExecuteScriptAsync("navigate('"+page+"')");await Task.Delay(35);
                    string layout=await web.ExecuteScriptAsync("(()=>{const nodes=[...document.querySelectorAll('.page.active h2,.page.active h3,.page.active p,.page.active label,.page.active button,.page.active small,header h1,.nav b')];return {overflow:document.documentElement.scrollWidth>innerWidth,clips:nodes.filter(e=>{const r=e.getBoundingClientRect();return r.width>0&&r.height>0&&(e.scrollWidth>e.clientWidth+2||e.scrollHeight>e.clientHeight+2)}).map(e=>e.textContent.slice(0,100))};})()");
                    var result=JsonSerializer.Deserialize<JsonElement>(layout);checks.Add(new{check="Localized layout",language,width,page,result,passed=!result.GetProperty("overflow").GetBoolean()&&result.GetProperty("clips").GetArrayLength()==0});
                    if(width==1320&&page=="settings"&&(language=="de"||language=="ja")){using var file=File.Create(Path.Combine(directory,"ui-settings-"+language+".png"));await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,file);}
                }
            }
        }
        await web.ExecuteScriptAsync("send('language',{language:'es'});navigate('controllers')");await Task.Delay(100);
        string branding=await web.ExecuteScriptAsync("({title:document.title,extra:!!document.querySelector('.eyebrow,.mini-tag,.nav-caption,#pageSubtitle'),sunset:/sunset|controller studio|cada botón, cada movimiento/i.test(document.body.innerText)})");
        var b=JsonSerializer.Deserialize<JsonElement>(branding);checks.Add(new{check="Only Any2XInput branding and functional headings",result=b,passed=Text=="Any2XInput"&&b.GetProperty("title").GetString()=="Any2XInput"&&!b.GetProperty("extra").GetBoolean()&&!b.GetProperty("sunset").GetBoolean()});
    }
}
