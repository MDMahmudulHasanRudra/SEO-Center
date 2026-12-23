using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("projects")]
[Index("OrganizationId", Name = "projects_organization_id_idx")]
public partial class Project
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("domain")]
    public string? Domain { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("archived_at")]
    public string? ArchivedAt { get; set; }

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("ai_research_keywords")]
    public string? AiResearchKeywords { get; set; }

    [Column("indexnow_key")]
    public string? IndexnowKey { get; set; }

    [Column("brand_name")]
    public string? BrandName { get; set; }

    [Column("analytics_provider")]
    public string? AnalyticsProvider { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<AgentThread> AgentThreads { get; set; } = new List<AgentThread>();

    [InverseProperty("Project")]
    public virtual ICollection<AiRun> AiRuns { get; set; } = new List<AiRun>();

    [InverseProperty("Project")]
    public virtual AiTracker? AiTracker { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<AnalyticsKeyConnection> AnalyticsKeyConnections { get; set; } = new List<AnalyticsKeyConnection>();

    [InverseProperty("Project")]
    public virtual Audit? Audit { get; set; }

    [InverseProperty("Project")]
    public virtual AuditSchedule? AuditSchedule { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<BacklinkSnapshot> BacklinkSnapshots { get; set; } = new List<BacklinkSnapshot>();

    [InverseProperty("Project")]
    public virtual ICollection<CrawlerCredential> CrawlerCredentials { get; set; } = new List<CrawlerCredential>();

    [InverseProperty("Project")]
    public virtual ICollection<DashboardStepDismissal> DashboardStepDismissals { get; set; } = new List<DashboardStepDismissal>();

    [InverseProperty("Project")]
    public virtual Ga4Connection? Ga4Connection { get; set; }

    [InverseProperty("Project")]
    public virtual GscConnection? GscConnection { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<KeywordMetric> KeywordMetrics { get; set; } = new List<KeywordMetric>();

    [InverseProperty("Project")]
    public virtual ICollection<LocalRankCheck> LocalRankChecks { get; set; } = new List<LocalRankCheck>();

    [InverseProperty("Project")]
    public virtual ICollection<LocalRankScan> LocalRankScans { get; set; } = new List<LocalRankScan>();

    [InverseProperty("Project")]
    public virtual ICollection<LocalRankTracker> LocalRankTrackers { get; set; } = new List<LocalRankTracker>();

    [InverseProperty("Project")]
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    [ForeignKey("OrganizationId")]
    [InverseProperty("Project")]
    public virtual Organization Organization { get; set; } = null!;

    [InverseProperty("Project")]
    public virtual ProjectActivationState? ProjectActivationState { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<ProjectCompetitor> ProjectCompetitors { get; set; } = new List<ProjectCompetitor>();

    [InverseProperty("Project")]
    public virtual ICollection<ProjectContextSection> ProjectContextSections { get; set; } = new List<ProjectContextSection>();

    [InverseProperty("Project")]
    public virtual ProjectEmbed? ProjectEmbed { get; set; }

    [InverseProperty("Project")]
    public virtual ICollection<ProjectKeyPage> ProjectKeyPages { get; set; } = new List<ProjectKeyPage>();

    [InverseProperty("Project")]
    public virtual ICollection<ProjectResearchLog> ProjectResearchLogs { get; set; } = new List<ProjectResearchLog>();

    [InverseProperty("Project")]
    public virtual ICollection<RankCheckRun> RankCheckRuns { get; set; } = new List<RankCheckRun>();

    [InverseProperty("Project")]
    public virtual ICollection<RankTrackingConfig> RankTrackingConfigs { get; set; } = new List<RankTrackingConfig>();

    [InverseProperty("Project")]
    public virtual ICollection<ReportTemplate> ReportTemplates { get; set; } = new List<ReportTemplate>();

    [InverseProperty("Project")]
    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();

    [InverseProperty("Project")]
    public virtual ICollection<SamSession> SamSessions { get; set; } = new List<SamSession>();

    [InverseProperty("Project")]
    public virtual ICollection<SavedKeywordTag> SavedKeywordTags { get; set; } = new List<SavedKeywordTag>();

    [InverseProperty("Project")]
    public virtual ICollection<SavedKeyword> SavedKeywords { get; set; } = new List<SavedKeyword>();

    [ForeignKey("ProjectId")]
    [InverseProperty("Projects")]
    public virtual ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    [ForeignKey("ProjectId")]
    [InverseProperty("Projects")]
    public virtual ICollection<Member> Members { get; set; } = new List<Member>();
}
