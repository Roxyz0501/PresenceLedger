using PresenceLedger;
using System.Text.Json;

static void Check(bool ok) { if (!ok) throw new Exception("Check failed: " + Environment.StackTrace); }
var dir = Path.Combine(Path.GetTempPath(), "PresenceLedger-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    Regression.Run(Directory.CreateDirectory(Path.Combine(dir, "regression")).FullName);
    Dictionary<Member,bool> previous = [];
    Member a = new(Group.Friends,"First Last",1);
    var b = a with { World = 2 };
    Check(!Presence.Update(previous,a,false));
    for (var i=0;i<600;i++) Check(!Presence.Update(previous,a,false));
    Check(Presence.Update(previous,a,true));
    Check(!Presence.Update(previous,b,true));
    Check(!Presence.Update(previous,a with {Group=Group.LS},true));
    Check(Presence.Update(previous,a,false));
    foreach (var (message, online) in new (string,bool)[]{
        ("First Last has logged in.",true),("FreeCompany - First Lastがログアウトしました。",false),
        ("First Last hat sich eingeloggt.",true),("First Last s’est déconnecté.",false)})
        Check(FcText.TryRead(message,null,out var n,out var state) && n==a.Name && state==online);
    using (var history = new History(dir, ex => throw ex))
    {
        Check(history.Page(123, Group.Friends,0).Count == 0);
        history.Flush(); Check(Directory.GetFiles(dir).Length == 0);
        history.Add(123,new(a,true,86399000)); history.Add(123,new(a,false,86401000));
        history.Add(123,new(b,true,86402000)); history.Add(456,new(a,true,12));
        history.Flush();
        var row=history.Page(123,Group.Friends,0)[0];
        Check(row.Login==86399000 && row.Logout==86401000);
        Check(history.Page(123,Group.Friends,0).Count==2 && history.Page(456,Group.Friends,0)[0].Login==12);
        Check(history.Page(123,Group.LS,0).Count==0);
    }
    using (var ledger = new Ledger(Path.Combine(dir,"000000000000007B.sqlite")))
    {
        ledger.Save([new(a,false,86401000),new(a,false,86400000)]);
        Check(ledger.Page(Group.Friends,0)[0].Logout==86401000);
        var batch=Enumerable.Range(0,45).Select(i=>new Change(new(Group.FC,"Person "+i,1),true,86400000));
        ledger.Save(batch);
        Check(ledger.Page(Group.FC,0).Count==31 && ledger.Page(Group.FC,1).Count==15);
    }
    var configFile=Path.Combine(dir,"settings.json");
    using (var store=new ConfigurationStore(configFile))
    {
        store.Flush(); var initial=store.Writes;
        for(int i=0;i<10;i++) store.Flush();
        Check(store.Writes==initial);
        store.Edit(c=>c.Enabled[0]=false); store.Edit(c=>c.Enabled[0]=true); store.Flush();
        Check(store.Writes==initial);
        foreach(var s in new[]{"ja","de","fr","en","ko"}) {store.Edit(c=>c.Language=s);store.Flush();}
        Check(Directory.GetFiles(dir,"settings.json.bak.*").Length==3);
    }
    File.WriteAllText(configFile,"broken");
    using(var recovered=new ConfigurationStore(configFile)) Check(recovered.Value.Language=="en" && recovered.Notice=="ConfigRecovered");
    using(var failing=new ConfigurationStore(Path.Combine(dir,"failure.json"),fault:_=>throw new IOException()))
    { for(int i=0;i<10;i++) failing.Flush(); Check(failing.Attempts==3); }
    Console.WriteLine("Passed roster transitions, four FC languages, SQLite persistence, owner and world isolation, paging, UTC midnight, retries and backup recovery.");
}
finally { Directory.Delete(dir, true); }
