using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("rank_snapshots")]
[Index("TrackingKeywordId", "Device", "CheckedAt", Name = "rank_snapshots_keyword_device_idx")]
[Index("RunId", "TrackingKeywordId", "Device", Name = "rank_snapshots_run_keyword_device_idx", IsUnique = true)]
public partial class RankSnapshot
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("run_id")]
    public string RunId { get; set; } = null!;

    [Column("tracking_keyword_id")]
    public string TrackingKeywordId { get; set; } = null!;

    [Column("keyword")]
    public string Keyword { get; set; } = null!;

    [Column("device")]
    public string Device { get; set; } = null!;

    [Column("position")]
    public int? Position { get; set; }

    [Column("url")]
    public string? Url { get; set; }

    [Column("serp_features")]
    public string? SerpFeatures { get; set; }

    [Column("checked_at")]
    public string CheckedAt { get; set; } = null!;

    [ForeignKey("RunId")]
    [InverseProperty("RankSnapshots")]
    public virtual RankCheckRun Run { get; set; } = null!;
}
