using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_trackers")]
[Index("ScheduleInterval", "NextCheckAt", Name = "local_rank_trackers_due_idx")]
[Index("ProjectId", Name = "local_rank_trackers_project_idx")]
public partial class LocalRankTracker
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("address")]
    public string? Address { get; set; }

    [Column("cid")]
    public string? Cid { get; set; }

    [Column("place_id")]
    public string? PlaceId { get; set; }

    [Column("latitude")]
    public double Latitude { get; set; }

    [Column("longitude")]
    public double Longitude { get; set; }

    [Column("grid_size")]
    public int GridSize { get; set; }

    [Column("spacing_km")]
    public double SpacingKm { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("schedule_interval")]
    public string ScheduleInterval { get; set; } = null!;

    [Column("next_check_at")]
    public string? NextCheckAt { get; set; }

    [Column("last_skip_reason")]
    public string? LastSkipReason { get; set; }

    [InverseProperty("Tracker")]
    public virtual LocalRankCheck? LocalRankCheck { get; set; }

    [InverseProperty("Tracker")]
    public virtual ICollection<LocalRankKeyword> LocalRankKeywords { get; set; } = new List<LocalRankKeyword>();

    [InverseProperty("Tracker")]
    public virtual ICollection<LocalRankScan> LocalRankScans { get; set; } = new List<LocalRankScan>();

    [ForeignKey("ProjectId")]
    [InverseProperty("LocalRankTrackers")]
    public virtual Project Project { get; set; } = null!;
}
