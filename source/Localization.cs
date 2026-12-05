using System.Text.Json;

namespace Any2XInput;

internal static class Localization
{
    public static readonly string[] Languages=["es","en","fr","de","it","pt","ru","zh-CN","ja","ko"];
    static readonly Dictionary<string,Dictionary<string,string>> Catalogs=Languages.ToDictionary(code=>code,code=>JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"ui","locales",code+".json")))!);
    public static string Normalize(string? language)=>Languages.Contains(language)?language!:"es";
    public static string Text(string language,string source)=>Catalogs[Normalize(language)].GetValueOrDefault(source,source);
}
