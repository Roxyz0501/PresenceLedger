using FFXIVClientStructs.FFXIV.Client.UI.Info;
using State = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.OnlineStatus;

namespace PresenceLedger;

internal static unsafe class Roster
{
    public static void Sample(ulong self, Dictionary<Member, bool> previous, Action<Member, bool> changed)
    {
        var module = InfoModule.Instance();
        if (module == null) return;
        Read(module, InfoProxyId.CrossWorldLinkshellMember, Group.CWLS, self, previous, changed);
        Read(module, InfoProxyId.LinkshellMember, Group.LS, self, previous, changed);
        Read(module, InfoProxyId.FriendList, Group.Friends, self, previous, changed);
    }

    private static void Read(InfoModule* module, InfoProxyId id, Group group, ulong self,
        Dictionary<Member, bool> previous, Action<Member, bool> changed)
    {
        var list = (InfoProxyCommonList*)module->GetInfoProxyById(id);
        if (list == null || list->CharData == null || list->EntryCount > 200 || list->EntryCount > list->DataSize) return;
        foreach (ref readonly var row in list->CharDataSpan)
        {
            if (row.ContentId == 0 || row.ContentId == self || row.HomeWorld == 0) continue;
            const State uncertain = State.NotFound | State.Disconnected | State.WaitingForFriendListApproval |
                State.WaitingForLinkshellApproval | State.WaitingForFreeCompanyApproval;
            if ((row.State & uncertain) != 0) continue;
            var online = row.State != State.Offline && (row.State & State.OfflineExd) == 0;
            var name = row.NameString;
            if (string.IsNullOrWhiteSpace(name)) continue;
            var member = new Member(group, name, row.HomeWorld);
            if (Presence.Update(previous, member, online)) changed(member, online);
        }
    }
}
