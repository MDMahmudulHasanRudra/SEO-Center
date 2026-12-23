using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("audit_schedules")]
[Index("NextRunAt", "ProjectId", Name = "audit_schedules_due_idx")]
public partial class AuditSchedule
{
    [Key]
    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("schedule_interval")]
    public string ScheduleInterval { get; set; } = null!;

    [Column("next_run_at")]
    public string? NextRunAt { get; set; }

    [Column("start_url")]
    public string StartUrl { get; set; } = null!;

    [Column("scope")]
    public string Scope { get; set; } = null!;

    [Column("max_pages")]
    public int MaxPages { get; set; }

    [Column("exclude_paths")]
    public string ExcludePaths { get; set; } = null!;

    [Column("render_java_script")]
    public bool RenderJavaScript { get; set; }

    [Column("lighthouse_strategy")]
    public string LighthouseStrategy { get; set; } = null!;

    [Column("last_scheduled_run_at")]
    public string? LastScheduledRunAt { get; set; }

    [Column("last_skip_reason")]
    public string? LastSkipReason { get; set; }

    [Column("retry_after")]
    public string? RetryAfter { get; set; }

    [Column("revision")]
    public int Revision { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("AuditSchedule")]
    public virtual Project Project { get; set; } = null!;
}
