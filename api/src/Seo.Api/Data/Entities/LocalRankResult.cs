using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("local_rank_results")]
[Index("BusinessId", Name = "local_rank_results_business_idx")]
[Index("PointId", "BusinessId", Name = "local_rank_results_point_business_idx", IsUnique = true)]
public partial class LocalRankResult
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("point_id")]
    public string PointId { get; set; } = null!;

    [Column("business_id")]
    public string BusinessId { get; set; } = null!;

    [Column("rank")]
    public int Rank { get; set; }

    [ForeignKey("BusinessId")]
    [InverseProperty("LocalRankResults")]
    public virtual LocalRankBusiness Business { get; set; } = null!;

    [ForeignKey("PointId")]
    [InverseProperty("LocalRankResults")]
    public virtual LocalRankPoint Point { get; set; } = null!;
}
