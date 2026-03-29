namespace Kraken.Models.Blocks;

internal class Keychain
{
    public string Status { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
    public List<Key> Keys { get; set; } = [];
}
