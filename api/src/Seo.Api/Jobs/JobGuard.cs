using Hangfire;
using Hangfire.Common;
using Hangfire.Server;
using Hangfire.States;
using Npgsql;

namespace Seo.Api.Jobs;

/// <summary>
/// Two rules for every background job. A job the server lost is handed out again, so the same item (one website check,
/// one rank check) must never be worked on twice at once; and a job that keeps taking the server down is given up.
/// The lock is a database session lock: it goes away by itself when the process dies. Each running job holds one
/// extra database connection for it, at most one per worker (20).
/// </summary>
public class JobGuard(string connection) : JobFilterAttribute, IServerFilter
{
    public const int MostStarts = 5;
    const string Held = "job-lock";
    // Their own small pool, named so they can be told apart in pg_stat_activity.
    readonly string locks = new NpgsqlConnectionStringBuilder(connection) { ApplicationName = "seo-job-locks" }.ConnectionString;

    public void OnPerforming(PerformingContext context)
    {
        var job = context.BackgroundJob.Job;
        var starts = context.GetJobParameter<int>("Starts") + 1;
        context.SetJobParameter("Starts", starts);
        // Cancelled counts as over, so the stuck-job sweep then marks the item failed.
        if (starts > MostStarts) { context.Canceled = true; return; }
        if (job.Args.FirstOrDefault() is not string item) return;
        var key = $"job:{job.Type.Name}:{item}";
        var session = new NpgsqlConnection(locks);
        var held = false;
        try
        {
            session.Open();
            if (Run(session, "select pg_try_advisory_lock(hashtextextended($1, 0))", key) is true)
            {
                context.Items[Held] = (session, key);
                held = true;
                return;
            }
            context.Canceled = true;
            PutOff(context, session, job, item);
        }
        // Kept only while the job runs; anything else, errors included, gives it back.
        finally { if (!held) session.Dispose(); }
    }

    /// <summary>Schedules one copy for later, unless one is already waiting: copies must not pile up.</summary>
    static void PutOff(PerformingContext context, NpgsqlConnection session, Job job, string item)
    {
        // One at a time per step, so two copies cannot both find that none is waiting.
        using var turn = session.BeginTransaction();
        Run(session, "select pg_advisory_xact_lock(hashtextextended($1, 0))", $"wait:{job.Type.Name}.{job.Method.Name}:{item}");
        var waiting = Run(session, """
            select exists (select 1 from hangfire.job where statename = 'Scheduled' and strpos(arguments::text, $1) > 0
              and strpos(invocationdata::text, $2) > 0 and strpos(invocationdata::text, $3) > 0)
            """, item, job.Type.FullName!, $"\"{job.Method.Name}\"");
        if (waiting is not true) new BackgroundJobClient(context.Storage).Create(job, new ScheduledState(TimeSpan.FromSeconds(30)));
        turn.Commit();
    }

    // Closing a pooled connection keeps its session locks until the connection is used again, so unlock first.
    // If the connection broke, the server has already dropped the lock with the session.
    public void OnPerformed(PerformedContext context)
    {
        if (!context.Items.TryGetValue(Held, out var value)) return;
        var (session, key) = ((NpgsqlConnection, string))value!;
        using (session)
        {
            try { Run(session, "select pg_advisory_unlock(hashtextextended($1, 0))", key); }
            catch (Exception e) when (e is NpgsqlException or InvalidOperationException) { }
        }
    }

    static object? Run(NpgsqlConnection session, string sql, params string[] values)
    {
        using var command = new NpgsqlCommand(sql, session);
        foreach (var value in values) command.Parameters.Add(new() { Value = value });
        return command.ExecuteScalar();
    }
}
