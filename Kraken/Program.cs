using CommandLine;
using Kraken.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Spectre.Console;
using Yove.Proxy;

namespace Kraken;

[Verb("run")]
internal class RunOptions
{
    [Option('c', "config", Required = true, HelpText = "Configuration file.")]
    public string ConfigFile { get; set; } = string.Empty;

    [Option('w', "wordlist", Required = true, HelpText = "File contains a list of words.")]
    public string WordlistFile { get; set; } = string.Empty;

    [Option('p', "proxies", HelpText = "File contains a list of proxy.")]
    public IEnumerable<string> Proxies { get; set; } = Array.Empty<string>();

    [Option('s', "skip", HelpText = "Number of lines to skip in the wordlist.")]
    public int Skip { get; set; } = -1;

    [Option('b', "bots", Default = 1, HelpText = "Number of bots.")]
    public int Bots { get; set; }

    [Option('v', "verbose", Default = false, HelpText = "Prints task errors.")]
    public bool Verbose { get; set; }
}

[Verb("playwright")]
internal class PlaywrightOptions
{
    [Option('i', "install", Default = false)]
    public bool Install { get; set; }
}

internal class Program
{
    private const string settingsFile = "settings.json";

    public static async Task Main(string[] args)
    {
        AnsiConsole.Write(new FigletText("Kraken")
                .LeftJustified()
                .Color(Color.Red));

        AnsiConsole.MarkupLine("BETA [silver]version[/]");

        await GenerateSettingsFile();

        await Parser.Default.ParseArguments<RunOptions, PlaywrightOptions>(args).MapResult(
            (RunOptions options) => Run(options),
            (PlaywrightOptions options) => InstallPlaywright(options),
            errors => Task.FromResult(0));

        //await Run(new RunOptions() { ConfigFile = "config.loli", WordlistFile = "combos.txt", Proxies = Array.Empty<string>(), Skip = 0, Bots = 1, Verbose = false });
    }

    private static async Task GenerateSettingsFile()
    {
        if (File.Exists(settingsFile))
        {
            return;
        }

        var krakenSettings = new KrakenSettings();

        using var streamWriter = new StreamWriter(settingsFile);

        await streamWriter.WriteAsync(JsonConvert.SerializeObject(krakenSettings, Formatting.Indented, new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        }));
    }

    private static Task InstallPlaywright(PlaywrightOptions playwrightOptions)
    {
        if (playwrightOptions.Install)
        {
            Console.WriteLine("install");
            Microsoft.Playwright.Program.Main(new string[] { "install" });
        }

        return Task.CompletedTask;
    }

    private static async Task Run(RunOptions runOptions)
    {
        var proxies = runOptions.Proxies.Any() ? File.ReadAllLines(runOptions.Proxies.First()).Where(p => !string.IsNullOrEmpty(p)) : Array.Empty<string>();

        var proxyType = runOptions.Proxies.Count() == 2 ? Enum.Parse<ProxyType>(runOptions.Proxies.ElementAt(1), true) : ProxyType.Http;

        var checker = await new CheckerBuilder(runOptions.ConfigFile, runOptions.WordlistFile, proxies, proxyType, runOptions.Skip, runOptions.Bots, runOptions.Verbose).BuildAsync();

        await checker.StartAsync();
    }
}