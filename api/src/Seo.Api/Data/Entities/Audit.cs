using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("audits")]
[Index("ProjectId", Name = "audits_project_id_idx")]
[Index("StartedByUserId", Name = "audits_started_by_user_id_idx")]
public partial class Audit
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("started_by_user_id")]
    public string StartedByUserId { get; set; } = null!;

    [Column("start_url")]
    public string StartUrl { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("workflow_instance_id")]
    public string? WorkflowInstanceId { get; set; }

    [Column("config")]
    public string Config { get; set; } = null!;

    [Column("pages_crawled")]
    public int PagesCrawled { get; set; }

    [Column("pages_total")]
    public int PagesTotal { get; set; }

    [Column("lighthouse_total")]
    public int LighthouseTotal { get; set; }

    [Column("lighthouse_completed")]
    public int LighthouseCompleted { get; set; }

    [Column("lighthouse_failed")]
    public int LighthouseFailed { get; set; }

    [Column("current_phase")]
    public string? CurrentPhase { get; set; }

    [Column("started_at")]
    public string StartedAt { get; set; } = null!;

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [Column("error_code")]
    public string? ErrorCode { get; set; }

    [Column("error_detail")]
    public string? ErrorDetail { get; set; }

    [Column("failed_phase")]
    public string? FailedPhase { get; set; }

    [Column("trigger")]
    public string Trigger { get; set; } = null!;

    [Column("scheduled_for")]
    public string? ScheduledFor { get; set; }

    [InverseProperty("Audit")]
    public virtual ICollection<AuditIssue> AuditIssues { get; set; } = new List<AuditIssue>();

    [InverseProperty("Audit")]
    public virtual ICollection<AuditLighthouseResult> AuditLighthouseResults { get; set; } = new List<AuditLighthouseResult>();

    [InverseProperty("Audit")]
    public virtual ICollection<AuditPage> AuditPages { get; set; } = new List<AuditPage>();

    [InverseProperty("Audit")]
    public virtual Notification? NotificationAudit { get; set; }

    [InverseProperty("PreviousAudit")]
    public virtual ICollection<Notification> NotificationPreviousAudits { get; set; } = new List<Notification>();

    [ForeignKey("ProjectId")]
    [InverseProperty("Audit")]
    public virtual Project Project { get; set; } = null!;
}
