using PresenceLedger;
using Row = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;

internal static class Regression
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run(string directory)
    {
        CheckRoster();
        CheckNotices();
        CheckHistory(directory);
        Console.WriteLine("Passed raw roster, notice grouping, FC timing, page cache and display checks.");
    }

    private static Row Player(ulong id, string name, ushort world, Row.OnlineStatus state) =>
        new() { ContentId = id, NameString = name, HomeWorld = world, State = state };

    private static void CheckRoster()
    {
        var roster = new Roster();
        var events = new List<(Member Member, bool Online)>();
        void Track(Member member, bool online) => events.Add((member, online));
        var first = Player(1, "First Last", 5, Row.OnlineStatus.Online);
        var second = Player(2, "Other Person", 5, Row.OnlineStatus.Offline);
        var self = Player(3, "Local Person", 5, Row.OnlineStatus.Online);
        foreach (var group in new[] { Group.CWLS, Group.LS, Group.Friends })
        {
            roster.SampleRows(group, 3, Track, [first, second, self]);
            roster.SampleRows(group, 3, Track, [second, first]);
            roster.SampleRows(group, 3, Track, []);
            roster.SampleRows(group, 3, Track, [first, second]);
        }
        Check(events.Count == 0, "baseline, reorder and absence must be silent");
        first.State = Row.OnlineStatus.Disconnected;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        first.State = Row.OnlineStatus.OfflineExd;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        var original = new Member(Group.CWLS, "First Last", 5);
        Check(events.Count == 1 && events[0] == (original, false), "uncertain status or missed transition");
        first.NameString = "New Name";
        first.State = Row.OnlineStatus.Online;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        first.HomeWorld = 6;
        first.State = Row.OnlineStatus.Offline;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        Check(events.Count == 1, "world and rename have separate baselines");
        first.NameString = "First Last";
        first.HomeWorld = 5;
        first.State = Row.OnlineStatus.Busy;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        Check(events.Count == 2 && events[1] == (original, true), "return to old slot");
        roster.Clear();
        first.State = Row.OnlineStatus.Offline;
        roster.SampleRows(Group.CWLS, 3, Track, [first]);
        Check(events.Count == 2, "observer reset");
    }

    private static void CheckNotices()
    {
        var batch = new Notices();
        var sent = new List<(ushort, bool, Sources)>();
        void Send(long tick)
        {
            batch.Send(tick, (_, world, online, sources) => sent.Add((world, online, sources)));
            batch.ClearPending();
        }
        Member friend = new(Group.Friends, "Same Name", 5);
        Check(batch.ObserveFc(friend.Name, 5, true, true, 5), "first FC event");
        Check(!batch.ObserveFc(friend.Name, 5, true, true, 1000), "duplicate FC log/chat");
        batch.Add(friend, true);
        batch.Add(friend, false);
        batch.Add(friend with { World = 6 }, true);
        Send(35005);
        Check(sent.Count == 2 && sent[0] == (5, false, Sources.Friends) &&
            sent[1] == (6, true, Sources.Friends), "FC window, direction or home world");
        batch.Add(friend, true);
        batch.Add(friend with { Group = Group.LS }, true);
        batch.Add(friend with { Group = Group.CWLS }, true);
        batch.Add(friend, true);
        Send(35006);
        var all = Sources.CWLS | Sources.LS | Sources.Friends;
        Check(sent.Count == 3 && sent[2] == (5, true, all), "expired FC, merged groups");
        Check(batch.ObserveFc(friend.Name, 5, false, false, 35007), "muted FC saved");
        batch.Add(friend, false);
        Send(35008);
        Check(sent.Count == 4 && sent[3] == (5, false, Sources.Friends), "muted FC must not hide a friend notice");
        batch.Clear();
        Check(batch.ObserveFc(friend.Name, 5, false, true, 35009), "FC observer reset");
        static string Translate(string? code, string key) => code + key;
        Check(batch.Prefix("ja", all, Translate) == "[jaCWLS / jaLS / jaFriends] ", "label order");
        Check(batch.Prefix("en", all, Translate) == "[enCWLS / enLS / enFriends] ", "language change");
        Check(batch.Prefix("ja", Sources.Friends, Translate) == "[jaFriends] ", "single group");
    }

    private static void CheckHistory(string directory)
    {
        using var history = new History(directory, ex => throw ex);
        const ulong owner = 987;
        for (int i = 0; i < 65; i++)
            history.Add(owner, new(new(Group.LS, $"Person {i:D2}", 8), true, 1000));
        history.Flush();
        var first = history.Page(owner, Group.LS, 0);
        var next = history.Page(owner, Group.LS, 1);
        Check(next[0].Name == "Person 30", "initial paging");
        history.Add(owner, new(new(Group.FC, "Person 00", 8), false, 1002));
        history.Flush();
        Check(ReferenceEquals(first, history.Page(owner, Group.LS, 0)), "unrelated group invalidated");
        history.Add(owner, new(new(Group.LS, "A Newcomer", 8), false, 1005));
        history.Flush();
        Check(history.Page(owner, Group.LS, 1)[0].Name == "Person 29", "shifted page not invalidated");
        var current = history.Page(owner, Group.LS, 0);
        Check(current[0].Logout == 1005 && current[0].Login == 0, "new entry");
        var line = HistoryLine.From(current[0], "World");
        Check(line.Member == "A Newcomer @ World" && line.Login == "—" &&
            line.Logout == DateTimeOffset.FromUnixTimeMilliseconds(1005).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), "display");
        using (var external = new Ledger(Path.Combine(directory, $"{owner:X16}.sqlite")))
            external.Save([new(new(Group.LS, "A Newcomer", 8), true, 5000)]);
        var updated = history.Page(owner, Group.LS, 0);
        Check(updated[0].Login == 5000, "other connection commit unseen");
        Parallel.For(0, 16, _ => Check(ReferenceEquals(history.Page(owner, Group.LS, 0), updated), "concurrent view"));
        for (int i = 1; i <= 8; i++) history.Page(owner, Group.LS, i);
        Check(!ReferenceEquals(history.Page(owner, Group.LS, 0), updated), "cache limit");
        history.Close();
        Check(history.Page(owner, Group.LS, 0)[0].Login == 5000, "reopen");
    }
}
