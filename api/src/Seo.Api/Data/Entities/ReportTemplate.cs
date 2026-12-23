using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("report_templates")]
[Index("ProjectId", "Name", Name = "report_templates_project_name_idx", IsUnique = true)]
public partial class ReportTemplate
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("description")]
    public string Description { get; set; } = null!;

    [Column("instructions")]
    public string Instructions { get; set; } = null!;

    [Column("created_by")]
    public string CreatedBy { get; set; } = null!;

    [Column("created_by_user_id")]
    public string CreatedByUserId { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ReportTemplates")]
    public virtual Project Project { get; set; } = null!;
}
