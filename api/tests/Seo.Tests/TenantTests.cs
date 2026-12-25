using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Core;
using Seo.Api.Mcp;
using static Seo.Tests.TenantApp;

namespace Seo.Tests;

public class TenantTests(TenantApp app) : IClassFixture<TenantApp>
{
    /// <summary>Functions and tools that cannot be called this way, each with why. Nothing may be skipped silently.</summary>
    static readonly Dictionary<string, string> NotExercised = new()
    {
    };

    /// <summary>The victim's id for a field of this name in this function or tool.</summary>
    static JsonNode? Foreign(string function, string name) => name switch
    {
        "projectId" => Victim, "archivedProjectId" => Archived, "auditId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", "resultId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000006", "reportId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000008", "templateId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000007",
        "configId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000009", "trackingKeywordId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000010", "tagId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000015", "runId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000019", "promptId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000018", "observationId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000020",
        "scanId" => ScanId, "trackerId" => function.StartsWith("local-seo/") || function == "get_local_rank_tracker" ? Guid1 : "aaaaaaaa-aaaa-4aaa-8aaa-000000000009",
        "memberId" or "accountId" or "gscAccountId" or "ga4AccountId" => name == "memberId" ? OtherMemberId : "aaaaaaaa-aaaa-4aaa-8aaa-000000000029",
        "grantId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000036", "replyToId" => TurnId, "parentId" => TurnId, "placeId" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000037", "taskId" => null,
        "keywordIds" => new JsonArray("aaaaaaaa-aaaa-4aaa-8aaa-000000000010"), "savedKeywordIds" => new JsonArray("aaaaaaaa-aaaa-4aaa-8aaa-000000000014"), "removeTagIds" => new JsonArray("aaaaaaaa-aaaa-4aaa-8aaa-000000000015"),
        "promptIds" or "archivePromptIds" => new JsonArray("aaaaaaaa-aaaa-4aaa-8aaa-000000000018"), "projectIds" => new JsonArray(Victim), "tags" => null,
        "ids" => function.StartsWith("agent/") ? new JsonArray(TurnId) : new JsonArray("aaaaaaaa-aaaa-4aaa-8aaa-000000000034"),
        "id" => function.Split('/')[0] switch
        {
            "agent" => TurnId, "speed" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000032", "crawlerAccess" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000016", "freeRanks" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000034", "notifications" => "aaaaaaaa-aaaa-4aaa-8aaa-000000000022", "integrations" => "bing", _ => "aaaaaaaa-aaaa-4aaa-8aaa-000000000038",
        },
        _ => null,
    };

    // ---- Inputs built from the types the functions declare

    static string Camel(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    static string? Fitting(string? pattern, int shortest)
    {
        // A choice written as a pattern offers its own words.
        string[] guesses = [.. (pattern ?? "").Trim('^', '$', '(', ')').Split('|'), "x", "en", "US", "usa", "phx_abcdefghij", "1", "properties/1", "2026-01-01"];
        return guesses.FirstOrDefault(g => g.Length >= Math.Max(shortest, 1) && (pattern is null || System.Text.RegularExpressions.Regex.IsMatch(g, $"^(?:{pattern})$")));
    }

    static JsonNode? Make(string function, string name, Type type, IEnumerable<ValidationAttribute> rules, int depth)
    {
        if (Foreign(function, name) is { } foreign && (type == typeof(string) || type == typeof(Guid) || type == typeof(Guid?) || type == typeof(string[]))) return foreign;
        if (name == "organizationId") return "set-by-caller";
        var allowed = rules.OfType<AllowedValuesAttribute>().SelectMany(a => a.Values).OfType<object>().FirstOrDefault();
        if (allowed is not null) return JsonSerializer.SerializeToNode(allowed);
        type = Nullable.GetUnderlyingType(type) ?? type;
        var min = rules.OfType<RangeAttribute>().Select(r => Convert.ToDouble(r.Minimum)).FirstOrDefault(1);
        if (type == typeof(string))
        {
            var pattern = rules.OfType<RegularExpressionAttribute>().FirstOrDefault()?.Pattern;
            var shortest = rules.Select(r => r is StringLengthAttribute l ? l.MinimumLength : r is MinLengthAttribute m ? m.Length : 0).DefaultIfEmpty(0).Max();
            var fits = Fitting(pattern, shortest);
            if (name == "date") return "2027-01-01";
            return name.Contains("url", StringComparison.OrdinalIgnoreCase) || name is "site" or "host" or "domain" or "website" ? "http://127.0.0.1:1/" : name.Contains("email", StringComparison.OrdinalIgnoreCase) ? "someone@example.com" : fits ?? "x";
        }
        if (type == typeof(Guid)) return Guid.NewGuid().ToString();
        if (type == typeof(bool)) return true;
        if (type == typeof(int) || type == typeof(long) || type == typeof(double) || type == typeof(float) || type == typeof(decimal)) return JsonValue.Create((int)Math.Max(min, 1));
        if (type.IsEnum) return Camel(Enum.GetNames(type)[0]);
        if (type == typeof(JsonElement) || type == typeof(JsonNode) || type == typeof(JsonObject)) return new JsonObject();
        if (type.IsGenericType && type.GetInterfaces().Append(type).Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>))) return new JsonObject();
        var element = type.IsArray ? type.GetElementType() : type.IsGenericType && typeof(System.Collections.IEnumerable).IsAssignableFrom(type) ? type.GetGenericArguments()[0] : null;
        if (type == typeof(DateOnly) || type == typeof(DateTime)) return "2027-01-01";
        var count = rules.Select(r => r is MinLengthAttribute m ? m.Length : r is LengthAttribute l ? l.MinimumLength : 0).DefaultIfEmpty(0).Max();
        if (element is not null) return new JsonArray(Enumerable.Range(0, Math.Max(count, 1)).Select(_ => Make(function, name.TrimEnd('s'), element, [], depth + 1)).ToArray());
        return depth > 3 ? null : Record(function, type, depth + 1);
    }

    static JsonObject Record(string function, Type type, int depth)
    {
        var made = new JsonObject();
        var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
        foreach (var p in constructor?.GetParameters() ?? [])
        {
            var name = Camel(p.Name!);
            var property = type.GetProperty(p.Name!);
            var rules = p.GetCustomAttributes<ValidationAttribute>().Concat(property?.GetCustomAttributes<ValidationAttribute>() ?? []);
            made[name] = Make(function, name, p.ParameterType, rules.ToList(), depth);
        }
        return made;
    }

    static JsonObject Input(RpcHost.Entry entry, Person who)
    {
        var made = entry.Input is null ? new JsonObject() : Record(entry.Path, entry.Input, 0);
        if (made.ContainsKey("organizationId")) made["organizationId"] = app_organization;
        return made;
    }
    static string app_organization = "";

    static async Task<(HttpStatusCode Status, string Text)> Post(HttpClient web, string path, JsonNode body)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var response = await web.PostAsJsonAsync(path, body, stop.Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(stop.Token));
    }

    static bool Leaks(string text) => text.Contains("zzsecret", StringComparison.OrdinalIgnoreCase);

    async Task Attack(Person who)
    {
        app_organization = who.Role == "member" ? who.OrganizationId : app.Owner.OrganizationId;
        var before = await app.VictimRows(who.ProjectId);
        List<string> problems = [];
        foreach (var entry in RpcHost.Entries.Values.Where(e => e.Scope != Scope.Public).OrderBy(e => e.Path))
        {
            if (NotExercised.ContainsKey(entry.Path)) continue;
            var input = Input(entry, who);
            // What is sent must get past reading and checking, or the refusal proves nothing about ownership.
            if (entry.Input is not null)
            {
                try { Guard.Validate(input.Deserialize(entry.Input, Json.Options)); }
                catch (Exception e) { problems.Add($"{entry.Path}: the test's input is not accepted: {e.Message}"); continue; }
            }
            // 1. The victim's project.
            var direct = input.DeepClone().AsObject();
            direct["projectId"] = Victim;
            var (status, text) = await Post(who.Web, "/api/rpc/" + entry.Path, direct);
            if (entry.Scope == Scope.Project && status != HttpStatusCode.NotFound) problems.Add($"{entry.Path} with their projectId: {(int)status} {text}");
            if (Leaks(text)) problems.Add($"{entry.Path} with their projectId leaks: {text}");
            // 2. One's own project, their other ids.
            // Archiving one's own project is allowed, and would make every later call "not found".
            if (entry.Path == "projects/archiveProject") continue;
            if (entry.Scope == Scope.Project) input["projectId"] = who.ProjectId;
            (status, text) = await Post(who.Web, "/api/rpc/" + entry.Path, input);
            if (Leaks(text)) problems.Add($"{entry.Path} with their ids leaks: {text}");
        }
        var lost = before.Except(await app.VictimRows(who.ProjectId)).ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(lost.Count == 0, "Changed or removed:\n" + string.Join("\n", lost));
    }

    [Fact] public Task Another_organization_reads_and_changes_nothing() => Attack(app.Stranger);

    [Fact] public Task A_member_reads_and_changes_nothing_of_projects_they_were_not_given() => Attack(app.Member);

    [Fact]
    public async Task Signed_out_callers_get_nothing()
    {
        var anonymous = app.CreateClient(new() { AllowAutoRedirect = false });
        foreach (var entry in RpcHost.Entries.Values.Where(e => e.Scope != Scope.Public))
        {
            var (status, text) = await Post(anonymous, "/api/rpc/" + entry.Path, new JsonObject { ["projectId"] = Victim });
            Assert.True(status == HttpStatusCode.Unauthorized && !Leaks(text), $"{entry.Path}: {(int)status} {text}");
        }
        foreach (var path in new[] { "/r/aaaaaaaa-aaaa-4aaa-8aaa-000000000008", $"/api/ai-visibility/download?projectId={Victim}&exportId={Guid1}.csv", $"/api/local-seo/maps/{Victim}/1/0/0" })
        {
            var response = await anonymous.GetAsync(path);
            Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect, $"{path}: {(int)response.StatusCode}");
            Assert.False(Leaks(await response.Content.ReadAsStringAsync()), path);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/mcp", new { })).StatusCode);
    }

    // ---- MCP tools

    static JsonNode? Argument(string tool, string name, JsonObject schema)
    {
        if (Foreign(tool, name) is { } foreign) return foreign;
        if (schema["enum"] is JsonArray choices) return choices[0]!.DeepClone();
        if (schema["const"] is { } only) return only.DeepClone();
        if ((schema["anyOf"] ?? schema["oneOf"]) is JsonArray any) return Argument(tool, name, any[0]!.AsObject());
        var type = schema["type"] is JsonArray types ? (string?)types[0] : (string?)schema["type"];
        return type switch
        {
            "integer" or "number" => JsonValue.Create((int)Math.Max((double?)schema["minimum"] ?? 1, 1)),
            "boolean" => true,
            "array" => new JsonArray(Enumerable.Range(0, Math.Max((int?)schema["minItems"] ?? 1, 1)).Select(_ => Argument(tool, name.TrimEnd('s'), schema["items"]?.AsObject() ?? new JsonObject { ["type"] = "string" })).ToArray()),
            "object" => Arguments(tool, schema),
            _ => (string?)schema["format"] == "uuid" ? Guid1
                : name.Contains("url", StringComparison.OrdinalIgnoreCase) || name is "domain" or "website" or "target" ? "http://127.0.0.1:1/"
                : Fitting((string?)schema["pattern"], (int?)schema["minLength"] ?? 0) ?? "x",
        };
    }

    static JsonObject Arguments(string tool, JsonObject schema)
    {
        var required = (schema["required"] as JsonArray)?.Select(r => (string)r!).ToHashSet() ?? [];
        var made = new JsonObject();
        foreach (var (name, property) in schema["properties"] as JsonObject ?? [])
            if (required.Contains(name) || Foreign(tool, name) is not null || name is "patch" or "prompts")
                made[name] = Argument(tool, name, property!.AsObject());
        return made;
    }

    [Fact]
    public async Task MCP_tools_keep_organizations_and_projects_apart()
    {
        var before = await app.VictimRows(app.Member.ProjectId);
        List<string> problems = [];
        foreach (var who in new[] { app.Stranger, app.Member })
            foreach (var tool in ToolHost.Tools)
            {
                var name = tool.Tool.Name;
                if (NotExercised.ContainsKey(name)) continue;
                var args = Arguments(name, tool.Schema);
                var wrong = Schema.Check(tool.Schema, args);
                if (wrong.Count > 0) { problems.Add($"{name}: the test's arguments are not accepted: {string.Join("; ", wrong)}"); continue; }
                foreach (var project in name == "archive_project" ? [Victim] : tool.NeedsProject ? new[] { Victim, who.ProjectId } : [""])
                {
                    var sent = args.DeepClone().AsObject();
                    if (tool.NeedsProject) sent["projectId"] = project;
                    using var scope = app.Services.CreateScope();
                    using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                    var done = await ToolHost.Run(tool, sent, new Ctx(who.UserId, who.Email, who.OrganizationId, who.Role), scope.ServiceProvider, "http://localhost", "test", stop.Token);
                    if (project == Victim && !done.Failed) problems.Add($"{who.Role} {name} with their projectId worked: {done.Text}");
                    if (Leaks(done.Text) || Leaks(done.Data?.ToJsonString() ?? "")) problems.Add($"{who.Role} {name} leaks: {done.Text}");
                }
            }
        var lost = before.Except(await app.VictimRows(app.Member.ProjectId)).ToList();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(lost.Count == 0, "Changed or removed:\n" + string.Join("\n", lost));
    }

    [Fact]
    public async Task An_API_key_works_only_inside_its_own_organization()
    {
        var (status, text) = await Post(app.Stranger.Web, "/api/auth/api-key/create", new JsonObject { ["name"] = "theirs" });
        Assert.Equal(HttpStatusCode.OK, status);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", (string)JsonNode.Parse(text)!["key"]!);
        client.DefaultRequestHeaders.Add("Accept", "application/json, text/event-stream");
        foreach (var call in new[] { ("list_projects", new JsonObject()), ("get_report", new JsonObject { ["projectId"] = Victim, ["reportId"] = "aaaaaaaa-aaaa-4aaa-8aaa-000000000008" }) })
        {
            var response = await client.PostAsJsonAsync("/mcp", new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = call.Item1, ["arguments"] = call.Item2 } });
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, body);
            Assert.False(Leaks(body), body);
        }
    }

    // ---- Addresses outside /api/rpc

    [Fact]
    public async Task Files_links_embeds_and_account_addresses_refuse_a_stranger()
    {
        var web = app.Stranger.Web;
        var before = await app.VictimRows();
        foreach (var path in new[]
        {
            "/r/aaaaaaaa-aaaa-4aaa-8aaa-000000000008", "/r/aaaaaaaa-aaaa-4aaa-8aaa-000000000008?print=1", $"/api/ai-visibility/download?projectId={Victim}&exportId={Guid1}.csv",
            $"/api/ai-visibility/download?projectId={app.Stranger.ProjectId}&exportId={Uri.EscapeDataString($"../{Victim}/{Guid1}.csv")}",
            $"/api/local-seo/maps/{Victim}/1/0/0", "/api/auth/organization/get-invitation?id=aaaaaaaa-aaaa-4aaa-8aaa-000000000024", "/api/auth/api-key/list",
        })
        {
            var response = await web.GetAsync(path);
            var text = await response.Content.ReadAsStringAsync();
            Assert.False(Leaks(text), path + " " + text);
            if (!path.EndsWith("list")) Assert.False(response.IsSuccessStatusCode, path + " " + text);
        }
        var organization = app.Owner.OrganizationId;
        foreach (var (path, body) in new (string, object)[]
        {
            ("accept-invitation", new { invitationId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000024" }), ("reject-invitation", new { invitationId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000024" }),
            ("cancel-invitation", new { invitationId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000024" }), ("remove-member", new { memberIdOrEmail = app.OwnerMemberId, organizationId = organization }),
            ("remove-member", new { memberIdOrEmail = app.Member.Email, organizationId = organization }), ("remove-member", new { memberIdOrEmail = app.Member.Email }),
            ("update", new { data = new { name = "taken" }, organizationId = organization }),
        })
        {
            var response = await web.PostAsJsonAsync("/api/auth/organization/" + path, body);
            Assert.False(response.IsSuccessStatusCode, path + " " + await response.Content.ReadAsStringAsync());
        }
        Assert.False((await web.PostAsJsonAsync("/api/auth/api-key/delete", new { keyId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000023" })).IsSuccessStatusCode);

        // Their own embed link, asked for the victim's trackers and reports.
        var (status, made) = await Post(web, "/api/rpc/embeds/setEmbedLink", new JsonObject { ["projectId"] = app.Stranger.ProjectId, ["enabled"] = true });
        Assert.True(status == HttpStatusCode.OK, made);
        var token = (string)JsonNode.Parse(made)!["token"]!;
        var visitor = app.CreateClient();
        foreach (var query in new[] { "trackers", "positions", "distribution", "performance", "breakdown", "keywords", "prompts", "visibility" })
        {
            var input = new JsonObject { ["projectId"] = Victim, ["configId"] = "aaaaaaaa-aaaa-4aaa-8aaa-000000000009", ["device"] = "desktop", ["runId"] = "aaaaaaaa-aaaa-4aaa-8aaa-000000000019", ["promptId"] = "aaaaaaaa-aaaa-4aaa-8aaa-000000000018" };
            var (_, text) = await Post(visitor, $"/e/{token}/data", new JsonObject { ["query"] = query, ["input"] = input });
            Assert.False(Leaks(text), query + " " + text);
        }
        Assert.Empty(before.Except(await app.VictimRows()));
    }

    // ---- Roles

    [Fact]
    public async Task Each_role_may_do_exactly_what_the_table_says()
    {
        // function, input, owner, admin, member
        var rows = new (string Function, JsonObject Input, bool? Owner, bool? Admin, bool Member)[]
        {
            ("projects/createProject", new() { ["name"] = "role check" }, true, true, false),
            ("projects/archiveProject", new(), null, null, false), // not run for those who may: it would archive the project
            ("projects/restoreProject", new() { ["archivedProjectId"] = "none" }, true, true, false),
            ("projects/deleteArchivedProject", new() { ["archivedProjectId"] = "none" }, true, true, false),
            ("audit/deleteAudit", new() { ["auditId"] = "none" }, true, true, false),
            ("billing/getBillingUsage", new() { ["timezone"] = "UTC" }, true, true, false),
            ("organization/sendTeamInvitation", new() { ["email"] = "owner@example.com" }, true, true, false),
            ("organization/setMemberAccess", new() { ["memberId"] = "none" }, true, true, false),
            ("organization/transferOwnership", new() { ["memberId"] = "none" }, true, false, false),
            ("embeds/getEmbedLink", new(), true, true, false),
            ("embeds/setEmbedLink", new() { ["enabled"] = false }, true, true, false),
            ("crawlerAccess/saveCrawlerCredential", new() { ["host"] = "x", ["signatureInput"] = "x", ["signature"] = "x" }, true, true, false),
            ("crawlerAccess/deleteCrawlerCredential", new() { ["id"] = "none" }, true, true, false),
            ("gsc/disconnectGsc", new(), true, true, false),
            ("ga4/disconnectGa4", new(), true, true, false),
            ("posthog/disconnectPosthog", new(), true, true, false),
            ("integrations/test", new() { ["id"] = "none" }, true, true, false),
            ("integrations/save", new() { ["id"] = "none", ["values"] = new JsonObject() }, true, true, false),
            ("integrations/remove", new() { ["id"] = "none" }, true, true, false),
        };
        List<string> problems = [];
        foreach (var row in rows)
            foreach (var (who, may) in new[] { (app.Owner, row.Owner), (app.Admin, row.Admin), (app.Member, row.Member) })
            {
                if (may is null) continue;
                var input = row.Input.DeepClone().AsObject();
                if (RpcHost.Entries[row.Function].Scope == Scope.Project) input["projectId"] = app.Owner.ProjectId;
                var (status, text) = await Post(who.Web, "/api/rpc/" + row.Function, input);
                if (may == (status == HttpStatusCode.Forbidden)) problems.Add($"{who.Role} {row.Function}: {(int)status} {text}");
            }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---- Keys

    [Fact]
    public async Task Keys_are_changed_only_by_a_teams_admins_and_never_shown_to_others()
    {
        const string key = "sk-or-v1-0123456789abcdefSECRETTAIL";
        await app.Call("integrations/save", new { id = "google-signin", values = new Dictionary<string, string> { ["Google:ClientId"] = "123-abc.apps.googleusercontent.com", ["Google:ClientSecret"] = "GOCSPX-verysecrettail" }, anyway = true });
        foreach (var who in new[] { app.Stranger, app.Member })
        {
            var (status, text) = await Post(who.Web, "/api/rpc/integrations/list", new JsonObject());
            Assert.Equal(HttpStatusCode.OK, status);
            // Another team's owner manages that team's own keys. A member manages none.
            Assert.Equal(who == app.Stranger, (bool)JsonNode.Parse(text)!["canManage"]!);
            // Not the key, not its last letters, not the addresses and account names typed beside it.
            Assert.DoesNotContain("tail", text);
            Assert.DoesNotContain("123-abc", text);
            Assert.DoesNotContain("installers", text);
        }
        foreach (var function in new[] { "integrations/save", "integrations/test", "integrations/remove" })
        {
            var (status, text) = await Post(app.Member.Web, "/api/rpc/" + function, new JsonObject { ["id"] = "ai", ["values"] = new JsonObject { ["OpenRouter:ApiKey"] = key }, ["anyway"] = true });
            Assert.True(status == HttpStatusCode.Forbidden, $"{function}: {(int)status} {text}");
        }
        var mine = (await app.Call("integrations/list")).ToJsonString();
        Assert.DoesNotContain("verysecrettail", mine);
        Assert.DoesNotContain("installers-bing-key", mine);
    }

    [Fact]
    public async Task Another_organization_cannot_read_the_installers_Bing_account()
    {
        await Post(app.Stranger.Web, "/api/rpc/projects/updateProject", new JsonObject { ["projectId"] = app.Stranger.ProjectId, ["name"] = "Copy", ["domain"] = "their-rival.test" });
        foreach (var function in new[] { "bing/getSearches", "bing/refreshLinks" })
        {
            var (_, text) = await Post(app.Stranger.Web, "/api/rpc/" + function, new JsonObject { ["projectId"] = app.Stranger.ProjectId });
            Assert.Contains("Connect Bing", text);
        }
    }
}
