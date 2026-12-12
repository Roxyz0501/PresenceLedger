namespace PresenceLedger;

internal readonly record struct HistoryLine(string Member, string Login, string Logout)
{
    public static HistoryLine From(Ledger.Row row, string world) =>
        new(row.Name + " @ " + world, Format(row.Login), Format(row.Logout));

    private static string Format(long time) => time == 0 ? "—" :
        DateTimeOffset.FromUnixTimeMilliseconds(time).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}
