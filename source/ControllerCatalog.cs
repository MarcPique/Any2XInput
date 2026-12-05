using System.Text.RegularExpressions;
namespace Any2XInput;

internal readonly record struct ControllerIdentity(string Name,string Family,string Kind);
internal static class ControllerCatalog
{
    // Verified against libsdl-org/SDL release-3.4.22 src/joystick/usb_ids.h.
    static readonly Dictionary<(ushort,ushort),string> Models=new()
    {
        [(0x3537,0x1041)]="GameSir Nova Lite",
        [(0x054c,0x0268)]="Sony DualShock 3 / Sixaxis",[(0x054c,0x05c4)]="Sony DualShock 4",[(0x054c,0x09cc)]="Sony DualShock 4 V2",[(0x054c,0x0ba0)]="Sony DualShock 4 · adaptador",[(0x054c,0x0ce6)]="Sony DualSense",[(0x054c,0x0df2)]="Sony DualSense Edge",[(0x054c,0x03d5)]="Sony PS Move ZCM1",[(0x054c,0x0c5e)]="Sony PS Move ZCM2",
        [(0x057e,0x2009)]="Nintendo Switch Pro",[(0x057e,0x2006)]="Nintendo Joy-Con izquierdo",[(0x057e,0x2007)]="Nintendo Joy-Con derecho",[(0x057e,0x2008)]="Nintendo Joy-Con · par",[(0x057e,0x200e)]="Nintendo Joy-Con · grip",[(0x057e,0x0306)]="Nintendo Wii Remote",[(0x057e,0x0330)]="Nintendo Wii Remote Plus",[(0x057e,0x0337)]="Nintendo GameCube · adaptador",[(0x057e,0x2019)]="Nintendo 64 · Switch Online",[(0x057e,0x2017)]="Nintendo SNES · Switch Online",[(0x057e,0x201e)]="SEGA Mega Drive · Switch Online",
        [(0x057e,0x2069)]="Nintendo Switch 2 Pro",[(0x057e,0x2067)]="Nintendo Joy-Con 2 izquierdo",[(0x057e,0x2066)]="Nintendo Joy-Con 2 derecho",[(0x057e,0x2068)]="Nintendo Joy-Con 2 · par",[(0x057e,0x2073)]="Nintendo GameCube · Switch 2",
        [(0x2dc8,0x6000)]="8BitDo SF30 Pro",[(0x2dc8,0x6100)]="8BitDo SF30 Pro",[(0x2dc8,0x6001)]="8BitDo SN30 Pro",[(0x2dc8,0x6101)]="8BitDo SN30 Pro",[(0x2dc8,0x6003)]="8BitDo Pro 2",[(0x2dc8,0x6006)]="8BitDo Pro 2",[(0x2dc8,0x6009)]="8BitDo Pro 3",[(0x2dc8,0x6011)]="8BitDo Ultimate 2",[(0x2dc8,0x6012)]="8BitDo Ultimate 2 Wireless",[(0x2dc8,0x301b)]="8BitDo Ultimate 2C Wireless",[(0x2dc8,0x301c)]="8BitDo Ultimate 2C Wireless",[(0x2dc8,0x301d)]="8BitDo Ultimate 2C Wired",[(0x2dc8,0x202f)]="8BitDo Ultimate 3",
        [(0x358a,0x0103)]="Backbone One",[(0x358a,0x0104)]="Backbone One · PlayStation",[(0x358a,0x0304)]="Backbone One V2 · PlayStation",[(0x18d1,0x9400)]="Google Stadia Controller",[(0x1949,0x0419)]="Amazon Luna Controller",[(0x0955,0x7210)]="NVIDIA SHIELD Controller",[(0x0955,0x7214)]="NVIDIA SHIELD Controller V2",
        [(0x046d,0xc216)]="Logitech F310",[(0x046d,0xcad1)]="Logitech ChillStream",[(0x0f0d,0x011c)]="HORI Fighting Stick Alpha · PS4",[(0x0f0d,0x0184)]="HORI Fighting Stick Alpha · PS5",[(0x0f0d,0x01ab)]="HORI Steam Controller",[(0x0f0d,0x0196)]="HORI Steam Controller",
        [(0x1532,0x1012)]="Razer Kitsune",[(0x1532,0x0401)]="Razer Panthera",[(0x1532,0x1008)]="Razer Panthera Evo",[(0x1532,0x1000)]="Razer Raiju",[(0x1532,0x0a29)]="Razer Wolverine V2",[(0x1532,0x0a2e)]="Razer Wolverine V2 Chroma",[(0x1532,0x0a3f)]="Razer Wolverine V3 Pro",[(0x1532,0x1024)]="Razer Raiju V3 Pro",[(0x1532,0x1026)]="Razer Raiju V3 Pro",
        [(0x044f,0xb68c)]="Thrustmaster T.Flight HOTAS One",[(0x044f,0xd00e)]="Thrustmaster eSwap Pro",[(0x28de,0x1142)]="Valve Steam Controller · receptor"
    };
    static readonly Dictionary<ushort,string> Brands=new()
    { [0x3537]="GameSir",[0x054c]="Sony",[0x057e]="Nintendo",[0x2dc8]="8BitDo",[0x358a]="Backbone",[0x046d]="Logitech",[0x1532]="Razer",[0x0f0d]="HORI",[0x18d1]="Google",[0x1949]="Amazon",[0x0955]="NVIDIA",[0x28de]="Valve",[0x044f]="Thrustmaster",[0x06a3]="Saitek",[0x146b]="Nacon",[0x3285]="Nacon",[0x0e6f]="PDP",[0x24c6]="PowerA",[0x20d6]="PowerA",[0x33df]="Mayflash",[0x0738]="Mad Catz",[0x2c22]="Qanba",[0x2e24]="Hyperkin",[0x37d7]="Flydigi",[0x3651]="CRKD",[0x10f5]="Turtle Beach",[0x045e]="Xbox",[0x0079]="DragonRise",[0x2563]="Shanwan",[0x0c12]="Zeroplus",[0x2e8a]="Adaptador RP2040" };
    public static bool IsOpaque(string value)=>string.IsNullOrWhiteSpace(value)||Regex.IsMatch(value.Trim(),@"^(0x[0-9a-f]+([/: -]0x[0-9a-f]+)?|[0-9a-f]{4}[:/][0-9a-f]{4}|VID[_:=].*|HID\\.*|USB\\.*|\\\\[?.]\\.*)$",RegexOptions.IgnoreCase);
    public static ControllerIdentity Resolve(ushort vid,ushort pid,string raw,int type=0,int joystickType=1)
    {
        string brand=Brands.GetValueOrDefault(vid,"");
        string kind=joystickType switch {2=>"Volante y pedales",3=>"Arcade / fight stick",4=>"Joystick / HOTAS",5=>"Alfombra de baile",6=>"Guitarra",7=>"Batería",8=>"Arcade / fight stick",9=>"Acelerador",_=>"Mando"};
        string fallback=type switch {2=>"Xbox 360",3=>"Xbox One / Series",4=>"Sony DualShock 3 / Sixaxis",5=>"Sony DualShock 4",6=>"Sony DualSense",7=>"Nintendo Switch Pro",8=>"Nintendo Joy-Con izquierdo",9=>"Nintendo Joy-Con derecho",10=>"Nintendo Joy-Con · par",11=>"Nintendo GameCube",12=>"Valve Steam Controller",_=>brand.Length>0?brand+" · "+kind:kind=="Mando"?"Mando genérico":kind};
        string name=Models.GetValueOrDefault((vid,pid),IsOpaque(raw)?fallback:Regex.Replace(raw.Trim(),@"\s+"," "));
        string family=brand.Length>0?brand:type switch {2 or 3=>"Xbox / XInput",4 or 5 or 6=>"PlayStation",7 or 8 or 9 or 10 or 11=>"Nintendo",12=>"Valve / Steam",_=>"Genérico / USB HID"};
        if(kind!="Mando")family+=" · "+kind;
        return new(name,family,kind);
    }
}
