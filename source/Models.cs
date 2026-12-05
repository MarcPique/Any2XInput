using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Any2XInput;

internal static class Controls
{
    public static readonly Dictionary<string, ushort> Buttons = new()
    { ["A"]=0x1000,["B"]=0x2000,["X"]=0x4000,["Y"]=0x8000,["LB"]=0x100,["RB"]=0x200,["Back"]=0x20,["Start"]=0x10,["Guide"]=0x400,["L3"]=0x40,["R3"]=0x80,["Up"]=1,["Down"]=2,["Left"]=4,["Right"]=8 };
    public static readonly string[] Axes = ["LX","LY","RX","RY","LT","RT"];
    public static IEnumerable<string> All => Buttons.Keys.Concat(Axes);
}
internal sealed class PadState
{
    public ushort Buttons { get; set; }
    public float LX { get; set; }
    public float LY { get; set; }
    public float RX { get; set; }
    public float RY { get; set; }
    public float LT { get; set; }
    public float RT { get; set; }
    public float Get(string key) => key switch { "LX"=>LX,"LY"=>LY,"RX"=>RX,"RY"=>RY,"LT"=>LT,"RT"=>RT,_=>Controls.Buttons.TryGetValue(key,out var bit)&&(Buttons&bit)!=0?1:0 };
    public void Set(string key, float v)
    {
        v = float.IsFinite(v) ? Math.Clamp(v,-1,1) : 0;
        switch(key) { case "LX":LX=v;break;case "LY":LY=v;break;case "RX":RX=v;break;case "RY":RY=v;break;case "LT":LT=Math.Max(0,v);break;case "RT":RT=Math.Max(0,v);break;
        default: if(Controls.Buttons.TryGetValue(key,out var bit) && v>.5f) Buttons|=bit;break; }
    }
    public static PadState Merge(IEnumerable<PadState> values)
    {
        var r=new PadState();
        foreach(var s in values) foreach(var k in Controls.All) { var v=s.Get(k); if(Controls.Buttons.ContainsKey(k)) { if(v>.5f) r.Set(k,1); } else if(Math.Abs(v)>Math.Abs(r.Get(k))) r.Set(k,v); }
        if((r.Buttons&3)==3)r.Buttons&=0xfffc;if((r.Buttons&12)==12)r.Buttons&=0xfff3;
        return r;
    }
}
internal sealed class InputFrame
{
    public PadState Standard { get; set; } = new();
    public float[] Axes { get; set; } = [];
    public bool[] Buttons { get; set; } = [];
    public byte[] Hats { get; set; } = [];
    public Vector3 Accel { get; set; }
    public Vector3 Gyro { get; set; }
    public bool Live { get; set; } = true;
}
internal sealed class PadProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Nuevo perfil";
    public float DeadZone { get; set; } = .08f;
    public float Sensitivity { get; set; } = 1;
    public bool InvertLY { get; set; }
    public bool InvertRY { get; set; }
    public bool NintendoLabels { get; set; }
    public bool Rumble { get; set; } = true;
    public string MotionStick { get; set; } = "Desactivado";
    public float MotionSensitivity { get; set; } = 1;
    public string Led { get; set; } = "#629CFF";
    public Dictionary<string,string> Bindings { get; set; } = new();
    public PadProfile Clone(string name) { var p=JsonSerializer.Deserialize<PadProfile>(JsonSerializer.Serialize(this))!; p.Id=Guid.NewGuid().ToString("N");p.Name=name;return p; }
}
internal sealed class DeviceConfig
{
    public string ProfileId { get; set; } = "default";
    public bool Enabled { get; set; } = true;
    public int Group { get; set; }
    public string? Led { get; set; }
    public int LedBrightness { get; set; } = 100;
    public string? Nickname { get; set; }
}
internal sealed class AppSettings
{
    public string Language { get; set; } = "es";
    public List<PadProfile> Profiles { get; set; } = [new() { Id="default",Name="Xbox · Automático" },new(){Id="nintendo",Name="Nintendo · Etiquetas",NintendoLabels=true},new(){Id="move-left",Name="Move · Izquierdo",MotionStick="Izquierdo",Bindings=new(){["LT"]="c:RT",["RT"]="none"}},new(){Id="move-right",Name="Move · Derecho",MotionStick="Derecho",Bindings=new(){["RB"]="c:LB",["LB"]="none"}},..SettingsStore.ExtraProfiles()];
    public Dictionary<string,DeviceConfig> Devices { get; set; } = new();
    public bool CloseToTray { get; set; } = true;
    public bool KeepTrayWithoutControllers { get; set; }
    public bool TranslateNativeXInput { get; set; }
    public DeviceConfig For(string key) { if(!Devices.TryGetValue(key,out var c)) Devices[key]=c=new(); return c; }
    public PadProfile Profile(DeviceConfig c) => Profiles.FirstOrDefault(p=>p.Id==c.ProfileId)??Profiles[0];
}
internal static class SettingsStore
{
    public static readonly JsonSerializerOptions Json = new() { WriteIndented=true };
    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Any2XInput");
    public static string PathName => Path.Combine(Root,"settings.json");
    public static string? LoadWarning { get; private set; }
    public static AppSettings Load()
    {
        try
        {
            string legacy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GameSirXInput","settings.json");
            if(!File.Exists(PathName)&&File.Exists(legacy)){Directory.CreateDirectory(Root);File.Copy(legacy,PathName);LoadWarning="Perfiles importados de GameSirXInput.";}
            if(!File.Exists(PathName)) return new();
            var s=JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PathName))??throw new JsonException("Configuración vacía");
            s.Language=Localization.Normalize(s.Language);
            s.Profiles??=[];s.Devices??=new();s.Profiles.RemoveAll(x=>x is null);
            if(s.Profiles.Count==0) s.Profiles.Add(new(){Id="default",Name="Xbox · Automático"});
            foreach(var extra in ExtraProfiles())if(s.Profiles.All(p=>p.Id!=extra.Id))s.Profiles.Add(extra);
            foreach(var p in s.Profiles) { p.Bindings??=new(); p.DeadZone=Math.Clamp(p.DeadZone,0,.95f);p.Sensitivity=Math.Clamp(p.Sensitivity,.1f,3);p.MotionSensitivity=Math.Clamp(p.MotionSensitivity,.1f,4); }
            foreach(var k in s.Devices.Keys.ToArray()) if(s.Devices[k] is null) s.Devices[k]=new();
            return s;
        }
        catch(Exception e) when(e is JsonException or NotSupportedException)
        {
            var backup=PathName+".corrupt-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".bak";
            File.Copy(PathName,backup,true); LoadWarning="Configuración dañada conservada en "+backup;return new();
        }
        catch(IOException e) { LoadWarning="No se puede leer la configuración: "+e.Message;return new(); }
        catch(UnauthorizedAccessException e) { LoadWarning="Sin acceso a la configuración: "+e.Message;return new(); }
    }
    public static void Save(AppSettings s)
    {
        Directory.CreateDirectory(Root);File.WriteAllText(PathName+".tmp",JsonSerializer.Serialize(s,Json));File.Move(PathName+".tmp",PathName,true);
    }
    public static IEnumerable<PadProfile> ExtraProfiles()=>[
        new(){Id="wheel",Name="Volante · Base manual",DeadZone=.03f,Bindings=new(){["LX"]="a0",["LY"]="none",["RX"]="none",["RY"]="none",["RT"]="a1~",["LT"]="a2~"}},
        new(){Id="hotas",Name="HOTAS · Base manual",Bindings=new(){["LX"]="a0",["LY"]="a1~",["RX"]="a2",["RY"]="a3~"}},
        new(){Id="arcade",Name="Arcade / retro",Bindings=new(){["LX"]="none",["LY"]="none",["RX"]="none",["RY"]="none"}}
    ];
}
internal static class Mapper
{
    static readonly Regex Expression = new(@"^(auto|none|[+-]?a\d{1,3}~?|b\d{1,3}|h\d{1,2}:[1248]|c:(A|B|X|Y|LB|RB|Back|Start|Guide|L3|R3|Up|Down|Left|Right|LX|LY|RX|RY|LT|RT))$",RegexOptions.Compiled);
    public static bool Valid(string e) => Expression.IsMatch(e);
    public static float Read(string expr, InputFrame f, string target)
    {
        if(expr=="auto") return f.Standard.Get(target);if(expr=="none") return 0;if(expr.StartsWith("c:")) return f.Standard.Get(expr[2..]);if(!Valid(expr)) return 0;
        bool invert=expr.EndsWith('~'); if(invert) expr=expr[..^1];char sign=expr[0];if(sign is '+' or '-') expr=expr[1..];
        if(expr.StartsWith('b')) { int i=int.Parse(expr[1..]);return i<f.Buttons.Length&&f.Buttons[i]?1:0; }
        if(expr.StartsWith('h')) { var a=expr[1..].Split(':');int i=int.Parse(a[0]);return i<f.Hats.Length&&(f.Hats[i]&int.Parse(a[1]))!=0?1:0; }
        int index=int.Parse(expr[1..]);float value=index<f.Axes.Length?f.Axes[index]:0;if(invert) value=-value;
        if(sign=='+') return Math.Max(0,value);if(sign=='-') return Math.Max(0,-value);if(target is "LT" or "RT") return index<f.Axes.Length?(value+1)/2:0;return value;
    }
    public static PadState Apply(InputFrame f, PadProfile p, Vector2 tiltCenter=default)
    {
        if(!f.Live) return new();var r=new PadState();foreach(var k in Controls.All) r.Set(k,Read(p.Bindings.GetValueOrDefault(k,"auto"),f,k));
        if(p.NintendoLabels) r.Buttons=Swap(Swap(r.Buttons,0x1000,0x2000),0x4000,0x8000);
        if(p.MotionStick!="Desactivado" && f.Accel.LengthSquared()>1)
        {
            var t=Tilt(f.Accel)-tiltCenter;var x=Math.Clamp(t.X*p.MotionSensitivity/.65f,-1,1);var y=Math.Clamp(t.Y*p.MotionSensitivity/.65f,-1,1);
            if(p.MotionStick=="Izquierdo") {r.LX=x;r.LY=y;}else {r.RX=x;r.RY=y;}
        }
        (r.LX,r.LY)=Stick(r.LX,r.LY,p.DeadZone,p.Sensitivity);(r.RX,r.RY)=Stick(r.RX,r.RY,p.DeadZone,p.Sensitivity);
        if(p.InvertLY) r.LY=-r.LY;if(p.InvertRY) r.RY=-r.RY;
        if((r.Buttons&3)==3) r.Buttons&=0xfffc;if((r.Buttons&12)==12) r.Buttons&=0xfff3;return r;
    }
    static ushort Swap(ushort b,ushort a,ushort c) {bool x=(b&a)!=0,y=(b&c)!=0;b=(ushort)(b&~(a|c));if(x)b|=c;if(y)b|=a;return b;}
    public static Vector2 Tilt(Vector3 a) => new(MathF.Atan2(a.X,MathF.Sqrt(a.Y*a.Y+a.Z*a.Z)),MathF.Atan2(-a.Y,MathF.Sqrt(a.X*a.X+a.Z*a.Z)));
    public static (float,float) Stick(float x,float y,float dz,float sensitivity)
    {
        float m=MathF.Sqrt(x*x+y*y);if(m<=dz||m==0)return(0,0);float scale=Math.Clamp((Math.Min(m,1)-dz)/(1-dz)*sensitivity,0,1)/m;return(x*scale,y*scale);
    }
    public static short Axis(float f) => (short)Math.Clamp((int)MathF.Round(f*(f<0?32768:32767)),short.MinValue,short.MaxValue);
}
