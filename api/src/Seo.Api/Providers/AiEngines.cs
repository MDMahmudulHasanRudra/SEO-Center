using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>The AI products that can be tracked, what each costs and where it answers.</summary>
public static class AiEngines
{
    public static readonly string[] All = ["chatgpt", "gemini", "google_ai_overview", "google_ai_mode", "claude", "perplexity"];
    static readonly string[] ModelCountries = "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS YE YT ZA ZM ZW".Split(' ');
    static readonly string[] ClaudeCountries = "AR AT AU BE BR CA CH CL CN DE DK ES FI FR GB HK ID IN IT JP KR MX MY NL NO NZ PH PL PT RU SA SE TR TW US ZA".Split(' ');
    static readonly int[] ChatGptUnsupported = [2016, 2162, 2166, 2184, 2275, 2316, 2344, 2446, 2531, 2534, 2535, 2570, 2574, 2580, 2612, 2772, 2831, 2832, 2833, 2862];

    public static string Label(string engine) => engine switch
    {
        "chatgpt" => "ChatGPT", "gemini" => "Gemini", "google_ai_overview" => "Google AI Overviews", "google_ai_mode" => "Google AI Mode", "claude" => "Claude", _ => "Perplexity",
    };

    /// <summary>Asked through the model's own API with web search, not read from the consumer site.</summary>
    public static bool UsesApi(string engine) => engine is "claude" or "perplexity";

    public static string Note(string engine) => engine switch
    {
        "google_ai_overview" => "The AI Overview on one Google results page. A page without an AI Overview is a no-answer result, not a missing brand.",
        "google_ai_mode" => "One answer from Google AI Mode, the AI tab of Google Search. Collects in every project market country.",
        "claude" or "perplexity" => "One answer from the model's live API with web search, at live API pricing. Collects in any project market country except unsupportedLocationCodes.",
        _ => "One consumer-site answer. Collects in any project market country except unsupportedLocationCodes.",
    };

    /// <summary>USD for one answer with web search.</summary>
    public static double Price(string engine, bool live) => engine switch { "claude" => 0.18, "perplexity" => 0.04, _ => live ? 0.004 : 0.0012 };

    public static int[] Unsupported(string engine) => engine == "chatgpt" ? ChatGptUnsupported
        : UsesApi(engine) ? Markets.Locations.Keys.Where(l => !Answers(engine, Markets.Iso(l))).Order().ToArray() : [];
    public static string[] NotIn(IEnumerable<string> engines, int location) => engines.Where(e => Unsupported(e).Contains(location)).ToArray();

    /// <summary>Whether a model accepts this country as a search hint. Gemini takes none.</summary>
    public static bool Answers(string model, string country) => model switch { "gemini" => false, "claude" => ClaudeCountries.Contains(country), _ => ModelCountries.Contains(country) };
    public static bool IsCountry(string code) => ModelCountries.Contains(code);
}
