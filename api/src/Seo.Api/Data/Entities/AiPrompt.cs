using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_prompts")]
[Index("TrackerId", Name = "ai_prompts_tracker_idx")]
public partial class AiPrompt
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("tracker_id")]
    public string TrackerId { get; set; } = null!;

    [Column("topic")]
    public string Topic { get; set; } = null!;

    [Column("text")]
    public string Text { get; set; } = null!;

    [Column("paused")]
    public bool Paused { get; set; }

    [Column("archived")]
    public bool Archived { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [InverseProperty("Prompt")]
    public virtual ICollection<AiObservation> AiObservations { get; set; } = new List<AiObservation>();

    [ForeignKey("TrackerId")]
    [InverseProperty("AiPrompts")]
    public virtual AiTracker Tracker { get; set; } = null!;
}
