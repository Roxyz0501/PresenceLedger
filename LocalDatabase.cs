using System.Runtime.InteropServices;

namespace PresenceLedger;

// Use the SQLite shipped with Windows. All player data is bound as parameters.
internal sealed class LocalDatabase : IDisposable
{
    private const string Library = "winsqlite3.dll";
    private nint handle;
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string path, out nint db);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_prepare16_v2(nint db, [MarshalAs(UnmanagedType.LPWStr)] string sql, int length, out nint statement, nint tail);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_text16(nint statement, int index, [MarshalAs(UnmanagedType.LPWStr)] string value, int length, nint destructor);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_bind_int64(nint statement, int index, long value);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_step(nint statement);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern long sqlite3_column_int64(nint statement, int column);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern nint sqlite3_column_text16(nint statement, int column);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_finalize(nint statement);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close(nint db);
    public LocalDatabase(string path)
    {
        var rc = sqlite3_open16(path, out handle);
        if (rc != 0) { Dispose(); Check(rc); }
    }
    private static void Check(int rc)
    {
        if (rc != 0) throw new IOException($"SQLite error {rc}");
    }
    private void Run(string sql, object[] args, Action<nint>? row)
    {
        Check(sqlite3_prepare16_v2(handle, sql, -1, out var statement, 0));
        try
        {
            for (int i = 0; i < args.Length; i++)
                Check(args[i] is string s ? sqlite3_bind_text16(statement, i+1, s, -1, -1)
                    : sqlite3_bind_int64(statement, i+1, Convert.ToInt64(args[i])));
            int rc;
            while ((rc = sqlite3_step(statement)) == 100) row?.Invoke(statement);
            if (rc != 101) Check(rc);
        }
        finally { sqlite3_finalize(statement); }
    }
    public void Execute(string sql, params object[] args) => Run(sql, args, null);
    public long DataVersion()
    {
        long version = 0;
        Run("PRAGMA data_version", [], statement => version = sqlite3_column_int64(statement, 0));
        return version;
    }
    public List<Ledger.Row> Page(string sql, params object[] args)
    {
        List<Ledger.Row> result = [];
        Run(sql, args, statement => result.Add(new()
        {
            Name = Marshal.PtrToStringUni(sqlite3_column_text16(statement, 0))!,
            World = (int)sqlite3_column_int64(statement, 1),
            Login = sqlite3_column_int64(statement, 2),
            Logout = sqlite3_column_int64(statement, 3)
        }));
        return result;
    }
    public void RunInTransaction(Action action)
    {
        Execute("BEGIN IMMEDIATE");
        try { action(); Execute("COMMIT"); }
        catch { Execute("ROLLBACK"); throw; }
    }
    public void Dispose() { if (handle != 0) { sqlite3_close(handle); handle = 0; } }
}
