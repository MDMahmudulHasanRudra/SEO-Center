using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ai_matches")]
[Index("ObservationId", "Domain", Name = "ai_matches_observation_domain_idx", IsUnique = true)]
public partial class AiMatch
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("observation_id")]
    public string ObservationId { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("domain")]
    public string Domain { get; set; } = null!;

    [Column("own")]
    public bool Own { get; set; }

    [Column("mentioned")]
    public bool Mentioned { get; set; }

    [Column("cited")]
    public bool Cited { get; set; }

    [Column("first_mention")]
    public int? FirstMention { get; set; }

    [ForeignKey("ObservationId")]
    [InverseProperty("AiMatches")]
    public virtual AiObservation Observation { get; set; } = null!;
}
