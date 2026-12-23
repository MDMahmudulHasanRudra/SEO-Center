using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("audit_lighthouse_results")]
[Index("AuditId", Name = "audit_lighthouse_results_audit_id_idx")]
[Index("PageId", Name = "audit_lighthouse_results_page_id_idx")]
public partial class AuditLighthouseResult
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("audit_id")]
    public string AuditId { get; set; } = null!;

    [Column("page_id")]
    public string PageId { get; set; } = null!;

    [Column("strategy")]
    public string Strategy { get; set; } = null!;

    [Column("performance_score")]
    public int? PerformanceScore { get; set; }

    [Column("accessibility_score")]
    public int? AccessibilityScore { get; set; }

    [Column("best_practices_score")]
    public int? BestPracticesScore { get; set; }

    [Column("seo_score")]
    public int? SeoScore { get; set; }

    [Column("lcp_ms")]
    public float? LcpMs { get; set; }

    [Column("cls")]
    public float? Cls { get; set; }

    [Column("inp_ms")]
    public float? InpMs { get; set; }

    [Column("ttfb_ms")]
    public float? TtfbMs { get; set; }

    [Column("error_message")]
    public string? ErrorMessage { get; set; }

    [Column("r2_key")]
    public string? R2Key { get; set; }

    [Column("payload_size_bytes")]
    public int? PayloadSizeBytes { get; set; }

    [ForeignKey("AuditId")]
    [InverseProperty("AuditLighthouseResults")]
    public virtual Audit Audit { get; set; } = null!;

    [ForeignKey("PageId")]
    [InverseProperty("AuditLighthouseResults")]
    public virtual AuditPage Page { get; set; } = null!;
}
