using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class BingWebmaster(Bing bing) : IIntegration
{
    public Integration Info { get; } = new("bing", "Bing Webmaster Tools", "data", 20,
        "Who links to your website and which searches show it on Bing.",
        ["Links to your website, with the words they use", "Searches, clicks and position on Bing"],
        Cost.Free, "Free from Microsoft. Covers only websites you have proven are yours. Bing does not list every link.",
        [
            new("Sign in to Bing Webmaster Tools and add your website. The quickest way is Import from Google Search Console.", "https://www.bing.com/webmasters", "Open Bing Webmaster Tools"),
            new("Press Settings (the gear, top right), then API Access. The first time, accept the terms."),
            new("Choose API Key, then Generate API Key. Copy it and paste it here."),
        ],
        [new("Bing:ApiKey", "Bing API key", Placeholder: "The key from API Access", Pattern: @"^\s*[A-Za-z0-9_-]{16,128}\s*$", PatternHelp: "A Bing API key is one long run of letters and numbers, without spaces.")]) { Rank = 5, Minutes = 5, KeyPage = "https://www.bing.com/webmasters" };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["Bing:ApiKey"] is not { } key) return Check.Bad("Paste your Bing API key first.");
        try
        {
            var sites = await bing.Sites(key, stop);
            var verified = sites.Count(s => s.Verified);
            if (sites.Count == 0) return Check.Good("Connected. 0 websites were found. Add your website in Bing Webmaster Tools to see its links and searches.");
            return Check.Good($"Connected. {sites.Count} website{(sites.Count == 1 ? " was" : "s were")} found, {verified} verified.");
        }
        catch (BingError e)
        {
            return Check.Bad(e.Message, e.Code == 3 ? "Copy the key again from Settings, API Access." : "Try again in a few minutes.");
        }
    }
}
