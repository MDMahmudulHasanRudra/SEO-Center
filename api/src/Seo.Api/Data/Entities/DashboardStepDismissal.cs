using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[PrimaryKey("UserId", "ProjectId", "Step")]
[Table("dashboard_step_dismissals")]
[Index("ProjectId", Name = "dashboard_step_dismissals_project_idx")]
public partial class DashboardStepDismissal
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Key]
    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Key]
    [Column("step")]
    public string Step { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("DashboardStepDismissals")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("DashboardStepDismissals")]
    public virtual User User { get; set; } = null!;
}
