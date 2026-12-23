using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_keywords")]
[Index("TrackerId", "Keyword", Name = "local_rank_keywords_tracker_keyword_idx", IsUnique = true)]
public partial class LocalRankKeyword
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("tracker_id")]
    public string TrackerId { get; set; } = null!;

    [Column("keyword")]
    public string Keyword { get; set; } = null!;

    [Column("archived_at")]
    public string? ArchivedAt { get; set; }

    [InverseProperty("Keyword")]
    public virtual ICollection<LocalRankScan> LocalRankScans { get; set; } = new List<LocalRankScan>();

    [ForeignKey("TrackerId")]
    [InverseProperty("LocalRankKeywords")]
    public virtual LocalRankTracker Tracker { get; set; } = null!;
}
