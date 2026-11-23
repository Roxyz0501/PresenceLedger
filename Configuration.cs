namespace PresenceLedger;

internal sealed class Configuration
{
    public int Version { get; set; } = 1;
    public string? Language { get; set; }
    public bool[] Enabled { get; set; } = [true, true, true, true];
}
