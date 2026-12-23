using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Seo.Api.Core;

namespace Seo.Api.Features.Tools;

/// <summary>Reads JSON-LD and compares it with what Google's guides ask for. Not Google's own test.</summary>
public class SchemaTool(ToolsSiteFetch fetch)
{
    public record CheckInput([StringLength(2000)] string? Url = null, [StringLength(200_000)] string? Code = null);
    public record Item(string Type, string? Name, bool Known, List<string> Missing, List<string> Recommended, List<string> Notes);
    public record BlockError(int Block, string Message);
    public record Report(int Blocks, List<Item> Items, List<BlockError> Errors);
    public record Result(int Blocks, List<Item> Items, List<BlockError> Errors, string? Url) { public bool Ok => true; }

    // From each guide under developers.google.com/search/docs/appearance/structured-data, checked 2026-12-23. "a|b" means one of them.
    static readonly Dictionary<string, (string[] Required, string[] Recommended)> Rules = new()
    {
        ["Article"] = ([], ["headline", "image", "datePublished", "dateModified", "author"]),
        ["LocalBusiness"] = (["name", "address"], ["telephone", "url", "geo", "openingHoursSpecification", "priceRange"]),
        ["Organization"] = ([], ["name", "url", "logo", "sameAs", "address", "telephone", "email", "description", "contactPoint"]),
        ["Product"] = (["name", "offers|review|aggregateRating"], ["image", "description", "sku", "brand"]),
        ["BreadcrumbList"] = (["itemListElement"], []),
        ["Event"] = (["name", "startDate", "location"], ["endDate", "description", "eventStatus", "image", "offers"]),
        ["JobPosting"] = (["title", "description", "datePosted", "hiringOrganization", "jobLocation"], ["baseSalary", "employmentType", "validThrough", "identifier", "directApply"]),
        ["Recipe"] = (["name", "image"], ["author", "datePublished", "description", "prepTime", "cookTime", "totalTime", "recipeIngredient", "recipeInstructions", "recipeYield", "aggregateRating", "video"]),
        ["VideoObject"] = (["name", "thumbnailUrl", "uploadDate"], ["description", "duration", "contentUrl", "embedUrl"]),
        ["Review"] = (["author", "itemReviewed", "reviewRating"], []),
        ["AggregateRating"] = (["itemReviewed", "ratingValue", "ratingCount|reviewCount"], []),
        ["SoftwareApplication"] = (["name", "offers", "aggregateRating|review"], ["applicationCategory", "operatingSystem"]),
        ["FAQPage"] = (["mainEntity"], []),
        ["WebSite"] = ([], ["name", "url"]),
    };

    static readonly HashSet<string> Businesses = [.. "Restaurant Store Dentist Bakery CafeOrCoffeeShop BarOrPub BeautySalon HairSalon DaySpa Hotel LodgingBusiness MedicalBusiness MedicalClinic Physician Pharmacy AutoRepair AutoDealer RealEstateAgent LegalService Attorney AccountingService FinancialService TravelAgency Plumber Electrician HVACBusiness RoofingContractor GeneralContractor HomeAndConstructionBusiness FoodEstablishment FastFoodRestaurant ClothingStore ElectronicsStore GroceryStore FurnitureStore JewelryStore BookStore Florist ExerciseGym HealthClub ChildCare VeterinaryCare ProfessionalService EntertainmentBusiness SportsActivityLocation AutomotiveBusiness HealthAndBeautyBusiness".Split(' ')];

    static string Family(string type) => type switch
    {
        "NewsArticle" or "BlogPosting" => "Article",
        "OnlineStore" or "Corporation" or "NGO" or "EducationalOrganization" or "OnlineBusiness" => "Organization",
        "MobileApplication" or "WebApplication" => "SoftwareApplication",
        "ProductGroup" => "Product",
        _ when Businesses.Contains(type) => "LocalBusiness",
        _ when type.EndsWith("Event", StringComparison.Ordinal) => "Event",
        _ => type,
    };

    static bool Has(JsonElement item, string name) => item.TryGetProperty(name, out var v) && v.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => false,
        JsonValueKind.String => !string.IsNullOrWhiteSpace(v.GetString()),
        JsonValueKind.Array => v.GetArrayLength() > 0,
        _ => true,
    };

    static string? Text(JsonElement item, string name) => item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static IEnumerable<JsonElement> Each(JsonElement v) => v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : [v];

    static Item Judge(JsonElement item, string type)
    {
        var family = Family(type);
        var known = Rules.TryGetValue(family, out var rule);
        var (missing, recommended, notes) = (new List<string>(), new List<string>(), new List<string>());
        if (known)
        {
            missing.AddRange(rule.Required.Where(r => !r.Split('|').Any(n => Has(item, n))).Select(r => r.Replace("|", " or ")));
            recommended.AddRange(rule.Recommended.Where(r => !Has(item, r)));
        }
        if (family == "BreadcrumbList" && item.TryGetProperty("itemListElement", out var list))
        {
            var steps = Each(list).ToList();
            for (var i = 0; i < steps.Count; i++)
            {
                if (steps[i].ValueKind != JsonValueKind.Object) { missing.Add($"step {i + 1}: it is not an object"); continue; }
                var nested = steps[i].TryGetProperty("item", out var at) && at.ValueKind == JsonValueKind.Object;
                if (!Has(steps[i], "position")) missing.Add($"step {i + 1}: position");
                if (!Has(steps[i], "name") && !(nested && Has(at, "name"))) missing.Add($"step {i + 1}: name");
                if (i < steps.Count - 1 && !Has(steps[i], "item")) missing.Add($"step {i + 1}: item (the address)");
            }
        }
        if (family == "Product" && item.TryGetProperty("offers", out var offers))
            foreach (var offer in Each(offers).Where(o => o.ValueKind == JsonValueKind.Object))
            {
                var aggregate = Text(offer, "@type") == "AggregateOffer";
                if (!Has(offer, aggregate ? "lowPrice" : "price") && !Has(offer, "priceSpecification")) { missing.Add(aggregate ? "offers.lowPrice" : "offers.price"); break; }
                if (!Has(offer, "priceCurrency") && !Has(offer, "priceSpecification")) { recommended.Add("offers.priceCurrency"); break; }
            }
        if (family == "FAQPage") notes.Add("Google no longer shows FAQ results, so this adds nothing in Google Search.");
        if (type == "HowTo") notes.Add("Google no longer shows HowTo results.");
        if (!known) notes.Add("We have no checklist for this type, so only its spelling as JSON was checked.");
        return new(type, Text(item, "name") ?? Text(item, "headline") ?? Text(item, "title"), known, missing, recommended, notes);
    }

    /// <summary>Each block is the text of one ld+json script.</summary>
    public static Report Read(IReadOnlyList<string> blocks)
    {
        var (items, errors) = (new List<Item>(), new List<BlockError>());
        for (var n = 0; n < blocks.Count && n < 50; n++)
        {
            try
            {
                using var doc = JsonDocument.Parse(blocks[n]);
                var roots = Each(doc.RootElement).ToList();
                if (roots.Any(r => r.ValueKind != JsonValueKind.Object)) { errors.Add(new(n + 1, "This is not a JSON object.")); continue; }
                foreach (var root in roots)
                {
                    if (Text(root, "@context")?.Contains("schema.org") != true && !(root.TryGetProperty("@context", out var c) && c.ValueKind != JsonValueKind.String))
                        errors.Add(new(n + 1, "\"@context\": \"https://schema.org\" is missing, so nothing here is understood."));
                    foreach (var item in (root.TryGetProperty("@graph", out var graph) ? Each(graph) : [root]).Where(i => i.ValueKind == JsonValueKind.Object))
                    {
                        if (items.Count >= 100) break;
                        var types = item.TryGetProperty("@type", out var t) ? Each(t).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Split('/')[^1]).ToList() : [];
                        if (types.Count == 0) { errors.Add(new(n + 1, "An item has no \"@type\".")); continue; }
                        items.Add(Judge(item, types.FirstOrDefault(x => Rules.ContainsKey(Family(x))) ?? types[0]));
                    }
                }
            }
            catch (JsonException e) { errors.Add(new(n + 1, $"The JSON is broken at line {e.LineNumber + 1}, position {e.BytePositionInLine + 1}. Look for a missing comma or quote, or a comma after the last entry.")); }
        }
        return new(blocks.Count, items, errors);
    }

    public static List<string> Scripts(string html) => new HtmlParser().ParseDocument(html).QuerySelectorAll("script[type='application/ld+json' i]").Select(s => s.TextContent.Trim()).Where(s => s != "").ToList();

    [Rpc("tools-site/checkSchema")]
    public async Task<object> Check(Ctx ctx, CheckInput input)
    {
        try
        {
            if (input.Code?.Trim() is { Length: > 0 } code)
            {
                fetch.Count(ctx);
                var report = Read(code.StartsWith('<') ? Scripts(code) : [code]);
                return new Result(report.Blocks, report.Items, report.Errors, null);
            }
            var page = await fetch.ReadPage(await fetch.Start(ctx, input.Url ?? ""));
            var found = Read(Scripts(page.Text));
            return new Result(found.Blocks, found.Items, found.Errors, page.Url);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }
}
