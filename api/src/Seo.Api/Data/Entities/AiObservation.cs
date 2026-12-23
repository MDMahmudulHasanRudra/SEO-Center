using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_observations")]
[Index("PromptId", Name = "ai_observations_prompt_idx")]
[Index("RunId", "PromptId", "Engine", Name = "ai_observations_run_prompt_engine_idx", IsUnique = true)]
public partial class AiObservation
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("run_id")]
    public string RunId { get; set; } = null!;

    [Column("prompt_id")]
    public string PromptId { get; set; } = null!;

    [Column("engine")]
    public string Engine { get; set; } = null!;

    [Column("branded")]
    public bool Branded { get; set; }

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("collected_at")]
    public string? CollectedAt { get; set; }

    [Column("answer_markdown")]
    public string? AnswerMarkdown { get; set; }

    [Column("error")]
    public string? Error { get; set; }

    [InverseProperty("Observation")]
    public virtual ICollection<AiMatch> AiMatches { get; set; } = new List<AiMatch>();

    [InverseProperty("Observation")]
    public virtual ICollection<AiSource> AiSources { get; set; } = new List<AiSource>();

    [ForeignKey("PromptId")]
    [InverseProperty("AiObservations")]
    public virtual AiPrompt Prompt { get; set; } = null!;

    [ForeignKey("RunId")]
    [InverseProperty("AiObservations")]
    public virtual AiRun Run { get; set; } = null!;
}
