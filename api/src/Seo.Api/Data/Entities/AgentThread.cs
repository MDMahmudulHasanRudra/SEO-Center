using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("agent_threads")]
[Index("ProjectId", "UserId", Name = "agent_threads_owner_idx")]
public partial class AgentThread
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

    [Column("suggestion_position")]
    public int? SuggestionPosition { get; set; }

    [Column("suggestion_started_at")]
    public string? SuggestionStartedAt { get; set; }

    [Column("suggested_question")]
    public string? SuggestedQuestion { get; set; }

    [InverseProperty("Thread")]
    public virtual ICollection<AgentTurn> AgentTurns { get; set; } = new List<AgentTurn>();

    [ForeignKey("ProjectId")]
    [InverseProperty("AgentThreads")]
    public virtual Project Project { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("AgentThreads")]
    public virtual User User { get; set; } = null!;
}
