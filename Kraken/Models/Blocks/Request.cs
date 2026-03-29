using Kraken.Enums;

namespace Kraken.Models.Blocks;

internal class Request(HttpMethod method, string url, Dictionary<string, string> headers, string cookieHeader, RequestType type, IEnumerable<string> stringContents, string contentType, bool allowAutoRedirect, bool loadContent)
{
    public HttpMethod Method { get; } = method;
    public string Url { get; } = url;
    public Dictionary<string, string> Headers { get; } = headers;
    public string CookieHeader { get; } = cookieHeader;
    public RequestType Type { get; } = type;
    public IEnumerable<string> StringContents { get; } = stringContents;
    public string ContentType { get; } = contentType;
    public bool AllowAutoRedirect { get; } = allowAutoRedirect;
    public bool LoadContent { get; } = loadContent;
}
