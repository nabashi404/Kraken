namespace Kraken.Models;

internal class BrowserSettings
{
    public string BrowserType { get; set; } = "chromium";
    public string ResourceTypeToMatch { get; set; } = "document|stylesheet|image|media|font|script|texttrack|xhr|fetch|eventsource|websocket|manifest|other";
    public bool Headless { get; set; } = true;
    public int SlowMo { get; set; } = 0;
    public int Timeout { get; set; } = 30000;
}

internal class KrakenSettings
{
    public BrowserSettings Browser { get; set; } = new BrowserSettings();
    public string OutputSeparator { get; set; } = " | ";
    public string OutputDirectory { get; set; } = "results";
}
