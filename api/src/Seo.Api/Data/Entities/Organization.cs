using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("organization")]
[Index("Slug", Name = "organization_slug_uidx", IsUnique = true)]
[Index("Slug", Name = "organization_slug_unique", IsUnique = true)]
public partial class Organization
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("slug")]
    public string Slug { get; set; } = null!;

    [Column("logo")]
    public string? Logo { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("metadata")]
    public string? Metadata { get; set; }

    [InverseProperty("Organization")]
    public virtual ICollection<AnalyticsKeyConnection> AnalyticsKeyConnections { get; set; } = new List<AnalyticsKeyConnection>();

    [InverseProperty("Organization")]
    public virtual BillingCustomerStatus? BillingCustomerStatus { get; set; }

    [InverseProperty("Organization")]
    public virtual ICollection<DataRefreshClaim> DataRefreshClaims { get; set; } = new List<DataRefreshClaim>();

    [InverseProperty("Organization")]
    public virtual ICollection<Ga4Connection> Ga4Connections { get; set; } = new List<Ga4Connection>();

    [InverseProperty("Organization")]
    public virtual ICollection<GscConnection> GscConnections { get; set; } = new List<GscConnection>();

    [InverseProperty("Organization")]
    public virtual ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    [InverseProperty("Organization")]
    public virtual ICollection<Member> Members { get; set; } = new List<Member>();

    [InverseProperty("Organization")]
    public virtual OrganizationActivationState? OrganizationActivationState { get; set; }

    [InverseProperty("Organization")]
    public virtual Project? Project { get; set; }

    [InverseProperty("Organization")]
    public virtual ICollection<StripeProjectsGrant> StripeProjectsGrants { get; set; } = new List<StripeProjectsGrant>();

    [InverseProperty("Organization")]
    public virtual ICollection<StripeProjectsResource> StripeProjectsResources { get; set; } = new List<StripeProjectsResource>();

    [InverseProperty("Organization")]
    public virtual ICollection<UserOnboardingAnswer> UserOnboardingAnswers { get; set; } = new List<UserOnboardingAnswer>();

    [InverseProperty("Organization")]
    public virtual ICollection<UserSignupCampaign> UserSignupCampaigns { get; set; } = new List<UserSignupCampaign>();
}
