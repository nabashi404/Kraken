using Kraken.Models;
using Kraken.Models.Blocks;
using Microsoft.Playwright;

namespace Kraken.Blocks;

internal class BlockPageAction : Block
{
    private readonly PageAction _pageAction;
    private readonly Dictionary<string, Func<IPage, BotData, Task>> _pageActionFunction;

    public BlockPageAction(PageAction pageAction)
    {
        _pageAction = pageAction;
        _pageActionFunction = new Dictionary<string, Func<IPage, BotData, Task>>(StringComparer.OrdinalIgnoreCase)
        {
            { "click", ClickPageAsync },
            { "getContent", GetContentPageAsync },
            { "goTo", GotoPageAsync },
            { "pressKey", PressKeyPageAsync },
            { "reload", ReloadPageAsync },
            { "type", TypePageAsync },
            { "waitForResponse", WaitForResponsePageAsync },
            { "waitForSelector", WaitForSelectorPageAsync },
            { "waitForTimeout", WaitForTimeoutPageAsync }
        };
    }

    public override async Task RunAsync(BotData botData)
    {
        var page = botData.TryGetObject<IPage>("playwrightPage");

        if (page is null)
        {
            throw new ArgumentNullException();
        }

        await _pageActionFunction[_pageAction.Action].Invoke(page, botData);
    }

    public async Task ClickPageAsync(IPage page, BotData botData) => await page.ClickAsync(_pageAction.Selector);

    public static async Task GetContentPageAsync(IPage page, BotData botData) => botData.Variables["data.source"] = await page.ContentAsync();

    public async Task GotoPageAsync(IPage page, BotData botData) => await page.GotoAsync(_pageAction.Url);

    public async Task PressKeyPageAsync(IPage page, BotData botData) => await page.Keyboard.PressAsync(_pageAction.Key);

    public static async Task ReloadPageAsync(IPage page, BotData botData) => await page.ReloadAsync();

    public async Task TypePageAsync(IPage page, BotData botData) => await page.TypeAsync(_pageAction.Selector, _pageAction.Text, new PageTypeOptions() { Delay = _pageAction.Delay});

    public async Task WaitForResponsePageAsync(IPage page, BotData botData)
    {
        var response = await page.WaitForResponseAsync(_pageAction.Url);
        botData.Variables["data.address"] = response.Url;
        botData.Variables["data.statusCode"] = response.Status.ToString();
        botData.Headers = response.Headers.ToArray();
        botData.Variables["data.source"] = await response.TextAsync();
    }

    public async Task WaitForSelectorPageAsync(IPage page, BotData botData) => await page.WaitForSelectorAsync(_pageAction.Selector);

    public async Task WaitForTimeoutPageAsync(IPage page, BotData botData) => await page.WaitForTimeoutAsync(_pageAction.Timeout);
}
