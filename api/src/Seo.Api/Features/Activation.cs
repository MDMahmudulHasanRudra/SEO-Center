using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>Remembers the first time something was done, for the setup steps on the dashboard.</summary>
public class Activation(SeoDb db)
{
    public Task Research(string projectId, string step)
    {
        var now = Clock.NowIso();
        return step == "competitor"
            ? db.Database.ExecuteSqlAsync($"insert into project_activation_state (project_id, competitor_step_clicked_at, updated_at) values ({projectId}, {now}, {now}) on conflict (project_id) do update set competitor_step_clicked_at = coalesce(project_activation_state.competitor_step_clicked_at, excluded.competitor_step_clicked_at)")
            : db.Database.ExecuteSqlAsync($"insert into project_activation_state (project_id, keyword_step_clicked_at, updated_at) values ({projectId}, {now}, {now}) on conflict (project_id) do update set keyword_step_clicked_at = coalesce(project_activation_state.keyword_step_clicked_at, excluded.keyword_step_clicked_at)");
    }
}
