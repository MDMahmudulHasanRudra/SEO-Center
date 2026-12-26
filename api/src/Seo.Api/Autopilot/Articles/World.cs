using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Articles;

/// <summary>The AI helper as the article writer uses it.</summary>
public interface IArticleModel
{
    bool Configured { get; }
    Task<T?> Ask<T>(string operation, string system, object input, JsonObject shape, int maxTokens, CancellationToken stop) where T : class;
}

/// <summary>What the article writer reads from outside: the website's own pages and what people type into search boxes.</summary>
public interface IArticleWorld
{
    Task<List<SitePage>> Pages(string website, int most);
    Task<List<string>> Typed(string query, string language, string country, CancellationToken stop);
}

[Service(As = typeof(IArticleModel))]
public class ArticleModel(OpenRouter router) : IArticleModel
{
    public bool Configured => router.Configured;
    public Task<T?> Ask<T>(string operation, string system, object input, JsonObject shape, int maxTokens, CancellationToken stop) where T : class =>
        router.Ask<T>(operation, system, input, shape, "low", maxTokens, stop);
}

[Service(As = typeof(IArticleWorld))]
public class ArticleWorld(SiteReader reader, Suggest suggest) : IArticleWorld
{
    public Task<List<SitePage>> Pages(string website, int most) => reader.Read(website, most);
    public async Task<List<string>> Typed(string query, string language, string country, CancellationToken stop) =>
        await suggest.Ask("google", query, language, country, stop) ?? await suggest.Ask("bing", query, language, country, stop) ?? [];
}
