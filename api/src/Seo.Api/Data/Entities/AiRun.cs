using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_runs")]
[Index("ProjectId", "CreatedAt", Name = "ai_runs_project_created_idx")]
public partial class AiRun
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("tracker_id")]
    public string TrackerId { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("trigger")]
    public string Trigger { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [InverseProperty("Run")]
    public virtual ICollection<AiObservation> AiObservations { get; set; } = new List<AiObservation>();

    [ForeignKey("ProjectId")]
    [InverseProperty("AiRuns")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("TrackerId")]
    [InverseProperty("AiRun")]
    public virtual AiTracker Tracker { get; set; } = null!;
}
