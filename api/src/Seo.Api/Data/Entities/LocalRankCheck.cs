using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_checks")]
[Index("TrackerId", "CreatedAt", Name = "local_rank_checks_tracker_created_idx")]
public partial class LocalRankCheck
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("tracker_id")]
    public string TrackerId { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("error")]
    public string? Error { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [Column("trigger")]
    public string Trigger { get; set; } = null!;

    [InverseProperty("Check")]
    public virtual ICollection<LocalRankScan> LocalRankScans { get; set; } = new List<LocalRankScan>();

    [ForeignKey("ProjectId")]
    [InverseProperty("LocalRankChecks")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("TrackerId")]
    [InverseProperty("LocalRankCheck")]
    public virtual LocalRankTracker Tracker { get; set; } = null!;
}
