using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("rank_tracking_configs")]
[Index("ProjectId", "IsActive", "CreatedAt", Name = "rank_tracking_configs_project_active_created_idx")]
public partial class RankTrackingConfig
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("domain")]
    public string Domain { get; set; } = null!;

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("devices")]
    public string Devices { get; set; } = null!;

    [Column("serp_depth")]
    public int SerpDepth { get; set; }

    [Column("schedule_interval")]
    public string ScheduleInterval { get; set; } = null!;

    [Column("is_active")]
    public bool IsActive { get; set; }

    [Column("last_checked_at")]
    public string? LastCheckedAt { get; set; }

    [Column("next_check_at")]
    public string? NextCheckAt { get; set; }

    [Column("last_skip_reason")]
    public string? LastSkipReason { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("location_name")]
    public string? LocationName { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("RankTrackingConfigs")]
    public virtual Project Project { get; set; } = null!;

    [InverseProperty("Config")]
    public virtual RankCheckRun? RankCheckRun { get; set; }

    [InverseProperty("Config")]
    public virtual ICollection<RankTrackingKeyword> RankTrackingKeywords { get; set; } = new List<RankTrackingKeyword>();
}
