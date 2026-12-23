using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("keyword_metrics")]
[Index("ProjectId", "Keyword", "LocationCode", "LanguageCode", "FetchedAt", Name = "keyword_metrics_lookup_idx")]
[Index("ProjectId", "Keyword", "LocationCode", "LanguageCode", Name = "keyword_metrics_unique_project_keyword_location_language", IsUnique = true)]
public partial class KeywordMetric
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("keyword")]
    public string Keyword { get; set; } = null!;

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("search_volume")]
    public int? SearchVolume { get; set; }

    [Column("cpc")]
    public float? Cpc { get; set; }

    [Column("competition")]
    public float? Competition { get; set; }

    [Column("keyword_difficulty")]
    public int? KeywordDifficulty { get; set; }

    [Column("intent")]
    public string? Intent { get; set; }

    [Column("monthly_searches")]
    public string? MonthlySearches { get; set; }

    [Column("fetched_at")]
    public string FetchedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("KeywordMetrics")]
    public virtual Project Project { get; set; } = null!;
}
