using Kraken.Models;
using Kraken.Models.Blocks;
using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace Kraken.Blocks;

internal class BlockBrowserAction : Block
{
    private readonly BrowserAction _browserAction;
    private readonly Dictionary<string, Func<IBrowser, BotData, Task>> _browserActionFunction;

    public BlockBrowserAction(BrowserAction browserAction)
    {
        _browserAction = browserAction;
        _browserActionFunction = new Dictionary<string, Func<IBrowser, BotData, Task>>(StringComparer.OrdinalIgnoreCase)
        {

            { "clearCookies", ClearCookiesBrowserAsync },
            { "close", CloseBrowserAsync },
            { "getCookies", GetCookiesBrowserAsync },
            { "setCookies", SetCookiesBrowserAsync }
        };
    }

    public override async Task RunAsync(BotData botData)
    {
        if (_browserAction.Action.Equals("open", StringComparison.OrdinalIgnoreCase))
        {
            await OpenBrowserAsync(botData);
        }
        else
        {
            var browser = botData.TryGetObject<IBrowser>("playwrightBrowser");

            if (browser is null)
            {
                throw new ArgumentNullException();
            }

            await _browserActionFunction[_browserAction.Action].Invoke(browser, botData);
        }
    }

    private static async Task<IBrowser> BuildBrowserAsync(BotData botData)
    {
        var proxy = botData.UseProxy ? BuildProxy(botData.ProxyHttpClient) : null;

        var launchOptions = new BrowserTypeLaunchOptions()
        { 
            Headless = botData.KrakenSettings.Browser.Headless, 
            Proxy = proxy, 
            SlowMo = botData.KrakenSettings.Browser.SlowMo, 
            Timeout = botData.KrakenSettings.Browser.Timeout 
        };

        return botData.KrakenSettings.Browser.BrowserType switch
        {
            string value when value.Equals("chromium", StringComparison.OrdinalIgnoreCase) => await botData.Playwright.Chromium.LaunchAsync(launchOptions),
            string value when value.Equals("firefox", StringComparison.OrdinalIgnoreCase) => await botData.Playwright.Firefox.LaunchAsync(launchOptions),
            string value when value.Equals("webkit", StringComparison.OrdinalIgnoreCase) => await botData.Playwright.Webkit.LaunchAsync(launchOptions),
            _ => await botData.Playwright.Chromium.LaunchAsync(launchOptions)
        };
    }

    private static Microsoft.Playwright.Proxy? BuildProxy(ProxyHttpClient proxyHttpClient)
    {
        if (proxyHttpClient.Proxy is null)
        {
            return null;
        }

        return new Microsoft.Playwright.Proxy()
        {
            Server = $"HTTP://{proxyHttpClient.Proxy}",
            Username = proxyHttpClient.Proxy.Username,
            Password = proxyHttpClient.Proxy.Password
        };
    }

    private static async Task ClearCookiesBrowserAsync(IBrowser browser, BotData botData) => await browser.Contexts[0].ClearCookiesAsync();

    private static async Task CloseBrowserAsync(IBrowser browser, BotData botData) => await browser.DisposeAsync();

    private static async Task GetCookiesBrowserAsync(IBrowser browser, BotData botData)
    {
        foreach (var cookie in await browser.Contexts[0].CookiesAsync())
        {
            botData.CookieContainer.Add(new System.Net.Cookie(cookie.Name, cookie.Value, cookie.Path, cookie.Domain));
        }
    }

    private static async Task OpenBrowserAsync(BotData botData)
    {
        var newBrowser = await BuildBrowserAsync(botData);
        var newPage = await newBrowser.NewPageAsync();

        await newPage.RouteAsync("**/*", (route) => {

            if (Regex.IsMatch(route.Request.ResourceType, botData.KrakenSettings.Browser.ResourceTypeToMatch))
            {
                route.ContinueAsync();
            }
            else
            {
                route.AbortAsync();
            }
        });

        botData.SetObject("playwrightBrowser", newBrowser);
        botData.SetObject("playwrightPage", newPage);
    }

    private static async Task SetCookiesBrowserAsync(IBrowser browser, BotData botData) => await browser.Contexts[0].AddCookiesAsync(botData.CookieContainer.GetAllCookies().Select(c => new Cookie() { Name = c.Name, Value = c.Value, Path = c.Path, Domain = c.Domain }));
}
