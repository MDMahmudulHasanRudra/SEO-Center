using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("stripe_projects_grant")]
[Index("AccessTokenHash", Name = "stripe_projects_grant_access_token_idx", IsUnique = true)]
[Index("RefreshTokenHash", Name = "stripe_projects_grant_refresh_token_idx", IsUnique = true)]
[Index("UserId", Name = "stripe_projects_grant_user_idx")]
public partial class StripeProjectsGrant
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("stripe_account_id")]
    public string StripeAccountId { get; set; } = null!;

    [Column("access_token_hash")]
    public string AccessTokenHash { get; set; } = null!;

    [Column("access_token_expires_at")]
    public string AccessTokenExpiresAt { get; set; } = null!;

    [Column("refresh_token_hash")]
    public string RefreshTokenHash { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("StripeProjectsGrants")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("StripeProjectsGrants")]
    public virtual User User { get; set; } = null!;
}
