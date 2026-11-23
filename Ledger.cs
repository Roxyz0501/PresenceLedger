

namespace PresenceLedger;

// One database per observing character. UTC event-day partitions share an indexed table.
internal sealed class Ledger : IDisposable
{
    public sealed class Row
    {
        public string Name { get; set; } = "";
        public int World { get; set; }
        public long Login { get; set; }
        public long Logout { get; set; }
    }
    private readonly LocalDatabase db;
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
        foreach (var (member, online, time) in changes)
        {
            var day = DateTimeOffset.FromUnixTimeMilliseconds(time).UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            db.Execute("INSERT OR IGNORE INTO events VALUES(?,?,?,?,?,?)", day, time, (int)member.Group, member.Name, (int)member.World, online);
            db.Execute("INSERT INTO latest VALUES(?,?,?,?,?) ON CONFLICT(grp,name,world) DO UPDATE SET login=max(login,excluded.login),logout=max(logout,excluded.logout)",
                (int)member.Group, member.Name, (int)member.World, online ? time : 0L, online ? 0L : time);
        }
    });
    public List<Row> Page(Group group, int page) => db.Page("SELECT name,world,login,logout FROM latest WHERE grp=? ORDER BY name,world LIMIT 31 OFFSET ?", (int)group, page * 30);
    public void Dispose() => db.Dispose();
}
