using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[PrimaryKey("ProjectId", "Key")]
[Table("project_context_sections")]
public partial class ProjectContextSection
{
    [Key]
    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Key]
    [Column("key")]
    public string Key { get; set; } = null!;

    [Column("title")]
    public string? Title { get; set; }

    [Column("content")]
    public string Content { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("updated_by")]
    public string UpdatedBy { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectContextSections")]
    public virtual Project Project { get; set; } = null!;
}
