using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("reports")]
[Index("ProjectId", "UpdatedAt", "Id", "SizeBytes", Name = "reports_project_updated_idx")]
[Index("ShareToken", Name = "reports_share_token_idx", IsUnique = true)]
public partial class Report
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("summary")]
    public string Summary { get; set; } = null!;

    [Column("html")]
    public string Html { get; set; } = null!;

    [Column("skill")]
    public string? Skill { get; set; }

    [Column("template_id")]
    public string? TemplateId { get; set; }

    [Column("created_by")]
    public string CreatedBy { get; set; } = null!;

    [Column("created_by_user_id")]
    public string CreatedByUserId { get; set; } = null!;

    [Column("size_bytes")]
    public int SizeBytes { get; set; }

    [Column("share_token")]
    public string? ShareToken { get; set; }

    [Column("shared_at")]
    public string? SharedAt { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("skills_outdated")]
    public bool? SkillsOutdated { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("Reports")]
    public virtual Project Project { get; set; } = null!;
}
