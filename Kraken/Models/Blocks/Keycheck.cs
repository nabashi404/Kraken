namespace Kraken.Models.Blocks;

internal class Keycheck
{
    public List<Keychain> Keychains { get; set; } = new List<Keychain>();
    public bool BanOnToCheck { get; set; } = true;
}
