namespace PresenceLedger;

internal enum Group { FC, CWLS, LS, Friends }
internal readonly record struct Member(Group Group, string Name, ushort World);
internal readonly record struct Change(Member Member, bool Online, long Time);

internal static class Presence
{
    internal static bool Update(Dictionary<Member, bool> previous, Member member, bool online)
    {
        if (previous.TryGetValue(member, out var old))
        {
            if (old == online) return false;
            previous[member] = online;
            return true;
        }
        previous.Add(member, online);
        return false;
    }
}
