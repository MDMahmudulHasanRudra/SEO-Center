using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("audit_issues")]
[Index("AuditId", "IssueType", Name = "audit_issues_audit_type_idx")]
[Index("PageId", Name = "audit_issues_page_id_idx")]
public partial class AuditIssue
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("audit_id")]
    public string AuditId { get; set; } = null!;

    [Column("page_id")]
    public string? PageId { get; set; }

    [Column("page_url")]
    public string PageUrl { get; set; } = null!;

    [Column("issue_type")]
    public string IssueType { get; set; } = null!;

    [Column("severity")]
    public string Severity { get; set; } = null!;

    [Column("details_json")]
    public string? DetailsJson { get; set; }

    [ForeignKey("AuditId")]
    [InverseProperty("AuditIssues")]
    public virtual Audit Audit { get; set; } = null!;

    [ForeignKey("PageId")]
    [InverseProperty("AuditIssues")]
    public virtual AuditPage? Page { get; set; }
}
