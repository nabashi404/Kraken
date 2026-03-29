using Kraken.Enums;

namespace Kraken;

internal class ConsoleManager(Checker checker)
{
    private readonly Checker _checker = checker;

    public async Task StartListeningKeysAsync()
    {
        while (_checker.Status == CheckerStatus.Idle)
        {
            await Task.Delay(100);
        }

        while (_checker.Status != CheckerStatus.Done)
        {
            var key = Console.ReadKey(true).Key;

            switch (key)
            {
                case ConsoleKey.E:
                    Environment.Exit(0);
                    break;
            }
        }
    }
}
