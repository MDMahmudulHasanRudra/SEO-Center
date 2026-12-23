using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("user_onboarding_answers")]
[Index("OrganizationId", Name = "user_onboarding_answers_organization_idx")]
public partial class UserOnboardingAnswer
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("interested_features")]
    public string InterestedFeatures { get; set; } = null!;

    [Column("work_for")]
    public string? WorkFor { get; set; }

    [Column("client_website_count")]
    public string? ClientWebsiteCount { get; set; }

    [Column("found_via")]
    public string? FoundVia { get; set; }

    [Column("mcp_setup_intent")]
    public string? McpSetupIntent { get; set; }

    [Column("completed_at")]
    public string? CompletedAt { get; set; }

    [Column("gsc_nudge_dismissed_at")]
    public string? GscNudgeDismissedAt { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("seo_wrapped_seen_at")]
    public string? SeoWrappedSeenAt { get; set; }

    [Column("sidebar_notice_dismissed_at")]
    public string? SidebarNoticeDismissedAt { get; set; }

    [ForeignKey("OrganizationId")]
    [InverseProperty("UserOnboardingAnswers")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("UserOnboardingAnswer")]
    public virtual User User { get; set; } = null!;
}
