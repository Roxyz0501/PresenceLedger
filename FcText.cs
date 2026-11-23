using System.Text.RegularExpressions;

namespace PresenceLedger;

internal static partial class FcText
{
    [GeneratedRegex(@"(?<name>[A-Z][A-Za-z'-]+ [A-Z][A-Za-z'-]+)\s*(?:がログ(?:イン|アウト)|has logged (?:in|out)|hat sich (?:ein|aus)geloggt|s.est (?:dé)?connecté)", RegexOptions.CultureInvariant)]
    private static partial Regex Character();
    public static bool TryRead(string text, string? linkedName, out string name, out bool online)
    {
        name = linkedName ?? Character().Match(text).Groups["name"].Value;
        online = text.Contains("ログイン", StringComparison.Ordinal) || text.Contains("logged in", StringComparison.Ordinal)
            || text.Contains("eingeloggt", StringComparison.Ordinal) || text.Contains(" connecté", StringComparison.Ordinal);
        return name.Length != 0 && (online || text.Contains("ログアウト", StringComparison.Ordinal)
            || text.Contains("logged out", StringComparison.Ordinal) || text.Contains("ausgeloggt", StringComparison.Ordinal)
            || text.Contains("déconnecté", StringComparison.Ordinal));
    }
}
