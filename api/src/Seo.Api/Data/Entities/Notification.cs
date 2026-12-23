using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("notifications")]
[Index("AuditId", Name = "notifications_audit_idx", IsUnique = true)]
[Index("CreatedAt", "Id", Name = "notifications_created_idx")]
[Index("PreviousAuditId", Name = "notifications_previous_audit_idx")]
[Index("ProjectId", "CreatedAt", "Id", Name = "notifications_project_idx")]
[Index("ConnectionId", "EndDate", Name = "notifications_search_idx", IsUnique = true)]
public partial class Notification
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("kind")]
    public string Kind { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("audit_id")]
    public string? AuditId { get; set; }

    [Column("previous_audit_id")]
    public string? PreviousAuditId { get; set; }

    [Column("issue_type")]
    public string? IssueType { get; set; }

    [Column("affected_pages")]
    public int? AffectedPages { get; set; }

    [Column("connection_id")]
    public string? ConnectionId { get; set; }

    [Column("end_date")]
    public string? EndDate { get; set; }

    [Column("clicks")]
    public int? Clicks { get; set; }

    [Column("previous_clicks")]
    public int? PreviousClicks { get; set; }

    [ForeignKey("AuditId")]
    [InverseProperty("NotificationAudit")]
    public virtual Audit? Audit { get; set; }

    [ForeignKey("ConnectionId")]
    [InverseProperty("Notifications")]
    public virtual GscConnection? Connection { get; set; }

    [InverseProperty("Notification")]
    public virtual ICollection<NotificationRead> NotificationReads { get; set; } = new List<NotificationRead>();

    [ForeignKey("PreviousAuditId")]
    [InverseProperty("NotificationPreviousAudits")]
    public virtual Audit? PreviousAudit { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("Notifications")]
    public virtual Project Project { get; set; } = null!;
}
