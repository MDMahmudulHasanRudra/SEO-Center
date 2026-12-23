using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Finds cities and regions by name.</summary>
public partial class Places(KeywordData keywords)
{
    public record SearchInput([Required, MaxLength(100)] string Query, [Required, RegularExpression("^[A-Za-z]{2}$")] string CountryCode);
    public record CountryInput([Required, RegularExpression("^[A-Za-z]{2}$")] string CountryCode);

    static readonly Dictionary<string, Dictionary<string, string>> Regions =
        Json.Read<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", "regions.json")))!;
    [GeneratedRegex(@"\p{M}")] private static partial Regex Accents();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"[\s,]+")] private static partial Regex Separators();

    static string Fold(string text) => Spaces().Replace(Accents().Replace(text.Normalize(NormalizationForm.FormD), "").ToLowerInvariant(), " ").Trim();
    static int TypeRank(string type) => type switch { "City" => 0, "Municipality" => 1, "County" => 3, "Region" => 4, "DMA Region" => 6, _ => 9 };

    [Rpc("serp-locations/searchSerpLocations", Scope.User)]
    public async Task<List<SerpLocation>> Search(SearchInput input) => Rank(input.Query, await keywords.Places(input.CountryCode), input.CountryCode);

    [Rpc("serp-locations/prewarmSerpLocations", Scope.User)]
    public async Task<object> Prewarm(CountryInput input)
    {
        await keywords.Places(input.CountryCode);
        return new { Warmed = true };
    }

    public static List<SerpLocation> Rank(string query, IEnumerable<SerpLocation> places, string country)
    {
        // "Portland OR" means Oregon, but only after the first word: "La Crosse" is not Louisiana.
        var regions = Regions.GetValueOrDefault(country.ToLowerInvariant());
        var words = Separators().Split(Fold(query)).Where(w => w != "").Select((w, i) => i > 0 && regions?.GetValueOrDefault(w) is { } full ? Fold(full) : w).ToArray();
        if (words.Length == 0) return [];
        var phrase = string.Join(' ', words);
        return places.Select(place => (place, folded: Fold(place.LocationName)))
            .Where(x => words.All(x.folded.Contains))
            .OrderBy(x => x.folded.Split(',')[0].Trim() is var name && name == phrase ? 0 : name == words[0] ? 1 : name.StartsWith(words[0]) ? 2 : 3)
            .ThenBy(x => TypeRank(x.place.LocationType)).ThenBy(x => x.folded, StringComparer.Ordinal)
            .Take(50).Select(x => x.place).ToList();
    }
}
