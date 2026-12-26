using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

[Service]
public class OutreachJobs(SeoDb db, AutopilotState state, Outreach outreach, Replies replies, ILogger<OutreachJobs> log)
{
    [Every("*/3 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Send()
    {
        foreach (var project in await state.Projects(Half.Customers))
        {
            try
            {
                CostScope.Current = AutopilotState.Scope(project);
                // Never send without having read the answers first: somebody may have just said stop.
                await replies.Read(project);
                await outreach.Turn(project);
            }
            catch (Exception e) { log.LogError(e, "Outreach failed for project {Project}", project.Id); }
        }
    }

    [Every("1-59/5 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Answers()
    {
        // Also the paused and switched-off ones: a "stop" must be taken in whenever it comes.
        var ids = await db.Database.SqlQuery<string>($"select project_id as \"Value\" from autopilot union select project_id from lead_messages").ToListAsync();
        var read = new HashSet<string>();
        foreach (var project in await db.Projects.AsNoTracking().Where(p => ids.Contains(p.Id) && p.ArchivedAt == null).OrderBy(p => p.Id).ToListAsync())
        {
            try
            {
                CostScope.Current = AutopilotState.Scope(project);
                // Once per team, and counted only when it worked: nothing is answered without having read first.
                if (!read.Contains(project.OrganizationId)) await replies.Read(project);
                read.Add(project.OrganizationId);
                await replies.Process(project);
                await replies.Forms(project);
                await replies.SendAnswers(project);
            }
            catch (Exception e) { log.LogError(e, "Reading answers failed for project {Project}", project.Id); }
        }
    }
}
