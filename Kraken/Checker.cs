using Kraken.Blocks;
using Kraken.Enums;
using Kraken.Models;
using LiteDB;
using Microsoft.Playwright;
using Spectre.Console;
using System.Text;

namespace Kraken;

internal class Checker(ConfigSettings configSettings, IEnumerable<Block> blocks, IEnumerable<BotInput> botInputs, HttpClient httpClient, ProxyHttpClientManager proxyHttpClientManager, bool useProxy, int skip, ParallelOptions parallelOptions, bool verbose, KrakenSettings krakenSettings, Record record)
{
    public CheckerStats Stats { get; } = new CheckerStats(botInputs.Count(), skip == -1 ? record.Progress : skip);

    private readonly ConfigSettings _configSettings = configSettings;
    private readonly IEnumerable<Block> _blocks = blocks;
    private readonly IEnumerable<BotInput> _botInputs = botInputs;
    private readonly HttpClient _httpClient = httpClient;
    private readonly ProxyHttpClientManager _proxyHttpClientManager = proxyHttpClientManager;
    private readonly bool _useProxy = useProxy;
    private readonly int _skip = skip;
    private readonly ParallelOptions _parallelOptions = parallelOptions;
    private readonly bool _verbose = verbose;
    private readonly KrakenSettings _krakenSettings = krakenSettings;
    private readonly Record _record = record;
    private readonly IEnumerable<BotStatus> _validStatuses = [BotStatus.None, BotStatus.Success, BotStatus.Free, BotStatus.Expired, BotStatus.TwoFA];
    private readonly ReaderWriterLock _readerWriterLock = new ReaderWriterLock();
    private readonly List<CheckerOutput> _outputs = [];

    public CheckerStatus Status { get; private set; }

    public async Task StartAsync()
    {
        AnsiConsole.MarkupLine($"[grey]LOG:[/] started at {DateTime.Now}");

        _ = StartUpdatingConsoleCheckerStatsAsync();

        _ = StartCpmCalculatorAsync();

        _ = StartUpdatingRecordAsync();

        _ = _proxyHttpClientManager.StartValidProxyHttpClientsAsync();

        using var playwright = await Playwright.CreateAsync();

        await Parallel.ForEachAsync(_botInputs.Skip(_skip == -1 ? _record.Progress : _skip), _parallelOptions, async (input, _) =>
        {
            BotData botData = null;

            for (var attempts = 0; attempts < 8; attempts++)
            {
                var proxyHttpClient = _proxyHttpClientManager.GetRandomProxyHttpClient();

                botData = new BotData(_krakenSettings, input, _httpClient, proxyHttpClient, playwright)
                {
                    UseProxy = _useProxy
                };

                foreach (var customInput in _configSettings.CustomInputs)
                {
                    botData.Variables.Add(customInput.Name, customInput.Value);
                }

                foreach (var block in _blocks)
                {
                    try
                    {
                        await block.RunAsync(botData);
                    }
                    catch (HttpRequestException)
                    {
                        proxyHttpClient.IsValid = false;
                        botData.Status = BotStatus.Retry;
                    }
                    catch (Exception error)
                    {
                        if (error.Message.Contains("HttpClient.Timeout"))
                        {
                            proxyHttpClient.IsValid = false;
                            botData.Status = BotStatus.Retry;
                        }
                        else
                        {
                            if (_verbose)
                            {
                                AnsiConsole.WriteException(error);
                            }
                            botData.Status = BotStatus.Error;
                        }
                    }

                    if (botData.Status is not BotStatus.None and not BotStatus.Success)
                    {
                        break;
                    }
                }

                if (botData.TryGetObject<IBrowser>("playwrightBrowser") is not null)
                {
                    await botData.TryGetObject<IBrowser>("playwrightBrowser").DisposeAsync();
                }

                if (botData.Status == BotStatus.Retry)
                {
                    Stats.IncrementRetry();
                }
                else if (botData.Status == BotStatus.Ban)
                {
                    proxyHttpClient.IsValid = false;
                    Stats.IncrementBan();
                }
                else if (botData.Status == BotStatus.Error)
                {
                    Stats.IncrementError();
                }
                else
                {
                    break;
                }
            }

            if (botData.Status == BotStatus.Failure)
            {
                Stats.IncrementFailure();
            }
            else
            {
                if (_validStatuses.Contains(botData.Status))
                {
                    var outputPath = Path.Combine(_krakenSettings.OutputDirectory, _configSettings.Name, $"{botData.Status.ToString().ToLower()}.txt");
                    var output = OutputBuilder(botData);

                    await AppendOutputToFileAsync(outputPath, output);

                    switch (botData.Status)
                    {
                        case BotStatus.None:
                            AnsiConsole.MarkupLine($"NONE: {output}");
                            Stats.IncrementSuccess();
                            break;
                        case BotStatus.Success:
                            AnsiConsole.MarkupLine($"[green4]SUCCESS:[/] {output}");
                            Stats.IncrementSuccess();
                            break;
                        case BotStatus.Free:
                            AnsiConsole.MarkupLine($"[orange3]FREE:[/] {output}");
                            Stats.IncrementCustom();
                            break;
                        case BotStatus.Expired:
                            AnsiConsole.MarkupLine($"[orange3]EXPIRED:[/] {output}");
                            Stats.IncrementCustom();
                            break;
                        case BotStatus.TwoFA:
                            AnsiConsole.MarkupLine($"[orange3]TWOFA:[/] {output}");
                            Stats.IncrementCustom();
                            break;
                    }
                }
                else
                {
                    AnsiConsole.MarkupLine($"[cyan3]TOCHECK:[/] {input}");
                    Stats.IncrementToCheck();
                }
            }

            _outputs.Add(new CheckerOutput());

            Stats.IncrementChecked();
        });

        AnsiConsole.MarkupLine($"[grey]LOG:[/] completed at {DateTime.Now}");
    }

    private string OutputBuilder(BotData botData) => botData.Captures.Any() ? new StringBuilder().Append(botData.Input.ToString()).Append(_krakenSettings.OutputSeparator).AppendJoin(_krakenSettings.OutputSeparator, botData.Captures.Select(c => $"{c.Key} = {c.Value}")).ToString() : botData.Input.ToString();

    private async Task AppendOutputToFileAsync(string path, string content)
    {
        try
        {
            _readerWriterLock.AcquireWriterLock(int.MaxValue);
            using var streamWriter = File.AppendText(path);
            await streamWriter.WriteLineAsync(content);
        }
        finally
        {
            _readerWriterLock.ReleaseWriterLock();
        }
    }

    private async Task StartUpdatingConsoleCheckerStatsAsync()
    {
        var periodicTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));

        var checkerStats = new StringBuilder();

        while (true)
        {
            checkerStats
                .Append(Stats.Progress * 100 / Stats.WordlistLenght)
                .Append("% Success: ")
                .Append(Stats.Success)
                .Append(" Custom: ")
                .Append(Stats.Custom)
                .Append(" Failure: ")
                .Append(Stats.Failure)
                .Append(" ToCheck: ")
                .Append(Stats.ToCheck)
                .Append(" Retry: ")
                .Append(Stats.Retry)
                .Append(" Ban: ")
                .Append(Stats.Ban)
                .Append(" Error: ")
                .Append(Stats.Error)
                .Append(" | CPM ")
                .Append(Stats.Cpm);

            Console.Title = checkerStats.ToString();

            checkerStats.Clear();

            await periodicTimer.WaitForNextTickAsync();
        }
    }

    private async Task StartCpmCalculatorAsync()
    {
        var periodicTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));

        while (true)
        {
            var cpm = 0;

            var outputs = _outputs.OrderByDescending(o => o.DateTime);

            foreach (var output in outputs)
            {
                if ((DateTime.Now - output.DateTime).TotalSeconds > 60)
                {
                    break;
                }

                cpm++;
            }

            Stats.Cpm = cpm;

            await periodicTimer.WaitForNextTickAsync();
        }
    }

    private async Task StartUpdatingRecordAsync()
    {
        var periodicTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));

        using var database = new LiteDatabase("Kraken.db");

        var collection = database.GetCollection<Record>("records");

        while (true)
        {
            _record.Progress = Stats.Progress;

            collection.Update(_record);

            await periodicTimer.WaitForNextTickAsync();
        }
    }
}
