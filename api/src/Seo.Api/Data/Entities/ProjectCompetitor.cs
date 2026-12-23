using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("project_competitors")]
[Index("ProjectId", "Domain", Name = "project_competitors_project_domain_idx", IsUnique = true)]
public partial class ProjectCompetitor
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("domain")]
    public string Domain { get; set; } = null!;

    [Column("name")]
    public string? Name { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("updated_by")]
    public string UpdatedBy { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectCompetitors")]
    public virtual Project Project { get; set; } = null!;
}
