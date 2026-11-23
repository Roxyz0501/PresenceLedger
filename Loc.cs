using System.Text.Json;
using Dalamud.Game;

namespace PresenceLedger;

internal static class Loc
{
    internal static readonly string[] Codes = ["ja", "en", "de", "fr", "ko", "zh-Hans", "zh-Hant"];
    internal static readonly Dictionary<string, string[]> Messages = Load();
    private static Dictionary<string, string[]> Load()
    {
        using var stream = typeof(Loc).Assembly.GetManifestResourceStream("PresenceLedger.Locales.json")!;
        var data = JsonSerializer.Deserialize<Dictionary<string, string[]>>(stream)!;
        if (data.Any(x => x.Value.Length != 7 || x.Value.Any(string.IsNullOrWhiteSpace)))
            throw new InvalidDataException("Incomplete localization.");
        return data;
    }
    internal const string InfoGlyphs = "ÉÖäéü。きくけしすせたでなにはまみるをんイグプラン・件体作使依信入内再別利刷功効南単可启啟基報安導已开必态息情態所打指插操新无未本案機法済無状狀独獨理用确確立管能装裝要訊認认資赖重開需須가관그기내능니다단독동됨러로리미별보본불비사상설성수습안업없열용으은음인작정치태플필합확활";
    public static string FontText => string.Concat(Messages.Values.SelectMany(x => x)) + "日本語EnglishDeutschFrançais한국어简体中文繁體中文";
    public static string Get(string? code, string key) => Messages.TryGetValue(key, out var values) ? values[Math.Max(0, Array.IndexOf(Codes, code) is var i && i >= 0 ? i : 1)] : key;
    public static string? Normalize(string? code)
    {
        var c = code?.Replace('_', '-').ToLowerInvariant();
        if (c is null) return null;
        if (c == "zh-hant" || c.StartsWith("zh-hant-") || c is "zh-tw" or "zh-hk" or "zh-mo") return "zh-Hant";
        if (c == "zh-hans" || c.StartsWith("zh-hans-") || c is "zh-cn" or "zh-sg") return "zh-Hans";
        return Codes.Take(5).FirstOrDefault(x => c == x || c.StartsWith(x + "-"));
    }
    public static string Resolve(string? saved, ClientLanguage? game, string? ui) => Normalize(saved) ?? game switch
    {
        ClientLanguage.Japanese => "ja", ClientLanguage.English => "en", ClientLanguage.German => "de", ClientLanguage.French => "fr",
        _ => Normalize(ui) ?? "en",
    };
}
