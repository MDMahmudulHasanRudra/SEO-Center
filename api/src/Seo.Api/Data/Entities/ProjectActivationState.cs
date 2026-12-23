using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("project_activation_state")]
public partial class ProjectActivationState
{
    [Key]
    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("competitor_step_clicked_at")]
    public string? CompetitorStepClickedAt { get; set; }

    [Column("mcp_card_dismissed_at")]
    public string? McpCardDismissedAt { get; set; }

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("ga4_card_dismissed_at")]
    public string? Ga4CardDismissedAt { get; set; }

    [Column("keyword_step_clicked_at")]
    public string? KeywordStepClickedAt { get; set; }

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectActivationState")]
    public virtual Project Project { get; set; } = null!;
}
