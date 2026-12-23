using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_scans")]
[Index("CheckId", "KeywordId", Name = "local_rank_scans_check_keyword_idx", IsUnique = true)]
[Index("ProjectId", Name = "local_rank_scans_project_idx")]
[Index("TrackerId", "CreatedAt", Name = "local_rank_scans_tracker_created_idx")]
public partial class LocalRankScan
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("check_id")]
    public string CheckId { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("tracker_id")]
    public string TrackerId { get; set; } = null!;

    [Column("keyword_id")]
    public string KeywordId { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("error")]
    public string? Error { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [ForeignKey("CheckId")]
    [InverseProperty("LocalRankScans")]
    public virtual LocalRankCheck Check { get; set; } = null!;

    [ForeignKey("KeywordId")]
    [InverseProperty("LocalRankScans")]
    public virtual LocalRankKeyword Keyword { get; set; } = null!;

    [InverseProperty("Scan")]
    public virtual ICollection<LocalRankBusiness> LocalRankBusinesses { get; set; } = new List<LocalRankBusiness>();

    [InverseProperty("Scan")]
    public virtual ICollection<LocalRankPoint> LocalRankPoints { get; set; } = new List<LocalRankPoint>();

    [ForeignKey("ProjectId")]
    [InverseProperty("LocalRankScans")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("TrackerId")]
    [InverseProperty("LocalRankScans")]
    public virtual LocalRankTracker Tracker { get; set; } = null!;
}
