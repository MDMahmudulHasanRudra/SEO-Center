using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_businesses")]
[Index("ScanId", "Identity", Name = "local_rank_businesses_scan_identity_idx", IsUnique = true)]
public partial class LocalRankBusiness
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("scan_id")]
    public string ScanId { get; set; } = null!;

    [Column("identity")]
    public string Identity { get; set; } = null!;

    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("cid")]
    public string? Cid { get; set; }

    [Column("place_id")]
    public string? PlaceId { get; set; }

    [Column("address")]
    public string? Address { get; set; }

    [Column("rating")]
    public double? Rating { get; set; }

    [Column("reviews")]
    public int? Reviews { get; set; }

    [InverseProperty("Business")]
    public virtual ICollection<LocalRankResult> LocalRankResults { get; set; } = new List<LocalRankResult>();

    [ForeignKey("ScanId")]
    [InverseProperty("LocalRankBusinesses")]
    public virtual LocalRankScan Scan { get; set; } = null!;
}
