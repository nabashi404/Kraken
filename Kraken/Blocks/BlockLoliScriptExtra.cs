using Kraken.Models;
using Kraken.Models.Blocks;

namespace Kraken.Blocks;

internal class BlockLoliScriptExtra : Block
{
    private readonly LoliScriptExtra _loliScriptExtra;
    private readonly Dictionary<string, Action<BotData>> _setFunctions;

    public BlockLoliScriptExtra(LoliScriptExtra loliScriptExtra)
    {
        _loliScriptExtra = loliScriptExtra;
        _setFunctions = new Dictionary<string, Action<BotData>>(StringComparer.OrdinalIgnoreCase)
        {
            { "setCap", SetCapture },
            { "useProxy", SetUseProxy },
            { "setVar", SetVariable },
        };
    }

    public override Task RunAsync(BotData botData)
    {
        _setFunctions[_loliScriptExtra.Action].Invoke(botData);

        return Task.CompletedTask;
    }

    private void SetCapture(BotData botData)
    {
        botData.Captures[_loliScriptExtra.Name] = _loliScriptExtra.Value;
    }

    private void SetUseProxy(BotData botData)
    {
        botData.UseProxy = _loliScriptExtra.UseProxy;
    }

    private void SetVariable(BotData botData)
    {
        botData.Variables[_loliScriptExtra.Name] = _loliScriptExtra.Value;
    }
}
