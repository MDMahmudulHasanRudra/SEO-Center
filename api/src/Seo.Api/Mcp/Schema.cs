using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Seo.Api.Mcp;

/// <summary>Checks tool arguments against the JSON schema shown to the client, and fills in defaults.</summary>
public static class Schema
{
    public static List<string> Check(JsonObject schema, JsonNode? value)
    {
        var problems = new List<string>();
        Check(schema, value, "", problems);
        return problems;
    }

    static string Kind(JsonNode? v) => v is null ? "null" : v.GetValueKind() switch
    {
        JsonValueKind.Object => "object", JsonValueKind.Array => "array", JsonValueKind.String => "string",
        JsonValueKind.True or JsonValueKind.False => "boolean", JsonValueKind.Null => "null",
        _ => Number(v) is var n && n == Math.Floor(n) ? "integer" : "number",
    };
    static double Number(JsonNode v) => double.Parse(v.ToJsonString(), CultureInfo.InvariantCulture);
    static double? Limit(JsonObject s, string key) => s[key] is JsonValue v && v.GetValueKind() == JsonValueKind.Number ? Number(v) : null;
    static bool Fits(string wanted, string kind) => wanted == kind || wanted == "number" && kind == "integer";

    static void Check(JsonObject s, JsonNode? v, string at, List<string> problems)
    {
        void Bad(string message) => problems.Add(at == "" ? message : $"{at}: {message}");
        var kind = Kind(v);
        if (s["anyOf"] is JsonArray options)
        {
            var tries = options.OfType<JsonObject>().Select(o => (o, p: Try(o, v, at))).ToList();
            if (tries.FirstOrDefault(t => t.p.Count == 0).o is { } match) { Check(match, v, at, problems); return; }
            if (tries.All(t => t.o["const"] is not null)) { Bad($"must be one of {string.Join(", ", tries.Select(t => t.o["const"]!.ToJsonString()))}"); return; }
            // Report the option meant: the one whose required keys are there, else the closest.
            problems.AddRange(tries.OrderBy(t => t.p.Any(p => p.EndsWith("is required")) ? 1 : 0).ThenBy(t => t.p.Count).First().p);
            return;
        }
        string[] types = s["type"] switch { JsonArray a => a.Select(x => (string)x!).ToArray(), JsonValue t => [(string)t!], _ => [] };
        if (types.Length > 0 && !types.Any(t => Fits(t, kind))) { Bad($"expected {string.Join(" or ", types)}, got {kind}"); return; }
        if (s["enum"] is JsonArray allowed && !allowed.Any(a => JsonNode.DeepEquals(a, v))) { Bad($"must be one of {(allowed.Count > 30 ? "the values in the schema" : string.Join(", ", allowed.Select(a => a?.ToString() ?? "null")))}"); return; }
        if (s.ContainsKey("const") && !JsonNode.DeepEquals(s["const"], v)) { Bad($"must be {s["const"]?.ToJsonString()}"); return; }
        switch (kind)
        {
            case "integer" or "number":
                var n = Number(v!);
                if (Limit(s, "minimum") is { } min && n < min) Bad($"must be at least {min}");
                if (Limit(s, "maximum") is { } max && n > max) Bad($"must be at most {max}");
                if (Limit(s, "exclusiveMinimum") is { } above && n <= above) Bad($"must be more than {above}");
                if (Limit(s, "exclusiveMaximum") is { } below && n >= below) Bad($"must be less than {below}");
                if (Limit(s, "multipleOf") is { } step && n % step != 0) Bad($"must be a multiple of {step}");
                break;
            case "string":
                var text = (string)v!;
                if (Limit(s, "minLength") is { } shortest && text.Length < shortest) Bad(shortest == 1 ? "must not be empty" : $"must have at least {shortest} characters");
                if (Limit(s, "maxLength") is { } longest && text.Length > longest) Bad($"must have at most {longest} characters");
                if (s["pattern"] is { } pattern && !Regex.IsMatch(text, (string)pattern!, RegexOptions.ECMAScript, TimeSpan.FromSeconds(1))) Bad("has the wrong format");
                if ((string?)(s["format"] as JsonValue) == "uri" && !Uri.TryCreate(text, UriKind.Absolute, out _)) Bad("must be a full URL");
                break;
            case "array":
                var list = (JsonArray)v!;
                if (Limit(s, "minItems") is { } fewest && list.Count < fewest) Bad($"must have at least {fewest} items");
                if (Limit(s, "maxItems") is { } most && list.Count > most) Bad($"must have at most {most} items");
                if (s["items"] is JsonObject item) for (var i = 0; i < list.Count; i++) Check(item, list[i], $"{at}[{i}]", problems);
                break;
            case "object":
                var o = (JsonObject)v!;
                var known = s["properties"] as JsonObject;
                foreach (var key in (s["required"] as JsonArray ?? []).Select(k => (string)k!)) if (!o.ContainsKey(key) && known?[key]?["default"] is null) Bad($"{key} is required");
                foreach (var (key, rule) in known ?? [])
                {
                    if (rule is not JsonObject r) continue;
                    if (!o.ContainsKey(key) && r["default"] is { } fallback) o[key] = fallback.DeepClone();
                    if (o.ContainsKey(key)) Check(r, o[key], at == "" ? key : $"{at}.{key}", problems);
                }
                if (s["additionalProperties"] is JsonValue closed && closed.GetValueKind() == JsonValueKind.False)
                    foreach (var key in o.Select(p => p.Key).Where(k => known?.ContainsKey(k) != true)) Bad($"unknown field {key}");
                break;
        }
    }

    static List<string> Try(JsonObject option, JsonNode? v, string at) { var found = new List<string>(); Check(option, v?.DeepClone(), at, found); return found; }
}
