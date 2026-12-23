using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Seo.Api.Providers;

/// <summary>A web page as tidy Markdown: the writing and its links, without menus, scripts or hidden parts.</summary>
public static partial class PageMarkdown
{
    const string Noise = "script,style,noscript,template,svg,canvas,iframe,object,nav,aside,button,input,select,textarea,dialog,[hidden],[aria-hidden=true],[style*='display:none'],[style*='display: none']";
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"[ \t]+\n")] private static partial Regex Trailing();
    [GeneratedRegex(@"\n{3,}")] private static partial Regex Gaps();

    public static string From(string html, Uri address, bool mainOnly = true)
    {
        var document = new HtmlParser().ParseDocument(html);
        if (document.Body is not { } body) return "";
        if (Uri.TryCreate(address, document.QuerySelector("base[href]")?.GetAttribute("href"), out var based)) address = based;
        foreach (var element in body.QuerySelectorAll(Noise).ToList()) element.Remove();
        IElement root = body;
        if (mainOnly)
        {
            var articles = body.QuerySelectorAll("article");
            var main = body.QuerySelector("main,[role=main]") ?? (articles.Length == 1 ? articles[0] : null);
            // Some pages put an empty <main> beside the real content.
            if (main is not null && main.TextContent.Trim().Length > 200) root = main;
            else foreach (var element in body.QuerySelectorAll("header,footer").ToList()) element.Remove();
        }
        var text = new StringBuilder();
        Write(root, address, text, 0);
        return Gaps().Replace(Trailing().Replace(text.ToString(), "\n"), "\n\n").Trim();
    }

    static void Write(INode node, Uri address, StringBuilder text, int depth)
    {
        // Absurdly deep pages must not overflow the stack.
        if (depth > 200) return;
        foreach (var child in node.ChildNodes)
        {
            if (child is IText words)
            {
                var value = Spaces().Replace(words.Data, " ");
                if (text.Length == 0 || text[^1] is '\n' or ' ') value = value.TrimStart();
                text.Append(value);
                continue;
            }
            if (child is not IElement element) continue;
            switch (element.LocalName)
            {
                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                    text.Append("\n\n").Append('#', element.LocalName[1] - '0').Append(' ');
                    Write(element, address, text, depth + 1);
                    text.Append("\n\n");
                    break;
                case "br": text.Append('\n'); break;
                case "li": text.Append("\n- "); Write(element, address, text, depth + 1); break;
                case "tr": text.Append("\n| "); Write(element, address, text, depth + 1); break;
                case "td" or "th": Write(element, address, text, depth + 1); text.Append(" | "); break;
                case "pre": text.Append("\n\n```\n").Append(element.TextContent.Trim('\n')).Append("\n```\n\n"); break;
                case "img": text.Append(element.GetAttribute("alt")?.Trim()); break;
                case "a":
                    var inner = new StringBuilder();
                    Write(element, address, inner, depth + 1);
                    var label = Spaces().Replace(inner.ToString(), " ").Trim();
                    if (label == "") break;
                    var href = element.GetAttribute("href")?.Trim();
                    if (href is { Length: > 0 } && !href.StartsWith('#') && Uri.TryCreate(address, href, out var to) && to.Scheme is "http" or "https") text.Append('[').Append(label).Append("](").Append(to.AbsoluteUri.Replace("(", "%28").Replace(")", "%29")).Append(')');
                    else text.Append(label);
                    break;
                case "p" or "div" or "section" or "article" or "main" or "header" or "footer" or "ul" or "ol" or "table" or "blockquote" or "figure" or "form" or "dl" or "dt" or "dd":
                    text.Append("\n\n");
                    Write(element, address, text, depth + 1);
                    text.Append("\n\n");
                    break;
                default: Write(element, address, text, depth + 1); break;
            }
        }
    }
}
