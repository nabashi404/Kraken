using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using HtmlAgilityPack;
using Kraken.Models;
using Kraken.Models.Blocks;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace Kraken.Blocks;

internal class BlockExtractor : Block
{
    private readonly Extractor _extractor;
    private readonly Dictionary<string, Func<string, string>> _extractorFunctions;
    private readonly Dictionary<string, Func<IElement, string>> _getCssAttributeFunctions;
    private readonly Dictionary<string, Func<HtmlNode, string>> _getXPathAttributeFunctions;

    public BlockExtractor(Extractor extractor)
    {
        _extractor = extractor;
        _extractorFunctions = new Dictionary<string, Func<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "lr", LeftRightExtractor },
            { "json", JsonExtractor },
            { "css", CssExtractor },
            { "xpath", XPathExtractor },
            { "regex", RegexExtractor }
        };
        _getCssAttributeFunctions = new Dictionary<string, Func<IElement, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "innerHtml", CssAttributeInnerHtml },
            { "outerHtml", CssAttributeOuterHtml },
            { "innerText", CssAttributeInnerText }
        };
        _getXPathAttributeFunctions = new Dictionary<string, Func<HtmlNode, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "innerHtml", XPathAttributeInnerHtml },
            { "outerHtml", XPathAttributeOuterHtml },
            { "innerText", XPathAttributeInnerText }
        };
    }

    public override Task RunAsync(BotData botData)
    {
        var result = _extractorFunctions[_extractor.Type].Invoke(ReplaceValues(_extractor.Source, botData)).Trim();

        if (_extractor.Capture)
        {
            if (!string.IsNullOrEmpty(result))
            {
                botData.Captures[_extractor.Name] = _extractor.Prefix + result + _extractor.Suffix;
            }
        }
        else
        {
            botData.Variables[_extractor.Name] = _extractor.Prefix + result + _extractor.Suffix;
        }

        return Task.CompletedTask;
    }

    private string LeftRightExtractor(string source)
    {
        var indexOfBegin = source.IndexOf(_extractor.Left);

        if (indexOfBegin == -1)
        {
            return string.Empty;
        }

        source = source[(indexOfBegin + _extractor.Left.Length)..];

        var indexOfEnd = source.IndexOf(_extractor.Right);

        if (indexOfEnd == -1)
        {
            return string.Empty;
        }

        return source[..indexOfEnd];
    }

    private string JsonExtractor(string source)
    {
        var token = JObject.Parse(source).SelectToken(_extractor.Json);

        if (token is null)
        {
            return string.Empty;
        }

        return token.ToString();
    }

    private string CssExtractor(string source)
    {
        var htmlParser = new HtmlParser();

        using var document = htmlParser.ParseDocument(source);

        var element = document.QuerySelector(_extractor.Selector);

        if (element is null)
        {
            return string.Empty;
        }

        return _getCssAttributeFunctions.ContainsKey(_extractor.Attribute) ? _getCssAttributeFunctions[_extractor.Attribute].Invoke(element) : element.HasAttribute(_extractor.Attribute) ? element.GetAttribute(_extractor.Attribute) : string.Empty;
    }

    private string XPathExtractor(string source)
    {
        var htmlDocument = new HtmlDocument();
        
        htmlDocument.LoadHtml(source);
        
        var htmlNode = htmlDocument.DocumentNode.SelectSingleNode(_extractor.Selector);
        
        return _getXPathAttributeFunctions.ContainsKey(_extractor.Attribute) ? _getXPathAttributeFunctions[_extractor.Attribute].Invoke(htmlNode) : htmlNode.GetAttributeValue(_extractor.Attribute, string.Empty);
    }

    private static string CssAttributeInnerHtml(IElement element) => element.InnerHtml;

    private static string CssAttributeOuterHtml(IElement element) => element.OuterHtml;

    private static string CssAttributeInnerText(IElement element) => element.TextContent;

    private static string XPathAttributeInnerHtml(HtmlNode htmlNode) => htmlNode.InnerHtml;

    private static string XPathAttributeOuterHtml(HtmlNode htmlNode) => htmlNode.OuterHtml;

    private static string XPathAttributeInnerText(HtmlNode htmlNode) => htmlNode.InnerText;

    private string RegexExtractor(string source) => Regex.Match(source, _extractor.Regex).Groups[_extractor.Group].Value;
}
