using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("backlink_snapshots")]
[Index("ProjectId", "CapturedAt", Name = "backlink_snapshots_project_captured_idx")]
public partial class BacklinkSnapshot
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("domain")]
    public string Domain { get; set; } = null!;

    [Column("rank")]
    public int? Rank { get; set; }

    [Column("backlinks")]
    public long? Backlinks { get; set; }

    [Column("referring_domains")]
    public long? ReferringDomains { get; set; }

    [Column("broken_backlinks")]
    public long? BrokenBacklinks { get; set; }

    [Column("new_backlinks")]
    public long? NewBacklinks { get; set; }

    [Column("lost_backlinks")]
    public long? LostBacklinks { get; set; }

    [Column("new_referring_domains")]
    public long? NewReferringDomains { get; set; }

    [Column("lost_referring_domains")]
    public long? LostReferringDomains { get; set; }

    [Column("captured_at")]
    public string CapturedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("BacklinkSnapshots")]
    public virtual Project Project { get; set; } = null!;
}
