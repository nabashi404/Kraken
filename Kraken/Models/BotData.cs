using Kraken.Enums;
using Microsoft.Playwright;
using System.Net;

namespace Kraken.Models;

internal class BotData(KrakenSettings krakenSettings, BotInput input, HttpClient httpClient, ProxyHttpClient proxyHttpClient, IPlaywright playwright)
{
    public KrakenSettings KrakenSettings { get; } = krakenSettings;
    public BotInput Input { get; } = input;
    public HttpClient HttpClient { get; } = httpClient;
    public ProxyHttpClient ProxyHttpClient { get; } = proxyHttpClient;
    public IPlaywright Playwright { get; } = playwright;
    public BotStatus Status { get; set; } = BotStatus.None;
    public IEnumerable<KeyValuePair<string, string>> Headers { get; set; } = Array.Empty<KeyValuePair<string, string>>();
    public CookieContainer CookieContainer { get; } = new CookieContainer();
    public Dictionary<string, string> Variables { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Captures { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public bool UseProxy { get; set; }

    private readonly Dictionary<string, object> _objects = new Dictionary<string, object>();

    public void SetObject(string name, object element) => _objects[name] = element;

    public T TryGetObject<T>(string name) where T : class => _objects.ContainsKey(name) && _objects[name] is T t ? t : null;
}