using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("rank_check_runs")]
[Index("ConfigId", "StartedAt", Name = "rank_check_runs_config_idx")]
[Index("ProjectId", "StartedAt", Name = "rank_check_runs_project_idx")]
public partial class RankCheckRun
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("config_id")]
    public string ConfigId { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("keywords_total")]
    public int KeywordsTotal { get; set; }

    [Column("keywords_checked")]
    public int KeywordsChecked { get; set; }

    [Column("is_subset_run")]
    public bool IsSubsetRun { get; set; }

    [Column("error_message")]
    public string? ErrorMessage { get; set; }

    [Column("started_at")]
    public string StartedAt { get; set; } = null!;

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [ForeignKey("ConfigId")]
    [InverseProperty("RankCheckRun")]
    public virtual RankTrackingConfig Config { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("RankCheckRuns")]
    public virtual Project Project { get; set; } = null!;

    [InverseProperty("Run")]
    public virtual ICollection<RankSnapshot> RankSnapshots { get; set; } = new List<RankSnapshot>();
}
