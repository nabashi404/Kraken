using Kraken.Blocks;
using Kraken.Enums;
using Kraken.Models;
using Kraken.Models.Blocks;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace Kraken;

internal class LoliScriptManager
{
    private readonly Dictionary<string, Func<string, Block>> _buildBlockFunctions;

    public LoliScriptManager()
    {
        _buildBlockFunctions = new Dictionary<string, Func<string, Block>>(StringComparer.OrdinalIgnoreCase)
        {
            { "browser", BuildBlockBrowserAction },
            { "parse", BuildBlockExtractor },
            { "keycheck", BuildBlockKeycheck },
            { "page", BuildBlockPageAction },
            { "request", BuildBlockRequest }
        };
    }

    public (ConfigSettings, IEnumerable<Block>) Build(string configPath)
    {
        var lines = File.ReadAllLines(configPath).Where(l => !string.IsNullOrEmpty(l));

        var settings = new StringBuilder();

        var script = new List<string>();

        var isScript = false;

        foreach (var line in lines.First().Equals("[SETTINGS]", StringComparison.OrdinalIgnoreCase) ? lines.Skip(1) : lines)
        {
            if (line.Equals("[SCRIPT]"))
            {
                isScript = true;
            }
            else
            {
                var lineTrim = line.Trim();

                if (isScript)
                {
                    if (line.StartsWith(' '))
                    {
                        script[^1] += $" {lineTrim}";
                    }
                    else
                    {
                        script.Add(lineTrim);
                    }
                }
                else
                {
                    settings.Append(lineTrim);
                }
            }
        }

        var configSettings = string.IsNullOrEmpty(settings.ToString()) ? new ConfigSettings() : JsonConvert.DeserializeObject<ConfigSettings>(settings.ToString());

        var blocks = new List<Block>();

        foreach (var line in script)
        {
            var blockName = Regex.Match(line, "^[^ ]*").Value;

            if (line.StartsWith('!'))
            {
                continue;
            }

            if (_buildBlockFunctions.ContainsKey(blockName))
            {
                blocks.Add(_buildBlockFunctions[blockName].Invoke(line[blockName.Length..].TrimStart()));
            }
            else
            {
                if (blockName.Equals("SET", StringComparison.OrdinalIgnoreCase))
                {
                    blocks.Add(BuildBlockLoliScriptExtra(line[blockName.Length..].TrimStart()));
                }
            }
        }

        return (configSettings, blocks);
    }

    private BlockBrowserAction BuildBlockBrowserAction(string script)
    {
        var browserAction = new BrowserAction();

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "CLEARCOOKIES":
                    browserAction.Action = token;
                    break;
                case "CLOSE":
                    browserAction.Action = token;
                    break;
                case "GETCOOKIES":
                    browserAction.Action = token;
                    break;
                case "OPEN":
                    browserAction.Action = token;
                    break;
                case "SETCOOKIES":
                    browserAction.Action = token;
                    break;
            }
        }

        return new BlockBrowserAction(browserAction);
    }

    private BlockExtractor BuildBlockExtractor(string script)
    {
        var extractor = new Extractor
        {
            Source = GetToken(ref script, true)
        };

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "LR":
                    extractor.Type = token;
                    extractor.Left = GetToken(ref script, true);
                    extractor.Right = GetToken(ref script, true);
                    break;
                case "CSS":
                    extractor.Type = token;
                    extractor.Selector = GetToken(ref script, true);
                    extractor.Attribute = GetToken(ref script, true);
                    break;
                case "XPATH":
                    extractor.Type = token;
                    extractor.Selector = GetToken(ref script, true);
                    extractor.Attribute = GetToken(ref script, true);
                    break;
                case "JSON":
                    extractor.Type = token;
                    extractor.Json = GetToken(ref script, true);
                    break;
                case "REGEX":
                    extractor.Type = token;
                    extractor.Regex = GetToken(ref script, true);
                    extractor.Group = GetToken(ref script, true);
                    break;
                default:
                    if (token.Equals("->"))
                    {
                        extractor.Capture = GetToken(ref script).Equals("CAP", StringComparison.OrdinalIgnoreCase);
                        extractor.Name = GetToken(ref script, true);
                    }
                    break;
            }
        }

        return new BlockExtractor(extractor);
    }

    private BlockKeycheck BuildBlockKeycheck(string script)
    {
        var keycheck = new Keycheck();

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "KEYCHAIN":
                    keycheck.Keychains.Add(new Keychain
                    {
                        Status = GetToken(ref script),
                        Condition = GetToken(ref script)
                    });
                    break;
                case "KEY":
                    var item = GetToken(ref script, true);
                    if (script.StartsWith('"'))
                    {
                        keycheck.Keychains[^1].Keys.Add(new Key
                        {
                            Source = item,
                            Condition = GetToken(ref script, true),
                            Value = GetToken(ref script, true)
                        });
                    }
                    else
                    {
                        keycheck.Keychains[^1].Keys.Add(new Key
                        {
                            Source = "<data.source>",
                            Condition = "contains",
                            Value = item
                        });
                    }
                    break;
                default:
                    var tokenSplit = token.Split('=');
                    if (tokenSplit.Length == 2)
                    {
                        switch (tokenSplit[0].ToUpper())
                        {
                            case "BANONTOCHECK":
                                keycheck.BanOnToCheck = bool.Parse(tokenSplit[1]);
                                break;
                        }
                    }
                    break;
            }
        }

        return new BlockKeycheck(keycheck);
    }

    private BlockLoliScriptExtra BuildBlockLoliScriptExtra(string script)
    {
        var loliScriptExtra = new LoliScriptExtra();

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "CAP":
                    loliScriptExtra.Action = token;
                    loliScriptExtra.Name = GetToken(ref script, true);
                    loliScriptExtra.Value = GetToken(ref script, true);
                    break;
                case "USEPROXY":
                    loliScriptExtra.Action = token;
                    loliScriptExtra.UseProxy = bool.Parse(GetToken(ref script, true));
                    break;
                case "VAR":
                    loliScriptExtra.Action = token;
                    loliScriptExtra.Name = GetToken(ref script, true);
                    loliScriptExtra.Value = GetToken(ref script, true);
                    break;
            }
        }

        return new BlockLoliScriptExtra(loliScriptExtra);
    }

    private BlockPageAction BuildBlockPageAction(string script)
    {
        var pageAction = new PageAction();

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "CLICK":
                    pageAction.Action = token;
                    pageAction.Selector = GetToken(ref script, true);
                    break;
                case "DELAY":
                    pageAction.Delay = int.Parse(GetToken(ref script, true));
                    break;;
                case "GOTO":
                    pageAction.Action = token;
                    pageAction.Url = GetToken(ref script, true);
                    break;
                case "GETCONTENT":
                    pageAction.Action = token;
                    break;
                case "PRESSKEY":
                    pageAction.Action = token;
                    pageAction.Key = GetToken(ref script, true);
                    break;
                case "RELOAD":
                    pageAction.Action = token;
                    break;
                case "TYPE":
                    pageAction.Action = token;
                    pageAction.Selector = GetToken(ref script, true);
                    pageAction.Text = GetToken(ref script, true);
                    break;
                case "WAITFORRESPONSE":
                    pageAction.Action = token;
                    pageAction.Url = GetToken(ref script, true);
                    break;
                case "WAITFORSELECTOR":
                    pageAction.Action = token;
                    pageAction.Selector = GetToken(ref script, true);
                    break;
                case "WAITFORTIMEOUT":
                    pageAction.Action = token;
                    pageAction.Timeout = int.Parse(GetToken(ref script, true));
                    break;
            }
        }

        return new BlockPageAction(pageAction);
    }

    private BlockRequest BuildBlockRequest(string script)
    {
        var httpMethod = new HttpMethod(GetToken(ref script));

        var url = GetToken(ref script, true);

        var redirect = true;

        var loadContent = true;

        var type = RequestType.Standard;

        var contents = new List<string>();

        var contentType = "application/x-www-form-urlencoded";

        var headers = new Dictionary<string, string>();

        var cookies = new List<string>();

        while (!string.IsNullOrEmpty(script))
        {
            var token = GetToken(ref script);

            switch (token.ToUpper())
            {
                case "HEADER":
                    var header = GetToken(ref script, true);
                    var headerSplit = header.Split(": ");
                    if (headerSplit.Length == 2)
                    {
                        if (headerSplit[0].Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                        {
                            cookies.AddRange(headerSplit[1].Split("; "));
                        }
                        else
                        {
                            headers.Add(headerSplit[0], headerSplit[1]);
                        }
                    }
                    break;
                case "COOKIE":
                    var cookie = GetToken(ref script, true);
                    var cookieSplit = cookie.Split(": ");
                    if (cookieSplit.Length == 2)
                    {
                        cookies.Add(string.Join('=', cookieSplit));
                    }     
                    break;
                case "CONTENT":
                    contents.Add(GetToken(ref script, true));
                    break;
                case "STRINGCONTENT":
                    contents.Add(GetToken(ref script, true));
                    break;
                case "CONTENTTYPE":
                    contentType = GetToken(ref script, true).Split(';')[0];
                    break;
                case "MULTIPART":
                    type = RequestType.Multipart;
                    break;
                default:
                    var tokenSplit = token.Split('=');
                    if (tokenSplit.Length == 2)
                    {
                        if (bool.TryParse(tokenSplit[1], out var result))
                        {
                            switch (tokenSplit[0].ToUpper())
                            {
                                case "REDIRECT":
                                    redirect = result;
                                    break;
                                case "LOADCONTENT":
                                    loadContent = result;
                                    break;
                            }
                        }
                    }
                    break;
            }
        }

        var request = new Request(httpMethod, url, headers, string.Join(", ", cookies), type, contents, contentType, redirect, loadContent);

        return new BlockRequest(request);
    }

    private static string GetToken(ref string input, bool isLiteral = false)
    {
        var match = isLiteral ? Regex.Match(input, "\"(\\\\.|[^\\\"])*\"") : Regex.Match(input, "^[^ ]*");

        input = input[match.Value.Length..].TrimStart();

        return isLiteral ? match.Value.Trim('"') : match.Value;
    }
}
