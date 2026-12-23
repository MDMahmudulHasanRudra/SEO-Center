using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("user")]
[Index("Email", Name = "user_email_unique", IsUnique = true)]
public partial class User
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("email")]
    public string Email { get; set; } = null!;

    [Column("email_verified")]
    public bool EmailVerified { get; set; }

    [Column("image")]
    public string? Image { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [Column("analytics_opted_out")]
    public bool? AnalyticsOptedOut { get; set; }

    [Column("last_active_organization_id")]
    public string? LastActiveOrganizationId { get; set; }

    [Column("terms_accepted_version")]
    public string? TermsAcceptedVersion { get; set; }

    [Column("terms_accepted_at")]
    public DateTime? TermsAcceptedAt { get; set; }

    [Column("product_updates_opt_in")]
    public bool? ProductUpdatesOptIn { get; set; }

    [Column("product_updates_changed_at")]
    public DateTime? ProductUpdatesChangedAt { get; set; }

    [Column("distance_unit")]
    public string? DistanceUnit { get; set; }

    [Column("currency")]
    public string? Currency { get; set; }

    [Column("last_project_id")]
    public string? LastProjectId { get; set; }

    [InverseProperty("User")]
    public virtual AccountDeletionRequest? AccountDeletionRequest { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

    [InverseProperty("User")]
    public virtual ICollection<AgentThread> AgentThreads { get; set; } = new List<AgentThread>();

    [InverseProperty("User")]
    public virtual ICollection<DashboardStepDismissal> DashboardStepDismissals { get; set; } = new List<DashboardStepDismissal>();

    [InverseProperty("User")]
    public virtual ICollection<EveryAppTransferUser> EveryAppTransferUsers { get; set; } = new List<EveryAppTransferUser>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<EveryAppTransfer> EveryAppTransfers { get; set; } = new List<EveryAppTransfer>();

    [InverseProperty("ClaimedByUser")]
    public virtual ICollection<GuestAccount> GuestAccounts { get; set; } = new List<GuestAccount>();

    [InverseProperty("Inviter")]
    public virtual ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    [InverseProperty("User")]
    public virtual ICollection<Member> Members { get; set; } = new List<Member>();

    [InverseProperty("User")]
    public virtual ICollection<NotificationRead> NotificationReads { get; set; } = new List<NotificationRead>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<ProjectEmbed> ProjectEmbeds { get; set; } = new List<ProjectEmbed>();

    [InverseProperty("User")]
    public virtual ICollection<SamSession> SamSessions { get; set; } = new List<SamSession>();

    [InverseProperty("User")]
    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    [InverseProperty("User")]
    public virtual ICollection<StripeProjectsGrant> StripeProjectsGrants { get; set; } = new List<StripeProjectsGrant>();

    [InverseProperty("User")]
    public virtual ICollection<StripeProjectsResource> StripeProjectsResources { get; set; } = new List<StripeProjectsResource>();

    [InverseProperty("User")]
    public virtual UserOnboardingAnswer? UserOnboardingAnswer { get; set; }

    [InverseProperty("User")]
    public virtual UserSignupCampaign? UserSignupCampaign { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<WeeklyReportSend> WeeklyReportSends { get; set; } = new List<WeeklyReportSend>();
}
