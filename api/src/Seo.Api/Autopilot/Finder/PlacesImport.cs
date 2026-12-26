using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Autopilot.Finder;

/// <summary>The two ways out of this server the import needs. Tests replace them.</summary>
[Service(ServiceLifetime.Singleton)]
public partial class PlacesTool
{
    public const string Missing = "The free business list needs the DuckDB program, which is not installed on this server. Ask whoever runs the server to add it. Leads you add yourself or import still work.";
    const string Bucket = "https://overturemaps-us-west-2.s3.amazonaws.com/?list-type=2&prefix=release/&delimiter=/";
    static readonly TimeSpan Limit = TimeSpan.FromMinutes(9);
    readonly IConfiguration config;
    readonly IHttpClientFactory clients;
    public PlacesTool(IConfiguration config, IHttpClientFactory clients) { (this.config, this.clients) = (config, clients); (Releases, Run) = (Listing, Child); }

    /// <summary>The names of the releases, such as 2026-12-16.0.</summary>
    public Func<CancellationToken, Task<string>> Releases { get; set; }
    /// <summary>Runs SQL and hands over each line of JSON. Throws an <see cref="AppError"/> with a sentence for people.</summary>
    public Func<string, Func<string, Task>, CancellationToken, Task> Run { get; set; }

    [GeneratedRegex(@"<Prefix>release/(\d{4}-\d{2}-\d{2}\.\d+)/</Prefix>")] private static partial Regex Release();

    public async Task<string> Newest(CancellationToken stop) =>
        Release().Matches(await Releases(stop)).Select(m => m.Groups[1].Value).Order(StringComparer.Ordinal).LastOrDefault() ?? throw new AppError("UPSTREAM_UNAVAILABLE", "The open business data could not be listed. It will be tried again.");

    async Task<string> Listing(CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        try { return await clients.CreateClient("overture").GetStringAsync(Bucket, limit.Token); }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException && !stop.IsCancellationRequested) { throw new AppError("UPSTREAM_UNAVAILABLE", "The open business data could not be reached. It will be tried again."); }
    }

    async Task Child(string sql, Func<string, Task> line, CancellationToken stop)
    {
        var start = new ProcessStartInfo(config["Places:DuckDb"] is { Length: > 0 } path ? path : "duckdb") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var arg in new[] { "-no-init", "-bail", "-jsonlines" }) start.ArgumentList.Add(arg);
        // Newer versions print another layout when they think an AI is reading.
        start.Environment.Remove("AI_AGENT");
        // The folder holds the S3 extension installed when the server was built; without one it is downloaded once.
        var load = config["Places:Extensions"] is { Length: > 0 } folder ? $"SET extension_directory='{folder.Replace("'", "''")}'; LOAD httpfs;" : "INSTALL httpfs; LOAD httpfs;";
        Process process;
        try { process = Process.Start(start)!; }
        catch (Win32Exception) { throw new AppError("AUTH_CONFIG_MISSING", Missing); }
        using var _ = process;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(Limit);
        try
        {
            var errors = process.StandardError.ReadToEndAsync(limit.Token);
            await process.StandardInput.WriteAsync($"{load}\nSET temp_directory='{Path.GetTempPath().Replace("'", "''")}';\n{sql}\n".AsMemory(), limit.Token);
            process.StandardInput.Close();
            while (await process.StandardOutput.ReadLineAsync(limit.Token) is { } text)
                if (text.StartsWith('{')) await line(text);
            await process.WaitForExitAsync(limit.Token);
            if (process.ExitCode != 0) throw new AppError("UPSTREAM_UNAVAILABLE", "Getting the business list failed. It will be tried again.") { Data = { ["detail"] = await errors } };
        }
        catch (Exception e) when (e is OperationCanceledException or IOException && !stop.IsCancellationRequested)
        {
            throw new AppError("UPSTREAM_UNAVAILABLE", "Getting the business list took too long. A smaller area works better.");
        }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    }
}

/// <summary>Copies the businesses of one area from the open data into the shared tables.</summary>
[Service]
public class PlacesImport(SeoDb db, PlacesTool tool, ILogger<PlacesImport> log)
{
    public const int KeepDays = 30;
    /// <param name="State">ready, busy (another job is fetching it) or failed.</param>
    public record Result(string State, string? Message = null, bool ToolMissing = false);

    static string Number(double value) => value.ToString("0.#####", CultureInfo.InvariantCulture);
    public static string Id(Area area) => string.Join(",", new[] { area.West, area.South, area.East, area.North }.Select(Number));

    /// <summary>Only numbers and fixed text: the release was matched against its pattern and the words come from <see cref="PlaceKinds"/>.</summary>
    public static string Sql(string release, Area area)
    {
        var words = string.Join(",", PlaceKinds.All.SelectMany(k => k.Words).Distinct().Select(w => $"'{w}'"));
        return $"""
            CREATE SECRET overture (TYPE s3, PROVIDER config, REGION 'us-west-2'); SET memory_limit='400MB'; SET threads=2; SET preserve_insertion_order=false;
            SELECT id, names.primary AS name, basic_category AS category, list_distinct(list_concat(coalesce(taxonomy.hierarchy, []), [coalesce(basic_category, '')])) AS words,
              websites[1] AS website, emails[1] AS email, phones[1] AS phone, to_json(coalesce(socials, [])) AS socials,
              addresses[1].country AS country, addresses[1].locality AS city, addresses[1].freeform AS address,
              bbox.xmin AS lon, bbox.ymin AS lat, confidence, sources[1].dataset AS dataset, sources[1].license AS licence
            FROM read_parquet('s3://overturemaps-us-west-2/release/{release}/theme=places/type=place/*', hive_partitioning=1)
            WHERE bbox.xmin BETWEEN {Number(area.West)} AND {Number(area.East)} AND bbox.ymin BETWEEN {Number(area.South)} AND {Number(area.North)}
              AND confidence >= 0.5 AND coalesce(operating_status, 'open') = 'open' AND names.primary IS NOT NULL
              AND (len(coalesce(websites, [])) > 0 OR len(coalesce(emails, [])) > 0 OR len(coalesce(phones, [])) > 0)
              AND (list_has_any(coalesce(taxonomy.hierarchy, []), [{words}]) OR coalesce(basic_category, '') IN ({words}));
            """;
    }

    /// <summary>Whether a fresh enough copy covers the area, whoever asked for it.</summary>
    public Task<bool> Covered(Area a) => db.Database.SqlQuery<bool>($"""
        select exists (select 1 from place_areas where imported_at > now() - make_interval(days => {KeepDays}) and west <= {a.West} and south <= {a.South} and east >= {a.East} and north >= {a.North}) as "Value"
        """).SingleAsync();

    public async Task<Result> Ensure(Area area, CancellationToken stop = default)
    {
        if (await Covered(area)) return new("ready");
        var id = Id(area);
        // One job fetches an area; a job that died is taken over, a failed one is retried after ten minutes.
        var mine = await db.Database.ExecuteSqlAsync($"""
            insert into place_areas (id, label, west, south, east, north, state) values ({id}, {area.Label}, {area.West}, {area.South}, {area.East}, {area.North}, 'running')
            on conflict (id) do update set state = 'running', started_at = now() where place_areas.state = 'ready' or place_areas.state = 'failed' and place_areas.started_at < now() - interval '10 minutes'
              or place_areas.state = 'running' and place_areas.started_at < now() - interval '15 minutes'
            """) == 1;
        if (!mine)
        {
            var old = (await db.Database.SqlQuery<string>($"select state || '|' || coalesce(message, '') as \"Value\" from place_areas where id = {id}").ToListAsync()).FirstOrDefault()?.Split('|', 2);
            return old?[0] == "failed" ? new("failed", old[1], old[1] == PlacesTool.Missing) : new("busy", $"The business list for {area.Label} is still being fetched.");
        }
        try
        {
            var release = await tool.Newest(stop);
            var batch = new List<JsonNode>();
            var total = 0;
            async Task Save()
            {
                if (batch.Count == 0) return;
                var json = new JsonArray([.. batch]).ToJsonString();
                await db.Database.ExecuteSqlAsync($"""
                    insert into places (id, name, category, words, website, email, phone, socials, country, city, address, lon, lat, confidence, dataset, licence, release)
                    select distinct on (id) id, left(name, 200), category, array(select jsonb_array_elements_text(coalesce(words, '[]'))), website, email, phone, coalesce(socials, '[]'), country, city, address, lon, lat, confidence, dataset, licence, {release}
                    from jsonb_to_recordset({json}::jsonb) as p(id text, name text, category text, words jsonb, website text, email text, phone text, socials jsonb, country text, city text, address text, lon float8, lat float8, confidence float8, dataset text, licence text)
                    on conflict (id) do update set name = excluded.name, category = excluded.category, words = excluded.words, website = excluded.website, email = excluded.email, phone = excluded.phone, socials = excluded.socials,
                      country = excluded.country, city = excluded.city, address = excluded.address, lon = excluded.lon, lat = excluded.lat, confidence = excluded.confidence, dataset = excluded.dataset, licence = excluded.licence, release = excluded.release, updated_at = now()
                    """);
                batch.Clear();
            }
            await tool.Run(Sql(release, area), async line =>
            {
                try { if (JsonNode.Parse(line.Replace("\\u0000", "")) is JsonObject row && row["id"] is not null) { batch.Add(row); total++; } }
                catch (JsonException) { }
                if (batch.Count >= 500) await Save();
            }, stop);
            await Save();
            // What the newest release no longer has is closed or gone.
            await db.Database.ExecuteSqlAsync($"delete from places where release <> {release} and lon between {area.West} and {area.East} and lat between {area.South} and {area.North}");
            await db.Database.ExecuteSqlAsync($"update place_areas set state = 'ready', message = null, release = {release}, places = {total}, imported_at = now() where id = {id}");
            return new("ready");
        }
        catch (Exception e)
        {
            var message = e is AppError known ? known.Message : "Getting the business list failed. It will be tried again.";
            log.LogWarning(e, "Importing places failed: {Detail}", e.Data["detail"]);
            await db.Database.ExecuteSqlAsync($"update place_areas set state = 'failed', message = {message}, started_at = now() - case when {message == PlacesTool.Missing} then interval '10 minutes' else interval '0' end where id = {id}");
            return new("failed", message, message == PlacesTool.Missing);
        }
    }
}
