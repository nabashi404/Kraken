namespace Kraken.Models;

internal class ProxyHttpClient(HttpClientHandler httpClientHandler, Proxy? proxy = null) : HttpClient(httpClientHandler)
{
    public Proxy? Proxy { get; } = proxy;
    public bool IsValid { get; set; } = true;
}
