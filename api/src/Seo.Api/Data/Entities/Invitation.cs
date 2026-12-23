using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("invitation")]
[Index("Email", Name = "invitation_email_idx")]
[Index("OrganizationId", Name = "invitation_organizationId_idx")]
public partial class Invitation
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("email")]
    public string Email { get; set; } = null!;

    [Column("role")]
    public string? Role { get; set; }

    [Column("status")]
    public string Status { get; set; } = null!;

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("inviter_id")]
    public string InviterId { get; set; } = null!;

    [ForeignKey("InviterId")]
    [InverseProperty("Invitations")]
    public virtual User Inviter { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("Invitations")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("InvitationId")]
    [InverseProperty("Invitations")]
    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
