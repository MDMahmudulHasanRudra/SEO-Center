using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("audit_pages")]
[Index("AuditId", "Url", Name = "audit_pages_audit_url_idx")]
public partial class AuditPage
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("audit_id")]
    public string AuditId { get; set; } = null!;

    [Column("url")]
    public string Url { get; set; } = null!;

    [Column("status_code")]
    public int? StatusCode { get; set; }

    [Column("redirect_url")]
    public string? RedirectUrl { get; set; }

    [Column("title")]
    public string? Title { get; set; }

    [Column("meta_description")]
    public string? MetaDescription { get; set; }

    [Column("canonical_url")]
    public string? CanonicalUrl { get; set; }

    [Column("robots_meta")]
    public string? RobotsMeta { get; set; }

    [Column("og_title")]
    public string? OgTitle { get; set; }

    [Column("og_description")]
    public string? OgDescription { get; set; }

    [Column("og_image")]
    public string? OgImage { get; set; }

    [Column("h1_count")]
    public int H1Count { get; set; }

    [Column("h2_count")]
    public int H2Count { get; set; }

    [Column("h3_count")]
    public int H3Count { get; set; }

    [Column("h4_count")]
    public int H4Count { get; set; }

    [Column("h5_count")]
    public int H5Count { get; set; }

    [Column("h6_count")]
    public int H6Count { get; set; }

    [Column("word_count")]
    public int WordCount { get; set; }

    [Column("images_total")]
    public int ImagesTotal { get; set; }

    [Column("images_missing_alt")]
    public int ImagesMissingAlt { get; set; }

    [Column("internal_link_count")]
    public int InternalLinkCount { get; set; }

    [Column("external_link_count")]
    public int ExternalLinkCount { get; set; }

    [Column("has_structured_data")]
    public bool HasStructuredData { get; set; }

    [Column("is_indexable")]
    public bool IsIndexable { get; set; }

    [Column("response_time_ms")]
    public int? ResponseTimeMs { get; set; }

    [Column("x_robots_tag")]
    public string? XRobotsTag { get; set; }

    [Column("header_canonical_url")]
    public string? HeaderCanonicalUrl { get; set; }

    [Column("crawl_depth")]
    public int? CrawlDepth { get; set; }

    [Column("in_sitemap")]
    public bool InSitemap { get; set; }

    [Column("content_hash")]
    public string? ContentHash { get; set; }

    [Column("fetch_class")]
    public string FetchClass { get; set; } = null!;

    [ForeignKey("AuditId")]
    [InverseProperty("AuditPages")]
    public virtual Audit Audit { get; set; } = null!;

    [InverseProperty("Page")]
    public virtual ICollection<AuditIssue> AuditIssues { get; set; } = new List<AuditIssue>();

    [InverseProperty("Page")]
    public virtual ICollection<AuditLighthouseResult> AuditLighthouseResults { get; set; } = new List<AuditLighthouseResult>();
}
