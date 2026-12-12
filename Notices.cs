using System.Runtime.InteropServices;

namespace PresenceLedger;

[Flags]
internal enum Sources
{
    CWLS = 1 << (int)Group.CWLS,
    LS = 1 << (int)Group.LS,
    Friends = 1 << (int)Group.Friends
}

internal sealed class Notices
{
    private const long NativeWindow = 35_000;
    private readonly Dictionary<(string Name, ushort World), bool> previousFc = [];
    private readonly Dictionary<(string Name, ushort World), (bool Online, long Tick)> native = [];
    private readonly Dictionary<(string Name, ushort World, bool Online), Sources> pending = [];
    private readonly Dictionary<(string? Language, Sources Sources), string> prefixes = [];

    public bool ObserveFc(string name, ushort world, bool online, bool enabled, long now)
    {
        var key = (name, world);
        if (previousFc.TryGetValue(key, out var old) && old == online) return false;
        previousFc[key] = online;
        if (enabled) native[key] = (online, now);
        return true;
    }

    public void Add(Member member, bool online)
    {
        var key = (member.Name, member.World, online);
        ref var sources = ref CollectionsMarshal.GetValueRefOrAddDefault(pending, key, out _);
        sources |= (Sources)(1 << (int)member.Group);
    }

    public string Prefix(string? language, Sources sources, Func<string?, string, string> translate)
    {
        // Seven source combinations per language, in the same order as the roster scan.
        var key = (language, sources);
        if (prefixes.TryGetValue(key, out var prefix)) return prefix;
        List<string> labels = new(3);
        if ((sources & Sources.CWLS) != 0) labels.Add(translate(language, nameof(Group.CWLS)));
        if ((sources & Sources.LS) != 0) labels.Add(translate(language, nameof(Group.LS)));
        if ((sources & Sources.Friends) != 0) labels.Add(translate(language, nameof(Group.Friends)));
        prefix = "[" + string.Join(" / ", labels) + "] ";
        prefixes.Add(key, prefix);
        return prefix;
    }

    public void Send(long now, Action<string, ushort, bool, Sources> print)
    {
        foreach (var (key, sources) in pending)
        {
            if (native.TryGetValue((key.Name, key.World), out var fc) &&
                fc.Online == key.Online && now - fc.Tick <= NativeWindow) continue;
            print(key.Name, key.World, key.Online, sources);
        }

        // Dictionary.Remove is safe during enumeration on the target runtime.
        foreach (var (key, fc) in native)
            if (now - fc.Tick > NativeWindow) native.Remove(key);
    }

    public void ClearPending() => pending.Clear();

    public void Clear()
    {
        previousFc.Clear();
        native.Clear();
        pending.Clear();
    }
}
