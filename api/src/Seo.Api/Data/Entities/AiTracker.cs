using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_trackers")]
[Index("Enabled", "NextCheckAt", Name = "ai_trackers_due_idx")]
[Index("ProjectId", Name = "ai_trackers_project_idx", IsUnique = true)]
public partial class AiTracker
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("enabled")]
    public bool Enabled { get; set; }

    [Column("chatgpt")]
    public bool Chatgpt { get; set; }

    [Column("gemini")]
    public bool Gemini { get; set; }

    [Column("google_ai_overview")]
    public bool GoogleAiOverview { get; set; }

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("schedule_interval")]
    public string ScheduleInterval { get; set; } = null!;

    [Column("next_check_at")]
    public string? NextCheckAt { get; set; }

    [Column("last_skip_reason")]
    public string? LastSkipReason { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("claude")]
    public bool Claude { get; set; }

    [Column("perplexity")]
    public bool Perplexity { get; set; }

    [Column("google_ai_mode")]
    public bool GoogleAiMode { get; set; }

    [InverseProperty("Tracker")]
    public virtual ICollection<AiPrompt> AiPrompts { get; set; } = new List<AiPrompt>();

    [InverseProperty("Tracker")]
    public virtual AiRun? AiRun { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("AiTracker")]
    public virtual Project Project { get; set; } = null!;
}
