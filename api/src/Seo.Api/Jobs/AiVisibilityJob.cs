using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

/// <summary>
/// Collects one AI visibility run. Checks started by a person are asked live; scheduled ones are queued at the lower price
/// and read back over the next half hour. Every answer is saved as it arrives, so a restart only asks for the missing ones.
/// </summary>
public class AiVisibilityJob(SeoDb db, AiCollector collector, AiVisibility tracking, Cache cache, IBackgroundJobClient jobs, IServiceScopeFactory scopes, ILogger<AiVisibilityJob> log)
{
    public const string NotArrived = "Our data provider hasn't returned this answer yet. We'll show it here if it arrives.";
    const int AtOnce = 6, Attempts = 3;
    static readonly TimeSpan CloseAfter = TimeSpan.FromMinutes(30), ReadUntil = TimeSpan.FromHours(24);

    /// <summary>Waiting: task id by observation. Tries: how often each was asked.</summary>
    public class State { public Dictionary<string, string> Waiting { get; set; } = []; public Dictionary<string, int> Tries { get; set; } = []; }
    record Question(string Id, string Engine, string Text);
    static string StateKey(string runId) => $"ai-run:{runId}";
    Task Save(string runId, State state) => cache.Set(StateKey(runId), state, TimeSpan.FromDays(2));

    [AutomaticRetry(Attempts = 0)]
    public async Task Begin(string runId)
    {
        if (await Open(runId) is not { } run) return;
        SetScope(run);
        try
        {
            if (await db.AiRuns.Where(r => r.Id == runId && (r.Status == "queued" || r.Status == "running")).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "running")) == 0) return;
            var state = await cache.Get<State>(StateKey(runId)) ?? new();
            var open = (await Pending(runId)).Where(q => !state.Waiting.ContainsKey(q.Id)).ToList();
            var brands = await tracking.Brands(run.Project);
            if (run.Trigger == "scheduled")
            {
                await Queue(run, open.Where(q => !AiEngines.UsesApi(q.Engine)).ToList(), state);
                open = open.Where(q => AiEngines.UsesApi(q.Engine)).ToList();
            }
            await Parallel.ForEachAsync(open, new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, async (q, stop) => await AskNow(run, q, brands, stop));
            if (state.Waiting.Count > 0) jobs.Schedule<AiVisibilityJob>(j => j.Collect(runId), TimeSpan.FromMinutes(2));
            else await Close(runId);
        }
        catch (Exception e)
        {
            if (!await db.AiRuns.AnyAsync(r => r.Id == runId)) { log.LogInformation("AI visibility run {Run} was deleted while it ran", runId); return; }
            log.LogError(e, "AI visibility run {Run} failed", runId);
            await db.AiObservations.Where(o => o.RunId == runId && o.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "failed").SetProperty(o => o.Error, "INTERNAL_ERROR"));
            await Close(runId);
        }
    }

    async Task AskNow(AiRun run, Question q, List<AiVisibility.Brand> brands, CancellationToken stop)
    {
        for (var attempt = 1; ; attempt++)
        {
            var outcome = await collector.Ask(q.Engine, q.Text, run.LocationCode, run.LanguageCode, stop: stop);
            if (outcome is { Answer: null, Retry: true } && attempt < Attempts) { await Task.Delay(TimeSpan.FromSeconds(3), stop); continue; }
            // Several of these run side by side; each needs its own database session.
            using var scope = scopes.CreateScope();
            await Store(scope.ServiceProvider.GetRequiredService<SeoDb>(), q.Id, outcome, brands);
            return;
        }
    }

    async Task Queue(AiRun run, List<Question> questions, State state)
    {
        foreach (var batch in questions.GroupBy(q => q.Engine).SelectMany(g => g.Chunk(100)))
        {
            foreach (var q in batch) state.Tries[q.Id] = state.Tries.GetValueOrDefault(q.Id) + 1;
            var (posted, error) = (new Dictionary<string, string>(), "INTERNAL_ERROR");
            try { posted = await collector.Queue(batch[0].Engine, batch.Select(q => (q.Id, q.Text)), run.LocationCode, run.LanguageCode); }
            catch (AppError e) { log.LogWarning("Queueing AI questions failed: {Message}", e.Message); error = e.Code; }
            foreach (var (id, task) in posted) state.Waiting[id] = task;
            // Written down at once: a posted question is paid for.
            await Save(run.Id, state);
            var refused = batch.Where(q => !posted.ContainsKey(q.Id)).Select(q => q.Id).ToArray();
            if (refused.Length > 0) await Fail(db, refused, error);
        }
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task Collect(string runId)
    {
        try { await ReadAnswers(runId); }
        // The project was deleted while the answers were read: nothing to keep, nothing to try again.
        catch (Exception) when (!db.AiRuns.Any(r => r.Id == runId)) { log.LogInformation("AI visibility run {Run} was deleted while it ran", runId); }
    }

    async Task ReadAnswers(string runId)
    {
        if (await Open(runId) is not { } run || await cache.Get<State>(StateKey(runId)) is not { } state) { await Close(runId); return; }
        SetScope(run);
        var age = DateTime.UtcNow - Schedule.Parse(run.CreatedAt);
        var brands = await tracking.Brands(run.Project);
        var ids = state.Waiting.Keys.ToArray();
        // Answers that came after the run was closed are filled in too.
        var known = await db.AiObservations.Where(o => ids.Contains(o.Id) && (o.Status == "pending" || o.Error == NotArrived)).Select(o => new Question(o.Id, o.Engine, o.Prompt.Text)).ToDictionaryAsync(q => q.Id);
        foreach (var gone in ids.Where(id => !known.ContainsKey(id))) state.Waiting.Remove(gone);
        var again = new List<Question>();
        foreach (var batch in known.Values.Chunk(10))
            foreach (var (q, outcome) in await Task.WhenAll(batch.Select(async q => (q, await collector.Read(q.Engine, state.Waiting[q.Id])))))
            {
                if (outcome is null) continue;
                state.Waiting.Remove(q.Id);
                if (outcome is { Answer: null, Retry: true } && run.CompletedAt is null && state.Tries.GetValueOrDefault(q.Id) < Attempts) again.Add(q);
                else await Store(db, q.Id, outcome, brands);
            }
        await Save(runId, state);
        if (again.Count > 0) await Queue(run, again, state);
        if (run.CompletedAt is not null || state.Waiting.Count == 0 || age > CloseAfter)
        {
            await db.AiObservations.Where(o => o.RunId == runId && o.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "failed").SetProperty(o => o.Error, NotArrived));
            await Close(runId);
            if (state.Waiting.Count == 0 || age > ReadUntil) await cache.Remove(StateKey(runId));
            else jobs.Schedule<AiVisibilityJob>(j => j.Collect(runId), TimeSpan.FromMinutes(30));
            return;
        }
        jobs.Schedule<AiVisibilityJob>(j => j.Collect(runId), TimeSpan.FromMinutes(3));
    }

    Task<AiRun?> Open(string runId) => db.AiRuns.AsNoTracking().Include(r => r.Project).SingleOrDefaultAsync(r => r.Id == runId);
    // Not in Open: what an awaited method sets is gone when it returns.
    static void SetScope(AiRun run) => CostScope.Current = CostScope.For(run.Project.OrganizationId, run.Project);

    Task<List<Question>> Pending(string runId) => db.AiObservations.Where(o => o.RunId == runId && o.Status == "pending").Select(o => new Question(o.Id, o.Engine, o.Prompt.Text)).ToListAsync();
    static Task Fail(SeoDb db, string[] ids, string error) => db.AiObservations.Where(o => ids.Contains(o.Id) && o.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "failed").SetProperty(o => o.Error, error));

    static async Task Store(SeoDb db, string id, AiCollector.Outcome outcome, List<AiVisibility.Brand> brands)
    {
        if (outcome.Answer is not { } answer) { await Fail(db, [id], outcome.Error ?? "INTERNAL_ERROR"); return; }
        await using var change = await db.Database.BeginTransactionAsync();
        await db.AiSources.Where(s => s.ObservationId == id).ExecuteDeleteAsync();
        await db.AiMatches.Where(m => m.ObservationId == id).ExecuteDeleteAsync();
        db.AiSources.AddRange(answer.Citations.Select(c => new AiSource { Id = Guid.NewGuid().ToString(), ObservationId = id, Url = c.Url, Domain = c.Domain, Title = c.Title, Position = c.Position }));
        db.AiMatches.AddRange(brands.Select(b =>
        {
            var spans = AiAnswer.Mentions(answer.Text, AiVisibility.NamesOf(b));
            return new AiMatch { Id = Guid.NewGuid().ToString(), ObservationId = id, Name = b.Name, Domain = b.Domain, Own = b.Own, Mentioned = spans.Count > 0, Cited = answer.Citations.Any(c => Targets.Owns(b.Domain, c.Domain)), FirstMention = spans.FirstOrDefault()?.Start };
        }));
        await db.SaveChangesAsync();
        await db.AiObservations.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "completed").SetProperty(o => o.CollectedAt, answer.CollectedAt ?? Clock.NowIso())
            .SetProperty(o => o.AnswerMarkdown, answer.Markdown).SetProperty(o => o.Error, (string?)null));
        await change.CommitAsync();
        db.ChangeTracker.Clear();
    }

    async Task Close(string runId)
    {
        var rows = await db.AiObservations.Where(o => o.RunId == runId).Select(o => o.Status).ToListAsync();
        var done = rows.Count(s => s == "completed");
        var (status, now) = (done == rows.Count ? "completed" : done > 0 ? "partial" : "failed", Clock.NowIso());
        await db.AiRuns.Where(r => r.Id == runId).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, status).SetProperty(r => r.CompletedAt, r => r.CompletedAt ?? now));
    }

    /// <summary>Starts every scheduled check whose time has come.</summary>
    [DisableConcurrentExecution(60)]
    public async Task StartDue()
    {
        var now = Clock.NowIso();
        foreach (var (id, projectId, due, interval) in (await db.AiTrackers.Where(t => t.Enabled && t.NextCheckAt != null && t.NextCheckAt.CompareTo(now) <= 0 && t.Project.ArchivedAt == null)
            .OrderBy(t => t.NextCheckAt).Take(50).Select(t => new { t.Id, t.ProjectId, t.NextCheckAt, t.ScheduleInterval }).ToListAsync()).Select(t => (t.Id, t.ProjectId, t.NextCheckAt!, t.ScheduleInterval)))
        {
            var next = Schedule.After(interval, due);
            await db.AiTrackers.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.NextCheckAt, next).SetProperty(t => t.LastSkipReason, (string?)null));
            string problem;
            try { await tracking.Start(await db.Projects.AsNoTracking().SingleAsync(p => p.Id == projectId), (await tracking.Load(projectId))!, "scheduled"); continue; }
            catch (AiVisibilityError e) { problem = e.Message; }
            catch (Exception e) { log.LogError(e, "Scheduled AI visibility check of {Project} did not start", projectId); problem = "The scheduled check could not start."; }
            await db.AiTrackers.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.LastSkipReason, problem));
        }
    }

    /// <summary>Drops answers older than thirteen months.</summary>
    public Task DeleteOld()
    {
        var before = Clock.Iso(DateTime.UtcNow.AddMonths(-13));
        return db.AiRuns.Where(r => r.CreatedAt.CompareTo(before) < 0 && r.Status != "queued" && r.Status != "running").ExecuteDeleteAsync();
    }
}
