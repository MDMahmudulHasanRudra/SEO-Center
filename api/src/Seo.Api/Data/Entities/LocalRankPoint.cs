using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_points")]
[Index("ScanId", "Row", "Col", Name = "local_rank_points_scan_position_idx", IsUnique = true)]
public partial class LocalRankPoint
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("scan_id")]
    public string ScanId { get; set; } = null!;

    [Column("row")]
    public int Row { get; set; }

    [Column("col")]
    public int Col { get; set; }

    [Column("latitude")]
    public double Latitude { get; set; }

    [Column("longitude")]
    public double Longitude { get; set; }

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("rank")]
    public int? Rank { get; set; }

    [Column("results_count")]
    public int? ResultsCount { get; set; }

    [Column("error")]
    public string? Error { get; set; }

    [Column("collected_at")]
    public string? CollectedAt { get; set; }

    [InverseProperty("Point")]
    public virtual ICollection<LocalRankResult> LocalRankResults { get; set; } = new List<LocalRankResult>();

    [ForeignKey("ScanId")]
    [InverseProperty("LocalRankPoints")]
    public virtual LocalRankScan Scan { get; set; } = null!;
}
