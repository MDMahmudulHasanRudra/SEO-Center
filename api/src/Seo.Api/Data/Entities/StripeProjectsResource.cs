using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("stripe_projects_resource")]
[Index("UserId", Name = "stripe_projects_resource_user_idx")]
public partial class StripeProjectsResource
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

    [Column("api_key_id")]
    public string ApiKeyId { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("StripeProjectsResources")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("StripeProjectsResources")]
    public virtual User User { get; set; } = null!;
}
