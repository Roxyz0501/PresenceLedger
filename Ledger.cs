

namespace PresenceLedger;

// One database per observing character. UTC event-day partitions share an indexed table.
internal sealed class Ledger : IDisposable
{
    public sealed class Row
    {
        public string Name { get; init; } = "";
        public int World { get; init; }
        public long Login { get; init; }
        public long Logout { get; init; }
    }
    private readonly LocalDatabase db;
    private readonly Dictionary<(Group Group, int Page), IReadOnlyList<Row>> pages = [];
    private long version;
    public Ledger(string path)
    {
        db = new LocalDatabase(path);
        try
        {
            db.Execute("CREATE TABLE IF NOT EXISTS events(day TEXT, stamp INTEGER, grp INTEGER, name TEXT, world INTEGER, online INTEGER, PRIMARY KEY(day, stamp, grp, name, world, online)) WITHOUT ROWID");
            db.Execute("CREATE TABLE IF NOT EXISTS latest(grp INTEGER, name TEXT, world INTEGER, login INTEGER, logout INTEGER, PRIMARY KEY(grp,name,world)) WITHOUT ROWID");
        }
        catch { db.Dispose(); throw; }
    }
    public void Save(IEnumerable<Change> changes) => db.RunInTransaction(() =>
    {
        int invalidated = 0;
        foreach (var (member, online, time) in changes)
        {
            // A new name can shift all later pages in this group. Invalidate even
            // if the transaction rolls back, so retries always read committed data.
            int flag = 1 << (int)member.Group;
            if (pages.Count != 0 && (invalidated & flag) == 0)
            {
                foreach (var key in pages.Keys)
                    if (key.Group == member.Group) pages.Remove(key);
                invalidated |= flag;
            }
            var day = DateTimeOffset.FromUnixTimeMilliseconds(time).UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            db.Execute("INSERT OR IGNORE INTO events VALUES(?,?,?,?,?,?)", day, time, (int)member.Group, member.Name, (int)member.World, online);
            db.Execute("INSERT INTO latest VALUES(?,?,?,?,?) ON CONFLICT(grp,name,world) DO UPDATE SET login=max(login,excluded.login),logout=max(logout,excluded.logout)",
                (int)member.Group, member.Name, (int)member.World, online ? time : 0L, online ? 0L : time);
        }
    });
    public IReadOnlyList<Row> Page(Group group, int page)
    {
        // Establish the connection's baseline once. Only cached results need
        // a check for commits made by another client before reuse.
        var key = (group, page);
        if (version == 0) version = db.DataVersion();
        if (pages.TryGetValue(key, out var cached))
        {
            long current = db.DataVersion();
            if (current == version) return cached;
            pages.Clear();
            version = current;
        }
        var rows = db.Page("SELECT name,world,login,logout FROM latest WHERE grp=? ORDER BY name,world LIMIT 31 OFFSET ?", (int)group, page * 30);
        if (pages.Count == 8) pages.Clear();
        pages.Add(key, rows);
        return rows;
    }
    public void Dispose() => db.Dispose();
}
