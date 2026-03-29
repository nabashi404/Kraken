using System.Net;
using Yove.Proxy;

namespace Kraken.Models;

internal class Proxy(string host, int port, ProxyType type) : ProxyClient(host, port, type)
{
    public new ICredentials Credentials 
    {
        set
        {
            var uri = new Uri($"{Type}://{Host}:{Port}");
            Username = value.GetCredential(uri, uri.Scheme).UserName;
            Password = value.GetCredential(uri, uri.Scheme).Password;
            base.Credentials = value;
        }
    }

    public string Host { get; } = host;
    public string Port { get; } = port.ToString();
    public string Type { get; } = type.ToString();
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsValid { get; set; } = true;

    public override string ToString()
    {
        return string.Join(':', Host, Port);
    }
}
