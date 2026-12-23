using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Builds DataForSEO filter lists: [clause, "and", clause, ...], at most eight conditions.</summary>
public class Filters
{
    readonly List<object[]> clauses = [];
    int count;

    public static string EscapeLike(string term) => term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    public static object[] Join(string word, IEnumerable<object[]> clauses) => clauses.SelectMany((c, i) => i == 0 ? new object[] { c } : [word, c]).ToArray();
    static string[] Terms(string? text) => (text ?? "").ToLowerInvariant().Split([',', '+'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public Filters Add(object[] clause, int conditions = 1) { clauses.Add(clause); count += conditions; return this; }
    public Filters Is(string field, string op, object? value) => value is null ? this : Add([field, op, value]);
    public Filters Range(string field, double? min, double? max) => Is(field, ">=", min).Is(field, "<=", max);

    /// <summary>Any of these words.</summary>
    public Filters Include(string field, string? text)
    {
        var any = Terms(text).Select(t => new object[] { field, "ilike", $"%{EscapeLike(t)}%" }).ToArray();
        return any.Length == 0 ? this : Add(any.Length == 1 ? any[0] : Join("or", any), any.Length);
    }

    /// <summary>All of these words.</summary>
    public Filters IncludeAll(string field, string? text)
    {
        foreach (var term in Terms(text)) Add([field, "ilike", $"%{EscapeLike(term)}%"]);
        return this;
    }

    /// <summary>None of these words.</summary>
    public Filters Exclude(string field, string? text)
    {
        foreach (var term in Terms(text)) Add([field, "not_ilike", $"%{EscapeLike(term)}%"]);
        return this;
    }

    public Filters Any(params object[][] options) => Add(Join("or", options), options.Length);

    /// <summary>Only addresses in this folder, with or without www.</summary>
    public Filters InFolder(string field, Target t) => Any(new[] { t.Host, "www." + t.Host }.SelectMany(h => new[] { "", "/%" }.Select(end => new object[] { field, "like", $"%://{EscapeLike(h + t.Path)}{end}" })).ToArray());

    public object[]? Build() => count > 8 ? throw AppError.Invalid($"Too many filter conditions ({count} of 8 max).")
        : clauses.Count == 0 ? null : clauses.Count == 1 ? clauses[0] : Join("and", clauses);
}
