using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

public record WikiInterest(string Title, string Url, List<MonthVolume> Months);

/// <summary>How often the Wikipedia article about a topic is read. Interest in a topic, never search volume.</summary>
[Service(ServiceLifetime.Singleton)]
public class Wikipedia(Suggest polite, Cache cache)
{
    record Kept(WikiInterest? Found);

    public async Task<WikiInterest?> Interest(string topic, string language, CancellationToken stop = default)
    {
        var wiki = language.Split('-')[0].ToLowerInvariant();
        if (wiki.Length is < 2 or > 3 || !wiki.All(char.IsAsciiLetterLower)) return null;
        var key = Cache.Public("wikipedia", new { topic, wiki });
        if (await cache.Get<Kept>(key) is { } kept) return kept.Found;

        var search = await polite.Fetch("wikimedia", $"https://{wiki}.wikipedia.org/w/api.php?action=opensearch&search={Uri.EscapeDataString(topic)}&limit=5&namespace=0&format=json", stop);
        if (search is null) return null;
        var found = Json.Read<JsonArray>(search.Body);
        // Only an article with exactly this name: a near match is usually a different subject.
        var at = (found?[1] as JsonArray)?.Select(t => (string?)t).ToList().FindIndex(t => KeywordData.Normalize(t ?? "") == KeywordData.Normalize(topic)) ?? -1;
        WikiInterest? interest = null;
        if (at >= 0)
        {
            var title = (string)found![1]![at]!;
            var month = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            var views = await polite.Fetch("wikimedia", $"https://wikimedia.org/api/rest_v1/metrics/pageviews/per-article/{wiki}.wikipedia/all-access/user/{Uri.EscapeDataString(title.Replace(' ', '_'))}/monthly/{month.AddMonths(-12):yyyyMMdd}00/{month.AddDays(-1):yyyyMMdd}00", stop);
            if (views is null) return null;
            var months = (views.Body == "" ? null : Json.Read<JsonNode>(views.Body)?["items"]).List()
                .Select(i => (At: i["timestamp"].Text() ?? "", Views: i["views"].Int()))
                .Where(i => i.At.Length >= 6 && i.Views is not null)
                .Select(i => new MonthVolume(int.Parse(i.At[..4]), int.Parse(i.At[4..6]), i.Views!.Value)).ToList();
            if (months.Count > 0) interest = new(title, $"https://{wiki}.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}", months);
        }
        await cache.Set(key, new Kept(interest), TimeSpan.FromDays(14));
        return interest;
    }
}
