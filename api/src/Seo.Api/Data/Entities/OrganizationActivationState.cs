using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("organization_activation_state")]
public partial class OrganizationActivationState
{
    [Key]
    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("first_mcp_authorized_at")]
    public string? FirstMcpAuthorizedAt { get; set; }

    [Column("first_mcp_tool_call_at")]
    public string? FirstMcpToolCallAt { get; set; }

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("trustpilot_invited_at")]
    public string? TrustpilotInvitedAt { get; set; }

    [ForeignKey("OrganizationId")]
    [InverseProperty("OrganizationActivationState")]
    public virtual Organization Organization { get; set; } = null!;
}
