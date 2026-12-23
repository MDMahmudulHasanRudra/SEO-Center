using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("project_key_pages")]
[Index("ProjectId", "Url", Name = "project_key_pages_project_url_idx", IsUnique = true)]
public partial class ProjectKeyPage
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("url")]
    public string Url { get; set; } = null!;

    [Column("role")]
    public string Role { get; set; } = null!;

    [Column("topic")]
    public string? Topic { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("updated_by")]
    public string UpdatedBy { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectKeyPages")]
    public virtual Project Project { get; set; } = null!;
}
