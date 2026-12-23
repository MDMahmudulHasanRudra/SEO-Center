using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("agent_turns")]
[Index("ThreadId", "Position", Name = "agent_turns_position_idx", IsUnique = true)]
public partial class AgentTurn
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("thread_id")]
    public string ThreadId { get; set; } = null!;

    [Column("position")]
    public int Position { get; set; }

    [Column("question")]
    public string Question { get; set; } = null!;

    [Column("answer")]
    public string Answer { get; set; } = null!;

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("activity")]
    public string Activity { get; set; } = null!;

    [Column("pending_action")]
    public string? PendingAction { get; set; }

    [Column("error")]
    public string? Error { get; set; }

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("rating")]
    public string? Rating { get; set; }

    [Column("started_at")]
    public string? StartedAt { get; set; }

    [ForeignKey("ThreadId")]
    [InverseProperty("AgentTurns")]
    public virtual AgentThread Thread { get; set; } = null!;
}
