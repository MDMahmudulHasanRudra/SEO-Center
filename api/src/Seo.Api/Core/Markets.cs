namespace Seo.Api.Core;

/// <summary>Countries and languages the data provider serves. The list is Resources/locations.json.</summary>
public static class Markets
{
    public record Location(int Code, string Label, string ShortLabel, string LanguageCode, bool GoogleAdsOnly = false);
    public record Language(string Code, string Label);
    record Data(Location[] Locations, Language[] SerpLanguages);

    static readonly Data Source = Json.Read<Data>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", "locations.json")))!;
    public static readonly IReadOnlyDictionary<int, Location> Locations = Source.Locations.ToDictionary(l => l.Code);
    public static readonly IReadOnlyDictionary<string, Language> Languages = Source.SerpLanguages.ToDictionary(l => l.Code);

    static readonly Dictionary<int, string[]> SeveralLanguages = new()
    {
        [2012] = ["ar", "fr"], [2056] = ["de", "fr", "nl"], [2124] = ["en", "fr"], [2196] = ["el", "en"], [2300] = ["el", "en"],
        [2344] = ["en", "zh-TW"], [2356] = ["en", "hi"], [2360] = ["en", "id"], [2376] = ["ar", "he"], [2458] = ["en", "ms"],
        [2504] = ["ar", "fr"], [2586] = ["en", "ur"], [2608] = ["en", "tl"], [2702] = ["en", "zh-CN"], [2756] = ["de", "fr", "it"],
        [2784] = ["ar", "en"], [2804] = ["ru", "uk"], [2818] = ["ar", "en"], [2840] = ["en", "es"], [2704] = ["en", "vi"],
    };

    public static string NativeLanguage(int location) => Locations.TryGetValue(location, out var l) ? l.LanguageCode : "en";
    /// <summary>Two-letter ISO country code, upper case.</summary>
    public static string Iso(int location) => Locations.TryGetValue(location, out var l) ? l.ShortLabel == "UK" ? "GB" : l.ShortLabel : "US";
    public static string Country(int location) => Locations.TryGetValue(location, out var l) ? l.Label : $"Location {location}";
    public static string[] LanguagesOf(int location) => SeveralLanguages.GetValueOrDefault(location) ?? [NativeLanguage(location)];

    /// <summary>Countries without keyword-database coverage get their numbers from Google Ads.</summary>
    public static bool UsesGoogleAds(int location) => Locations.TryGetValue(location, out var l) && l.GoogleAdsOnly;

    public static bool Serves(int location, string language) => UsesGoogleAds(location) || LanguagesOf(location).Contains(language);
    public static string KeywordLanguage(int location, string language) => LanguagesOf(location).Contains(language) ? language : NativeLanguage(location);

    public static (int Location, string Language) Resolve(int? location, string? language, int projectLocation, string projectLanguage)
    {
        var chosen = location ?? projectLocation;
        return (chosen, language ?? (chosen == projectLocation ? projectLanguage : NativeLanguage(chosen)));
    }

    /// <summary>Checks a pair someone wants to save. A location alone takes its native language.</summary>
    public static (int Location, string Language)? ForSaving(int? location, string? language)
    {
        if (location is null) return language is null ? null : throw AppError.Invalid("A language requires a location.");
        if (!Locations.ContainsKey(location.Value)) throw AppError.Invalid("Unsupported DataForSEO location code");
        language ??= NativeLanguage(location.Value);
        if (!Languages.ContainsKey(language)) throw AppError.Invalid("Unsupported language code");
        if (!Serves(location.Value, language)) throw AppError.Invalid("That language isn't available for this location.");
        return (location.Value, language);
    }
}
