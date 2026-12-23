using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_sources")]
[Index("ObservationId", Name = "ai_sources_observation_idx")]
public partial class AiSource
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("observation_id")]
    public string ObservationId { get; set; } = null!;

    [Column("url")]
    public string Url { get; set; } = null!;

    [Column("domain")]
    public string Domain { get; set; } = null!;

    [Column("title")]
    public string? Title { get; set; }

    [Column("position")]
    public int Position { get; set; }

    [ForeignKey("ObservationId")]
    [InverseProperty("AiSources")]
    public virtual AiObservation Observation { get; set; } = null!;
}
