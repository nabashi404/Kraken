using Kraken.Models;

namespace Kraken;

internal class ProxyHttpClientManager(IEnumerable<ProxyHttpClient> proxyHttpClients)
{
    private readonly IEnumerable<ProxyHttpClient> _proxyHttpClients = proxyHttpClients;
    private readonly Random _random = new();

    public async Task StartValidProxyHttpClientsAsync()
    {
        var periodicTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));

        while (true)
        {
            if (_proxyHttpClients.Any(p => p.IsValid))
            {
                await periodicTimer.WaitForNextTickAsync();
            }
            else
            {
                foreach (var proxyHttpClient in _proxyHttpClients)
                {
                    proxyHttpClient.IsValid = true;
                }
            }
        }
    }

    public ProxyHttpClient GetRandomProxyHttpClient()
    {
        var proxyHttpClients = _proxyHttpClients.Where(p => p.IsValid);

        if (proxyHttpClients.Any())
        {
            return proxyHttpClients.ElementAt(_random.Next(proxyHttpClients.Count()));
        }

        return _proxyHttpClients.ElementAt(_random.Next(_proxyHttpClients.Count()));
    }
}
