using FFXIVClientStructs.FFXIV.Client.UI.Info;
using State = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.OnlineStatus;

namespace PresenceLedger;

internal sealed unsafe class Roster
{
    private const int MaxRows = 200;
    private const int NameBytes = 32;
    private readonly string?[] names = new string?[3 * MaxRows];
    private readonly byte[] encoded = new byte[3 * MaxRows * NameBytes];
    private readonly Dictionary<Member, bool> previous = [];

    public void Clear()
    {
        previous.Clear();
        Array.Clear(names);
        Array.Clear(encoded);
    }

    public void Sample(ulong self, Action<Member, bool> changed)
    {
        var module = InfoModule.Instance();
        if (module == null) return;
        Read(module, InfoProxyId.CrossWorldLinkshellMember, Group.CWLS, self, changed);
        Read(module, InfoProxyId.LinkshellMember, Group.LS, self, changed);
        Read(module, InfoProxyId.FriendList, Group.Friends, self, changed);
    }

    private void Read(InfoModule* module, InfoProxyId id, Group group, ulong self, Action<Member, bool> changed)
    {
        var list = (InfoProxyCommonList*)module->GetInfoProxyById(id);
        if (list == null || list->CharData == null || list->EntryCount > MaxRows || list->EntryCount > list->DataSize) return;
        SampleRows(group, self, changed, list->CharDataSpan);
    }

    internal void SampleRows(Group group, ulong self, Action<Member, bool> changed, ReadOnlySpan<InfoProxyCommonList.CharacterData> rows)
    {
        var start = ((int)group - (int)Group.CWLS) * MaxRows;
        for (int i = 0; i < rows.Length; i++)
        {
            ref readonly var row = ref rows[i];
            if (row.ContentId == 0 || row.ContentId == self || row.HomeWorld == 0) continue;
            const State uncertain = State.NotFound | State.Disconnected | State.WaitingForFriendListApproval |
                State.WaitingForLinkshellApproval | State.WaitingForFreeCompanyApproval;
            if ((row.State & uncertain) != 0) continue;
            var online = row.State != State.Offline && (row.State & State.OfflineExd) == 0;
            // Only decoding is cached by slot. Even identical bytes require a fresh
            // world and state check against the member key, including after reordering.
            int slot = start + i;
            var buffer = encoded.AsSpan(slot * NameBytes, NameBytes);
            var name = names[slot];
            if (name == null || !row.Name.SequenceEqual(buffer))
            {
                name = row.NameString;
                if (string.IsNullOrWhiteSpace(name)) continue;
                row.Name.CopyTo(buffer);
                names[slot] = name;
            }
            var member = new Member(group, name, row.HomeWorld);
            if (Presence.Update(previous, member, online)) changed(member, online);
        }
    }
}
