using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("sam_sessions")]
[Index("ProjectId", "UpdatedAt", Name = "sam_sessions_project_updated_idx")]
public partial class SamSession
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("archived_at")]
    public string? ArchivedAt { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("SamSessions")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("SamSessions")]
    public virtual User User { get; set; } = null!;
}
