using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("rank_tracking_keywords")]
[Index("ConfigId", "Keyword", Name = "rank_tracking_keywords_config_keyword_idx", IsUnique = true)]
public partial class RankTrackingKeyword
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("config_id")]
    public string ConfigId { get; set; } = null!;

    [Column("keyword")]
    public string Keyword { get; set; } = null!;

    [Column("search_volume")]
    public int? SearchVolume { get; set; }

    [Column("keyword_difficulty")]
    public int? KeywordDifficulty { get; set; }

    [Column("cpc")]
    public float? Cpc { get; set; }

    [Column("metrics_fetched_at")]
    public string? MetricsFetchedAt { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("match_case")]
    public bool MatchCase { get; set; }

    [Column("pinned_at")]
    public string? PinnedAt { get; set; }

    [ForeignKey("ConfigId")]
    [InverseProperty("RankTrackingKeywords")]
    public virtual RankTrackingConfig Config { get; set; } = null!;
}
