using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Asks one question to several AI models and shows the answers side by side.</summary>
public class PromptExplorer(AiCollector collector, Cache cache)
{
    public record Input([Required, StringLength(500)] string Prompt, [MinLength(1), MaxLength(4)] string[]? Models = null, [StringLength(250)] string? HighlightBrand = null, bool WebSearch = true, [StringLength(2, MinimumLength = 2)] string? WebSearchCountryCode = null, bool Progressive = false);
    public record Link(string Url, string Domain, string? Title, bool MatchedBrand);
    public record Answer(string Status, string Model, string? ModelName, string Text, Link[] Citations, string[] FanOutQueries, bool? BrandMentioned, int? OutputTokens, bool WebSearch, string? WebSearchCountryCode);
    public record Failed(string Status, string Model, string ErrorCode, string Message);
    public static readonly string[] Models = ["chat_gpt", "claude", "gemini", "perplexity"];
    static string Label(string model) => model switch { "chat_gpt" => "ChatGPT", "claude" => "Claude", "gemini" => "Gemini", _ => "Perplexity" };

    [Rpc("ai-search/explorePrompt")]
    public async Task<object> Explore(Ctx ctx, Input input)
    {
        CostScope.Current = ctx;
        var models = (input.Models ?? ["chat_gpt"]).Distinct().ToArray();
        if (models.Except(Models).Any()) throw AppError.Invalid("Unknown AI model");
        if (input.WebSearchCountryCode is { } code && !AiEngines.IsCountry(code)) throw AppError.Invalid("Unknown country");
        var brand = input.HighlightBrand?.Trim() is { Length: > 0 } b ? b : null;
        var results = await Task.WhenAll(models.Select(m => One(ctx, input, m, brand)));
        // The page reads the answers of a multi-model question under another name.
        return input.Progressive && models.Length > 1 ? new { prompt = input.Prompt, highlightBrand = brand, answers = results } : new { prompt = input.Prompt, highlightBrand = brand, results, fetchedAt = Clock.NowIso() };
    }

    async Task<object> One(Ctx ctx, Input input, string model, string? brand)
    {
        try
        {
            var country = input.WebSearch && model != "gemini" ? input.WebSearchCountryCode : null;
            if (country is not null && !AiEngines.Answers(model, country))
                return new Failed("error", model, "UNSUPPORTED_COUNTRY", $"{Label(model)} doesn’t support {new RegionInfo(country).EnglishName} as a search country. Select “No country preference” above, then run again to include {Label(model)}.");
            var key = Cache.Key("prompt-answer", new { ctx.ProjectId, model, name = await collector.LatestModel(model), prompt = string.Join(' ', input.Prompt.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), input.WebSearch, country });
            var answer = await cache.GetOrSet(key, TimeSpan.FromDays(7), () => Ask(input, model, country));
            var citations = answer.Citations.Select(c => c with { MatchedBrand = brand is not null && $"{c.Url} {c.Title}".Contains(brand, StringComparison.OrdinalIgnoreCase) }).ToArray();
            return answer with { Citations = citations, BrandMentioned = brand is null ? null : citations.Any(c => c.MatchedBrand) || Named(brand).IsMatch(answer.Text) };
        }
        catch (AppError e) when (e.Code is not ("INSUFFICIENT_CREDITS" or "AI_SEARCH_BILLING_ISSUE" or "BACKLINKS_BILLING_ISSUE" or "DATAFORSEO_AUTH_FAILED" or "AUTH_CONFIG_MISSING"))
        {
            return new Failed("error", model, "UPSTREAM_ERROR", "This model is temporarily unavailable. Please try again.");
        }
    }

    async Task<Answer> Ask(Input input, string model, string? country)
    {
        var raw = await collector.Model(model, input.Prompt, input.WebSearch, country);
        // Models sometimes skip the search they were asked for; one more try usually gets it.
        if (input.WebSearch && raw?["web_search"].Flag() != true)
            try { if (await collector.Model(model, input.Prompt, true, country) is { } again && again["web_search"].Flag() == true) raw = again; } catch (AppError) { }
        var sections = AiAnswer.Sections(raw).ToList();
        var links = sections.SelectMany(s => s["annotations"].List()).Select(a => (Uri: Uri.TryCreate(a["url"].Text(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u : null, Title: a["title"].Text())).Where(l => l.Uri is not null)
            .DistinctBy(l => l.Uri!.AbsoluteUri).Take(25).Select(l => new Link(l.Uri!.AbsoluteUri, Targets.WithoutWww(l.Uri.IdnHost), l.Title, false)).ToArray();
        return new("success", model, raw?["model_name"].Text(), string.Join("\n\n", sections.Select(s => s["text"].Text()).Where(t => !string.IsNullOrEmpty(t))).Trim(), links,
            raw?["fan_out_queries"].List().Select(q => q.Text()).OfType<string>().Take(20).ToArray() ?? [], null, raw?["output_tokens"].Int(), raw?["web_search"].Flag() ?? false, country);
    }

    static Regex Named(string brand)
    {
        static bool Word(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';
        var (before, after) = (Word(brand[0]) ? @"\b" : $"(?<!{Regex.Escape(brand[..1])})", Word(brand[^1]) ? @"\b" : $"(?!{Regex.Escape(brand[^1..])})");
        return new(before + Regex.Escape(brand) + after, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
