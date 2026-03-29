using Kraken.Blocks;
using Kraken.Models;

namespace Kraken;

internal class Debugger(IEnumerable<Block> blocks, BotInput botInputs, HttpClient httpClient)
{
    private readonly IEnumerable<Block> _blocks = blocks;
    private readonly BotInput _botInput = botInputs;
    private readonly HttpClient _httpClient = httpClient;

    public async Task StartAsync()
    {
        /*var botData = new BotData(_botInput, _httpClient);

        foreach (var block in _blocks)
        {
            try
            {
                await block.Debug(botData);
            }
            catch (Exception error)
            {
                AnsiConsole.WriteException(error);
                botData.Status = BotStatus.Error;
            }

            if (botData.Status is not BotStatus.None and not BotStatus.Success)
            {
                break;
            }
        }

        Console.WriteLine($"===== DEBUGGER ENDED WITH STATUS: {botData.Status.ToString().ToUpper()} =====");

        Console.ResetColor();*/
    }
}