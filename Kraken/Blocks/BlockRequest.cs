using Kraken.Enums;
using Kraken.Models;
using Kraken.Models.Blocks;
using System.Text;

namespace Kraken.Blocks;

internal class BlockRequest(Request request) : Block
{
    private readonly Request _request = request;

    public override async Task RunAsync(BotData botData)
    {
        var requestUri = new Uri(ReplaceValues(_request.Url, botData));

        using var requestMessage = new HttpRequestMessage(_request.Method, requestUri);

        foreach (var header in _request.Headers)
        {
            requestMessage.Headers.TryAddWithoutValidation(ReplaceValues(header.Key, botData), ReplaceValues(header.Value, botData));  
        }

        botData.CookieContainer.SetCookies(requestUri, ReplaceValues(_request.CookieHeader, botData));

        if (!string.IsNullOrEmpty(botData.CookieContainer.GetCookieHeader(requestUri)))
        {
            requestMessage.Headers.Add("Cookie", botData.CookieContainer.GetCookieHeader(requestUri));
        }

        if (_request.StringContents.Any())
        {
            switch (_request.Type)
            {
                case RequestType.Standard:
                    requestMessage.Content = new StringContent(ReplaceValues(_request.StringContents.First(), botData), Encoding.UTF8, _request.ContentType);
                    break;
                case RequestType.Multipart:
                    var multipartFormDataContent = new MultipartFormDataContent();
                    foreach (var content in _request.StringContents)
                    {
                        var contentSplit = ReplaceValues(content, botData).Split(':', StringSplitOptions.TrimEntries);
                        multipartFormDataContent.Add(new StringContent(contentSplit[1]), contentSplit[0]);
                    }
                    requestMessage.Content = multipartFormDataContent;
                    break;
            }
        }

        using var responseMessage = botData.UseProxy ? await botData.ProxyHttpClient.SendAsync(requestMessage) : await botData.HttpClient.SendAsync(requestMessage);

        if (responseMessage.Headers.TryGetValues("Set-Cookie", out var values))
        {
            botData.CookieContainer.SetCookies(responseMessage.RequestMessage.RequestUri, string.Join(", ", values));
        }

        if (responseMessage.Headers.Contains("Location") && _request.AllowAutoRedirect)
        {
            using var newHttpClient = new HttpClient(new HttpClientHandler()
            {
                CookieContainer = botData.CookieContainer,
                Proxy = botData.ProxyHttpClient.Proxy
            });

            using var redirecResponseMessage = await newHttpClient.GetAsync(responseMessage.Headers.Location.IsAbsoluteUri ? responseMessage.Headers.Location : new Uri(requestMessage.RequestUri.GetLeftPart(UriPartial.Authority) + responseMessage.Headers.Location));

            botData.Variables["data.address"] = redirecResponseMessage.RequestMessage.RequestUri.AbsoluteUri;
            botData.Variables["data.statusCode"] = ((int)redirecResponseMessage.StatusCode).ToString();
            botData.Headers = redirecResponseMessage.Headers.Select(h => new KeyValuePair<string, string>(h.Key, h.Value.First()));
            botData.Variables["data.source"] = _request.LoadContent ? await redirecResponseMessage.Content.ReadAsStringAsync() : string.Empty;
        }
        else
        {
            botData.Variables["data.address"] = responseMessage.RequestMessage.RequestUri.AbsoluteUri;
            botData.Variables["data.statusCode"] = ((int)responseMessage.StatusCode).ToString();
            botData.Headers = responseMessage.Headers.Select(h => new KeyValuePair<string, string>(h.Key, h.Value.First()));
            botData.Variables["data.source"] = _request.LoadContent ? await responseMessage.Content.ReadAsStringAsync() : string.Empty;
        }
    }
}