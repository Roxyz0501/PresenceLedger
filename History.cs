namespace PresenceLedger;

internal sealed class History(string directory, Action<Exception> report) : IDisposable
{
    private readonly object gate = new();
    private readonly Dictionary<ulong, List<Change>> pending = [];
    private readonly Dictionary<ulong, Ledger> databases = [];
    private int failures;
    public bool Unavailable => failures != 0;
    private Ledger Open(ulong owner)
    {
        if (databases.TryGetValue(owner, out var existing)) return existing;
        var ledger = new Ledger(PathFor(owner));
        databases.Add(owner, ledger);
        return ledger;
    }
    private string PathFor(ulong owner) => Path.Combine(directory, $"{owner:X16}.sqlite");
    public void Add(ulong owner, Change change)
    {
        lock (gate)
        {
            if (!pending.TryGetValue(owner, out var list)) pending[owner] = list = [];
            if (list.Count < 4096) list.Add(change);
        }
    }
    public void Flush()
    {
        lock (gate)
        {
            if (failures >= 3 || pending.Count == 0) return;
            try
            {
                foreach (var owner in pending.Keys.ToArray())
                {
                    Open(owner).Save(pending[owner]);
                    pending.Remove(owner);
                }
                failures = 0;
            }
            catch (Exception ex) { if (++failures is 1 or 3) report(ex); }
        }
    }
    public IReadOnlyList<Ledger.Row> Page(ulong owner, Group group, int page)
    {
        lock (gate)
        {
            if (owner == 0 || failures >= 3) return [];
            if (!databases.ContainsKey(owner) && !File.Exists(PathFor(owner))) return [];
            try { return Open(owner).Page(group, page); }
            catch (Exception ex) { if (++failures is 1 or 3) report(ex); return []; }
        }
    }
    public void Retry() { lock (gate) { failures = 0; Flush(); } }
    public void Close()
    {
        lock (gate)
        {
            Flush();
            foreach (var db in databases.Values) db.Dispose();
            databases.Clear();
        }
    }
    public void Dispose() => Close();
}
