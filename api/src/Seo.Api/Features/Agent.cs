using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Mcp;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The in-app chat: one private conversation per person and project.</summary>
public partial class Agent(SeoDb db, IServiceScopeFactory scopes, OpenRouter router)
{
    public const string Running = "running", Complete = "complete", Stopped = "stopped", Interrupted = "interrupted", Failed = "failed";
    const int PageSize = 20;
    static readonly TimeSpan Longest = TimeSpan.FromMinutes(60);
    static readonly ConcurrentDictionary<string, CancellationTokenSource> Working = new();

    public record Cursor([property: MaxLength(40)] string UpdatedAt, int Position, Guid Id)
    {
        public static Cursor Of(AgentTurn t) => new(t.UpdatedAt, t.Position, Guid.Parse(t.Id));
    }
    public record Paging(Cursor? Before, Cursor? After, Cursor? From);
    public record HistoryInput([property: MaxLength(180)] string? Query, Paging? Page);
    public record History(IReadOnlyList<Turn> Turns, Cursor? Older, Cursor? Newer);
    public record UpdatesInput([property: Required, MinLength(1), MaxLength(PageSize)] Guid[] Ids);
    public record ParentInput(Guid? ParentId);
    public record TurnInput(Guid Id);
    public record RateInput(Guid Id, [property: RegularExpression("up|down")] string? Rating);
    public record SendInput(Guid? ParentId, Guid Id, [property: Required, MaxLength(12000)] string Text, Guid? ReplyToId, string? Skill);

    /// <summary>One question and its answer. Lock it to read or change it while the answer is being written.</summary>
    public class Turn
    {
        public required string UpdatedAt { get; set; }
        public required int Position { get; init; }
        public required string Id { get; init; }
        public string? StartedAt { get; init; }
        public string? Rating { get; init; }
        public required string Question { get; init; }
        public string Answer { get; set; } = "";
        public string Status { get; set; } = Running;
        public JsonArray Activity { get; init; } = [];
        public string? Error { get; set; }
        public static Turn Of(AgentTurn t) => new() { UpdatedAt = t.UpdatedAt, Position = t.Position, Id = t.Id, StartedAt = t.StartedAt, Rating = t.Rating, Question = t.Question, Answer = t.Answer, Status = t.Status, Activity = JsonNode.Parse(t.Activity) as JsonArray ?? [], Error = t.Error };
    }

    static IQueryable<AgentTurn> Mine(SeoDb db, Ctx ctx) => db.AgentTurns.Where(t => t.Thread.UserId == ctx.UserId && t.Thread.ProjectId == ctx.ProjectId);
    static Expression<Func<AgentTurn, bool>> Earlier(Cursor c)
    {
        var id = c.Id.ToString();
        return t => t.UpdatedAt.CompareTo(c.UpdatedAt) < 0 || t.UpdatedAt == c.UpdatedAt && (t.Position < c.Position || t.Position == c.Position && t.Id.CompareTo(id) < 0);
    }
    static Expression<Func<AgentTurn, bool>> Later(Cursor c, bool same)
    {
        var id = c.Id.ToString();
        return t => t.UpdatedAt.CompareTo(c.UpdatedAt) > 0 || t.UpdatedAt == c.UpdatedAt && (t.Position > c.Position || t.Position == c.Position && (t.Id.CompareTo(id) > 0 || same && t.Id == id));
    }
    static IQueryable<AgentTurn> Newest(IQueryable<AgentTurn> q) => q.OrderByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Position).ThenByDescending(t => t.Id);

    /// <summary>The newest turn, marked interrupted when whatever was answering it is clearly gone.</summary>
    static async Task<AgentTurn?> Latest(SeoDb db, Ctx ctx)
    {
        var last = await Newest(Mine(db, ctx)).AsNoTracking().FirstOrDefaultAsync();
        if (last?.Status == Running && last.UpdatedAt.CompareTo(Clock.Iso(Clock.Now().AddSeconds(-45))) < 0
            && await db.AgentTurns.Where(t => t.Id == last.Id && t.Status == Running && t.UpdatedAt == last.UpdatedAt).ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, Interrupted)) > 0) last.Status = Interrupted;
        return last;
    }

    public static async Task<History> Find(SeoDb db, Ctx ctx, HistoryInput input)
    {
        var (page, text) = (input.Page, input.Query?.Trim());
        if (page is null && string.IsNullOrEmpty(text)) await Latest(db, ctx);
        var all = Mine(db, ctx).AsNoTracking();
        var found = all;
        if (!string.IsNullOrEmpty(text)) { var like = $"%{Regex.Replace(text, "[!%_]", "!$0")}%"; found = found.Where(t => EF.Functions.ILike(t.Question, like, "!") || EF.Functions.ILike(t.Answer, like, "!")); }
        var start = page?.After ?? page?.From;
        if (start is not null)
        {
            var rows = await found.Where(Later(start, page!.From is not null)).OrderBy(t => t.UpdatedAt).ThenBy(t => t.Position).ThenBy(t => t.Id).Take(PageSize + 1).ToListAsync();
            var shown = rows.Take(PageSize).ToList();
            var older = shown.Count > 0 && (page.From is null || await all.AnyAsync(Earlier(page.From))) ? Cursor.Of(shown[0]) : null;
            return new(shown.Select(Turn.Of).ToList(), older, rows.Count > PageSize ? Cursor.Of(shown[^1]) : null);
        }
        if (page?.Before is { } before) found = found.Where(Earlier(before));
        var recent = await Newest(found).Take(PageSize + 1).ToListAsync();
        var kept = recent.Take(PageSize).Reverse().ToList();
        return new(kept.Select(Turn.Of).ToList(), recent.Count > PageSize ? Cursor.Of(kept[0]) : null, page is not null && kept.Count > 0 ? Cursor.Of(kept[^1]) : null);
    }

    [Rpc("agent/getAgentAccess")]
    public bool Access(Ctx ctx) => true;

    [Rpc("agent/getChatHistory")]
    public Task<History> GetHistory(Ctx ctx, HistoryInput input) => Find(db, ctx, input);

    [Rpc("agent/getChatUpdates")]
    public async Task<IReadOnlyList<Turn>> Updates(Ctx ctx, UpdatesInput input)
    {
        await Latest(db, ctx);
        var ids = input.Ids.Select(i => i.ToString()).ToArray();
        return (await Newest(Mine(db, ctx).AsNoTracking().Where(t => ids.Contains(t.Id))).ToListAsync()).AsEnumerable().Reverse().Select(Turn.Of).ToList();
    }

    [Rpc("agent/rateAgentReply")]
    public async Task Rate(Ctx ctx, RateInput input)
    {
        var id = input.Id.ToString();
        if (await Mine(db, ctx).Where(t => t.Id == id && t.Status == Complete).ExecuteUpdateAsync(s => s.SetProperty(t => t.Rating, input.Rating)) == 0) throw AppError.NotFound();
    }

    [Rpc("agent/stopReply")]
    public async Task Stop(Ctx ctx, TurnInput input)
    {
        var id = input.Id.ToString();
        if ((await Latest(db, ctx))?.Id != id) throw new AppError("CONFLICT");
        var now = Clock.NowIso();
        await db.AgentTurns.Where(t => t.Id == id && t.Status == Running).ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, Stopped).SetProperty(t => t.UpdatedAt, now));
        if (Working.TryGetValue(id, out var work)) work.Cancel();
    }

    [Rpc("agent/sendMessage")]
    public async Task<IResult> Send(Ctx ctx, SendInput input, HttpContext http)
    {
        var text = input.Text.Trim();
        if (text == "") throw AppError.Invalid("Write a message first.");
        if (input.Skill is not null && !AgentSkills.All.ContainsKey(input.Skill)) throw AppError.Invalid("There is no such skill.");
        // A key or password must never reach a model or be kept in the chat; the browser normally catches it first.
        var (masked, secret) = Integrations.KeyShapes.Mask(text);
        text = masked;
        var last = await Latest(db, ctx);
        if (last?.Id != input.ParentId?.ToString() || last?.Status == Running) throw new AppError("CONFLICT");
        var previous = (await Newest(Mine(db, ctx).AsNoTracking()).Take(8).ToListAsync()).AsEnumerable().Reverse().Select(Turn.Of).ToList();
        Turn? replyTo = null;
        if (input.ReplyToId?.ToString() is { } reply)
        {
            replyTo = previous.FirstOrDefault(t => t.Id == reply) ?? (await Mine(db, ctx).AsNoTracking().FirstOrDefaultAsync(t => t.Id == reply) is { } old ? Turn.Of(old) : throw AppError.NotFound());
            previous.RemoveAll(t => t.Id == reply);
        }
        var now = Clock.NowIso();
        var turn = new Turn { Id = input.Id.ToString(), Question = text, Position = last is null ? 0 : last.Position + 1, StartedAt = now, UpdatedAt = now };
        if (replyTo is not null) turn.Activity.Add(new JsonObject { ["quote"] = true, ["title"] = replyTo.Question[..Math.Min(180, replyTo.Question.Length)] });
        else if (input.Skill is not null) turn.Activity.Add(new JsonObject { ["starter"] = input.Skill, ["title"] = $"Selected {input.Skill.Replace('-', ' ')} skill" });

        // Some things are answered by the app itself, with any model and with none.
        await using (var own = scopes.CreateAsyncScope())
            if (await AgentAnswers.For(own.ServiceProvider, ctx, text, secret, router.Configured) is { } ready)
            {
                (turn.Answer, turn.Status) = (ready.Answer, Complete);
                if (ready.Item is { } item) turn.Activity.Add(item);
            }

        var thread = last?.ThreadId ?? await Thread(ctx);
        if (await db.Database.ExecuteSqlAsync($"insert into agent_turns (id, thread_id, position, question, answer, activity, status, started_at, updated_at) values ({turn.Id}, {thread}, {turn.Position}, {text}, {turn.Answer}, {turn.Activity.ToJsonString()}, {turn.Status}, {now}, {now}) on conflict do nothing") == 0) throw new AppError("CONFLICT");
        if (turn.Status == Complete)
        {
            var done = Channel.CreateUnbounded<string>();
            done.Writer.TryWrite(JsonSerializer.Serialize(turn, Json.Options));
            done.Writer.Complete();
            return new Stream(done.Reader);
        }

        // The answer is written whether or not the page stays open.
        var lines = Channel.CreateUnbounded<string>();
        var baseUrl = $"{http.Request.Scheme}://{http.Request.Host}";
        var work = Working[turn.Id] = new CancellationTokenSource(Longest);
        _ = Task.Run(() => Work(ctx, turn, input.Skill, previous, replyTo, baseUrl, lines.Writer, work));
        return new Stream(lines.Reader);
    }

    class Stream(ChannelReader<string> lines) : IResult
    {
        public async Task ExecuteAsync(HttpContext http)
        {
            http.Response.ContentType = "application/x-ndjson";
            http.Response.Headers.CacheControl = "no-store";
            http.Response.Headers["X-Accel-Buffering"] = "no";
            await foreach (var line in lines.ReadAllAsync(http.RequestAborted))
            {
                await http.Response.WriteAsync(line + "\n", http.RequestAborted);
                await http.Response.Body.FlushAsync(http.RequestAborted);
            }
        }
    }

    async Task<string> Thread(Ctx ctx)
    {
        var id = $"{Uri.EscapeDataString(ctx.ProjectId)}:{ctx.UserId}";
        await db.Database.ExecuteSqlAsync($"insert into agent_threads (id, project_id, user_id, title) values ({id}, {ctx.ProjectId}, {ctx.UserId}, 'Agent') on conflict do nothing");
        return id;
    }

    async Task Work(Ctx ctx, Turn turn, string? skill, List<Turn> previous, Turn? replyTo, string baseUrl, ChannelWriter<string> lines, CancellationTokenSource work)
    {
        var (sentAt, sent) = (DateTime.MinValue, 0);
        void Update(bool flush = false)
        {
            lock (turn)
            {
                if (!flush && (DateTime.UtcNow - sentAt).TotalMilliseconds < 60) return;
                var line = JsonSerializer.SerializeToNode(turn, Json.Options)!;
                line["answer"] = turn.Answer[sent..];
                lines.TryWrite(line.ToJsonString());
                (sentAt, sent) = (DateTime.UtcNow, turn.Answer.Length);
            }
        }
        await using var scope = scopes.CreateAsyncScope();
        var log = scope.ServiceProvider.GetRequiredService<ILogger<Agent>>();
        using var beat = new CancellationTokenSource();
        var heart = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    await Task.Delay(3000, beat.Token);
                    if (!await Save(turn)) { work.Cancel(); return; }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { log.LogError(e, "Saving a reply failed"); work.Cancel(); }
        });
        var status = Complete;
        try
        {
            Update(true);
            await ActivatorUtilities.CreateInstance<AgentRun>(scope.ServiceProvider).Answer(ctx, turn, skill, previous, replyTo, baseUrl, Update, () => Save(turn), work.Token);
            work.Token.ThrowIfCancellationRequested();
        }
        catch (Exception e)
        {
            status = work.IsCancellationRequested ? Interrupted : Failed;
            if (status == Failed)
            {
                lock (turn) turn.Error = (e as AppError)?.Code ?? "INTERNAL_ERROR";
                if (e is not AppError) log.LogError(e, "A chat reply failed"); else log.LogWarning("A chat reply failed: {Message}", e.Message);
            }
        }
        finally { beat.Cancel(); await heart; Working.TryRemove(turn.Id, out _); }
        try
        {
            lock (turn) turn.Status = status;
            // Stop had the last word when the row is no longer running.
            if (!await Save(turn)) lock (turn) turn.Status = Stopped;
            Update(true);
        }
        catch (Exception e) { log.LogError(e, "Saving the end of a reply failed"); }
        finally { lines.Complete(); }
    }

    /// <summary>Writes what there is so far. False once the turn is no longer running.</summary>
    async Task<bool> Save(Turn turn)
    {
        await using var scope = scopes.CreateAsyncScope();
        var own = scope.ServiceProvider.GetRequiredService<SeoDb>();
        string status, answer, activity, now; string? error;
        lock (turn) (status, answer, activity, error, now) = (turn.Status, turn.Answer, turn.Activity.ToJsonString(), turn.Error, turn.UpdatedAt = Clock.NowIso());
        if (await own.AgentTurns.Where(t => t.Id == turn.Id && t.Status == Running).ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, status).SetProperty(t => t.Answer, answer).SetProperty(t => t.Activity, activity).SetProperty(t => t.Error, error).SetProperty(t => t.UpdatedAt, now)) > 0) return true;
        // Keep the record of what a stopped reply had already done.
        if (status != Running) await own.AgentTurns.Where(t => t.Id == turn.Id && (t.Status == Stopped || t.Status == Interrupted)).ExecuteUpdateAsync(s => s.SetProperty(t => t.Activity, activity));
        return false;
    }

    // ---- The question offered under the last answer

    [GeneratedRegex(@"^[^\r\n?？؟]+[?？؟]$")] private static partial Regex OneQuestion();

    [Rpc("agent/getSuggestedQuestion")]
    public async Task<string?> Suggest(Ctx ctx, ParentInput input, CancellationToken stop)
    {
        var recent = await Newest(Mine(db, ctx).AsNoTracking()).Take(3).ToListAsync();
        var last = recent.FirstOrDefault();
        if (last?.Id != input.ParentId?.ToString() || last?.Status == Running) return null;
        var position = last?.Position ?? -1;
        var id = last?.ThreadId ?? await Thread(ctx);
        var thread = await db.AgentThreads.AsNoTracking().SingleAsync(t => t.Id == id, stop);
        if (thread.SuggestionPosition == position && thread.SuggestionStartedAt is null) return thread.SuggestedQuestion;
        if (!router.Configured) return null;
        // One page at a time asks; a claim left behind runs out after a minute.
        var (stamp, stale) = (Clock.NowIso(), Clock.Iso(Clock.Now().AddMinutes(-1)));
        if (await db.AgentThreads.Where(t => t.Id == id && (t.SuggestionPosition == null || t.SuggestionPosition < position || t.SuggestionPosition == position && t.SuggestionStartedAt!.CompareTo(stale) < 0))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.SuggestionPosition, position).SetProperty(t => t.SuggestionStartedAt, stamp).SetProperty(t => t.SuggestedQuestion, (string?)null), stop) == 0) return null;
        var sections = await db.ProjectContextSections.Where(s => s.ProjectId == ctx.ProjectId && (s.Key == "current_goal" || s.Key == "business_overview")).ToDictionaryAsync(s => s.Key, s => s.Content, stop);
        var asked = recent.Select(t => t.Question[..Math.Min(250, t.Question.Length)]).ToArray();
        string? question = null;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(router.Allow(TimeSpan.FromSeconds(12)));
            var message = await router.Chat(new()
            {
                ["messages"] = new JsonArray(OpenRouter.Said("system", AgentPrompts.Suggest), OpenRouter.Said("user", Json.Write(new
                {
                    site = ctx.Project.Domain ?? ctx.Project.Name, language = ctx.Project.LanguageCode, goal = sections.GetValueOrDefault("current_goal"), business = sections.GetValueOrDefault("business_overview"), recentQuestionsNewestFirst = asked,
                    recentlySavedKeywords = await db.SavedKeywords.Where(k => k.ProjectId == ctx.ProjectId).OrderByDescending(k => k.CreatedAt).Take(5).Select(k => k.Keyword).ToListAsync(stop), topics = ctx.Project.AiResearchKeywords,
                }))),
                ["max_tokens"] = 384, ["reasoning_effort"] = "low",
            }, "agent_suggested_question", limit.Token);
            var text = message["content"].Text()?.Trim() ?? "";
            if (text.Length is >= 8 and <= 100 && OneQuestion().IsMatch(text) && !asked.Contains(text)) question = text;
        }
        catch (Exception e) when (e is AppError or OperationCanceledException) { }
        await db.AgentThreads.Where(t => t.Id == id && t.SuggestionPosition == position && t.SuggestionStartedAt == stamp).ExecuteUpdateAsync(s => s.SetProperty(t => t.SuggestedQuestion, question).SetProperty(t => t.SuggestionStartedAt, (string?)null), CancellationToken.None);
        return question;
    }
}
