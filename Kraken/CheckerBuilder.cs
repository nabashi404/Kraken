using Kraken.Models;
using Newtonsoft.Json;
using Spectre.Console;
using System.Net;
using System.Text.RegularExpressions;
using Yove.Proxy;

namespace Kraken;

internal class CheckerBuilder
{
    private readonly string _configFile;
    private readonly string _wordlistFile;
    private readonly IEnumerable<string> _proxies;
    private readonly ProxyType _proxyType;
    private readonly int _skip;
    private readonly int _bots;
    private readonly bool _verbose;
    private readonly Dictionary<string, Func<BotInput, InputRule, bool>> _checkInputRuleFunctions;

    public CheckerBuilder(string configFile, string wordlistFile, IEnumerable<string> proxies, ProxyType proxyType, int skip, int bots, bool verbose)
    {
        _configFile = configFile;
        _wordlistFile = wordlistFile;
        _proxies = proxies;
        _proxyType = proxyType;
        _skip = skip;
        _bots = bots;
        _verbose = verbose;
        _checkInputRuleFunctions = new Dictionary<string, Func<BotInput, InputRule, bool>>(StringComparer.OrdinalIgnoreCase)
        {
            { "input", CheckInputRule },
            { "input.user", CheckInputUsernameRule },
            { "input.pass", CheckInputPasswordRule },
            { "input.username", CheckInputUsernameRule },
            { "input.password", CheckInputPasswordRule }
        };
    }

    public async Task<Checker> BuildAsync()
    {
        var krakenSettings = JsonConvert.DeserializeObject<KrakenSettings>(File.ReadAllText("settings.json"));

        var loliScriptManager = new LoliScriptManager();

        (var configSettings, var blocks) = loliScriptManager.Build(_configFile);

        if (string.IsNullOrEmpty(configSettings.Name))
        {
            configSettings.Name = Path.GetFileNameWithoutExtension(_configFile);
        }

        if (!string.IsNullOrEmpty(configSettings.AdditionalInfo))
        {
            AnsiConsole.MarkupLine(configSettings.AdditionalInfo);
        }

        if (configSettings.CustomInputs.Any())
        {
            AnsiConsole.Write(new Rule("[darkorange]Custom input[/]").RuleStyle("grey").LeftJustified());

            foreach (var customInput in configSettings.CustomInputs)
            {
                customInput.Value = AnsiConsole.Ask<string>($"{customInput.Description}:");
            }
        }

        var botInputs = File.ReadAllLines(_wordlistFile).Where(w => !string.IsNullOrEmpty(w)).Select(w => new BotInput(w));

        if (configSettings.InputRules.Any())
        {
            botInputs = botInputs.Where(b => configSettings.InputRules.All(i => _checkInputRuleFunctions[i.Name].Invoke(b, i)));
        }

        var httpClient = new HttpClient(BuildHttpClientHandler())
        { 
            Timeout = TimeSpan.FromSeconds(15)
        };

        var useProxy = _proxies.Any();

        var proxyHttpClients = new List<ProxyHttpClient>();

        if (useProxy)
        {
            foreach (var proxy in _proxies)
            {
                var proxyClient = BuildProxy(proxy, _proxyType);
                proxyHttpClients.Add(new ProxyHttpClient(BuildHttpClientHandler(proxyClient), proxyClient)
                { 
                    Timeout = TimeSpan.FromSeconds(15) 
                });
            }
        }
        else
        {
            proxyHttpClients.Add(new ProxyHttpClient(BuildHttpClientHandler())
            { 
                Timeout = TimeSpan.FromSeconds(15) 
            });
        }

        var proxyHttpClientManager = new ProxyHttpClientManager(proxyHttpClients);

        var parallelOptions = new ParallelOptions()
        {
            MaxDegreeOfParallelism = _bots
        };

        var record = GetRecord(configSettings.Name);

        Directory.CreateDirectory(Path.Combine(krakenSettings.OutputDirectory, configSettings.Name));

        return new Checker(configSettings, blocks, botInputs, httpClient, proxyHttpClientManager, useProxy, _skip, parallelOptions, _verbose, krakenSettings, record);
    }

    private bool CheckInputRule(BotInput botInput, InputRule inputRule) => Regex.IsMatch(botInput.ToString(), inputRule.Regex);

    private bool CheckInputUsernameRule(BotInput botInput, InputRule inputRule) => Regex.IsMatch(botInput.Combo.Username, inputRule.Regex);

    private bool CheckInputPasswordRule(BotInput botInput, InputRule inputRule) => Regex.IsMatch(botInput.Combo.Password, inputRule.Regex);

    private static Proxy BuildProxy(string proxy, ProxyType proxyType)
    {
        var test = new WebProxy();


        var proxySplit = proxy.Split(':');

        var proxyClient = new Proxy(proxySplit[0], int.Parse(proxySplit[1]), proxyType);

        if (proxySplit.Length == 4)
        {
            proxyClient.Credentials = new NetworkCredential(proxySplit[2], proxySplit[3]);
        }

        return proxyClient;
    }

    private static HttpClientHandler BuildHttpClientHandler(Proxy? proxy = null) => new()
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
        Proxy = proxy,
        UseCookies = false
    };

    private Record GetRecord(string configName)
    {
        using var database = new LiteDB.LiteDatabase("Kraken.db");

        var collection = database.GetCollection<Record>("records");

        var record = collection.FindOne(r => r.ConfigName == configName && r.WordlistLocation == _wordlistFile);

        if (record is null)
        {
            record = new Record()
            {
                ConfigName = configName,
                WordlistLocation = _wordlistFile,
                Progress = 0
            };

            collection.Insert(record);
        }

        return record;
    }
}