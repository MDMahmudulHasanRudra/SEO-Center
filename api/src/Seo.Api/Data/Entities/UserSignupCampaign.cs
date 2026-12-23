using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("user_signup_campaigns")]
public partial class UserSignupCampaign
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("utm_source")]
    public string? UtmSource { get; set; }

    [Column("utm_campaign")]
    public string? UtmCampaign { get; set; }

    [Column("utm_content")]
    public string? UtmContent { get; set; }

    [Column("entry")]
    public string? Entry { get; set; }

    [Column("was_guest")]
    public bool? WasGuest { get; set; }

    [Column("agent")]
    public string? Agent { get; set; }

    [Column("utm_medium")]
    public string? UtmMedium { get; set; }

    [Column("landing_page")]
    public string? LandingPage { get; set; }

    [Column("last_page")]
    public string? LastPage { get; set; }

    [Column("referrer_domain")]
    public string? ReferrerDomain { get; set; }

    [Column("organization_id")]
    public string? OrganizationId { get; set; }

    [ForeignKey("OrganizationId")]
    [InverseProperty("UserSignupCampaigns")]
    public virtual Organization? Organization { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("UserSignupCampaign")]
    public virtual User User { get; set; } = null!;
}
