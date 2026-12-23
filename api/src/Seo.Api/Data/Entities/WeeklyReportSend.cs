using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[PrimaryKey("UserId", "WeekStart")]
[Table("weekly_report_sends")]
public partial class WeeklyReportSend
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Key]
    [Column("week_start")]
    public string WeekStart { get; set; } = null!;

    [Column("project_id")]
    public string? ProjectId { get; set; }

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("WeeklyReportSends")]
    public virtual User User { get; set; } = null!;
}
