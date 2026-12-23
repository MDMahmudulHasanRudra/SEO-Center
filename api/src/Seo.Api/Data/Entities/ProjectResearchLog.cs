using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("project_research_log")]
[Index("ProjectId", "EntryDate", Name = "project_research_log_project_date_idx")]
public partial class ProjectResearchLog
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("entry_date")]
    public string EntryDate { get; set; } = null!;

    [Column("summary")]
    public string Summary { get; set; } = null!;

    [Column("created_by")]
    public string CreatedBy { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectResearchLogs")]
    public virtual Project Project { get; set; } = null!;
}
