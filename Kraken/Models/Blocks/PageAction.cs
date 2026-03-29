namespace Kraken.Models.Blocks;

internal class PageAction
{
    public string Action { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Selector { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int Delay { get; set; } = 0;
    public int Timeout { get; set; } = 0;
}
