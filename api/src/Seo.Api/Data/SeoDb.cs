using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Data.Entities;

namespace Seo.Api.Data;

public partial class SeoDb : DbContext
{
    public SeoDb(DbContextOptions<SeoDb> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<AccountDeletionRequest> AccountDeletionRequests { get; set; }

    public virtual DbSet<AgentThread> AgentThreads { get; set; }

    public virtual DbSet<AgentTurn> AgentTurns { get; set; }

    public virtual DbSet<AiMatch> AiMatches { get; set; }

    public virtual DbSet<AiObservation> AiObservations { get; set; }

    public virtual DbSet<AiPrompt> AiPrompts { get; set; }

    public virtual DbSet<AiRun> AiRuns { get; set; }

    public virtual DbSet<AiSource> AiSources { get; set; }

    public virtual DbSet<AiTracker> AiTrackers { get; set; }

    public virtual DbSet<AnalyticsKeyConnection> AnalyticsKeyConnections { get; set; }

    public virtual DbSet<Apikey> Apikeys { get; set; }

    public virtual DbSet<Audit> Audits { get; set; }

    public virtual DbSet<AuditIssue> AuditIssues { get; set; }

    public virtual DbSet<AuditLighthouseResult> AuditLighthouseResults { get; set; }

    public virtual DbSet<AuditPage> AuditPages { get; set; }

    public virtual DbSet<AuditSchedule> AuditSchedules { get; set; }

    public virtual DbSet<BacklinkSnapshot> BacklinkSnapshots { get; set; }

    public virtual DbSet<BillingCustomerStatus> BillingCustomerStatuses { get; set; }

    public virtual DbSet<CrawlerCredential> CrawlerCredentials { get; set; }

    public virtual DbSet<DashboardStepDismissal> DashboardStepDismissals { get; set; }

    public virtual DbSet<DataRefreshClaim> DataRefreshClaims { get; set; }

    public virtual DbSet<EveryAppTransfer> EveryAppTransfers { get; set; }

    public virtual DbSet<EveryAppTransferUser> EveryAppTransferUsers { get; set; }

    public virtual DbSet<Ga4Connection> Ga4Connections { get; set; }

    public virtual DbSet<GscConnection> GscConnections { get; set; }

    public virtual DbSet<GuestAccount> GuestAccounts { get; set; }

    public virtual DbSet<Invitation> Invitations { get; set; }

    public virtual DbSet<KeywordMetric> KeywordMetrics { get; set; }

    public virtual DbSet<LocalRankBusiness> LocalRankBusinesses { get; set; }

    public virtual DbSet<LocalRankCheck> LocalRankChecks { get; set; }

    public virtual DbSet<LocalRankKeyword> LocalRankKeywords { get; set; }

    public virtual DbSet<LocalRankPoint> LocalRankPoints { get; set; }

    public virtual DbSet<LocalRankResult> LocalRankResults { get; set; }

    public virtual DbSet<LocalRankScan> LocalRankScans { get; set; }

    public virtual DbSet<LocalRankTracker> LocalRankTrackers { get; set; }

    public virtual DbSet<Member> Members { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<NotificationRead> NotificationReads { get; set; }

    public virtual DbSet<Organization> Organizations { get; set; }

    public virtual DbSet<OrganizationActivationState> OrganizationActivationStates { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<ProjectActivationState> ProjectActivationStates { get; set; }

    public virtual DbSet<ProjectCompetitor> ProjectCompetitors { get; set; }

    public virtual DbSet<ProjectContextSection> ProjectContextSections { get; set; }

    public virtual DbSet<ProjectEmbed> ProjectEmbeds { get; set; }

    public virtual DbSet<ProjectKeyPage> ProjectKeyPages { get; set; }

    public virtual DbSet<ProjectResearchLog> ProjectResearchLogs { get; set; }

    public virtual DbSet<RankCheckRun> RankCheckRuns { get; set; }

    public virtual DbSet<RankSnapshot> RankSnapshots { get; set; }

    public virtual DbSet<RankTrackingConfig> RankTrackingConfigs { get; set; }

    public virtual DbSet<RankTrackingKeyword> RankTrackingKeywords { get; set; }

    public virtual DbSet<Report> Reports { get; set; }

    public virtual DbSet<ReportTemplate> ReportTemplates { get; set; }

    public virtual DbSet<SamSession> SamSessions { get; set; }

    public virtual DbSet<SavedKeyword> SavedKeywords { get; set; }

    public virtual DbSet<SavedKeywordTag> SavedKeywordTags { get; set; }

    public virtual DbSet<SavedKeywordTagAssignment> SavedKeywordTagAssignments { get; set; }

    public virtual DbSet<SearchNotificationState> SearchNotificationStates { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<StripeProjectsGrant> StripeProjectsGrants { get; set; }

    public virtual DbSet<StripeProjectsResource> StripeProjectsResources { get; set; }

    public virtual DbSet<TelemetryState> TelemetryStates { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserOnboardingAnswer> UserOnboardingAnswers { get; set; }

    public virtual DbSet<UserSignupCampaign> UserSignupCampaigns { get; set; }

    public virtual DbSet<Verification> Verifications { get; set; }

    public virtual DbSet<WeeklyReportSend> WeeklyReportSends { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("account_pkey");

            entity.HasIndex(e => new { e.UserId, e.ProviderId, e.AccountId }, "account_google_grant_owner_idx")
                .IsUnique()
                .HasFilter("(provider_id = ANY (ARRAY['google-search-console'::text, 'google-analytics'::text]))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(d => d.User).WithMany(p => p.Accounts).HasConstraintName("account_user_id_user_id_fk");
        });

        modelBuilder.Entity<AccountDeletionRequest>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("account_deletion_requests_pkey");

            entity.HasOne(d => d.User).WithOne(p => p.AccountDeletionRequest).HasConstraintName("account_deletion_requests_user_id_user_id_fk");
        });

        modelBuilder.Entity<AgentThread>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("agent_threads_pkey");

            entity.HasOne(d => d.Project).WithMany(p => p.AgentThreads).HasConstraintName("agent_threads_project_id_projects_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.AgentThreads).HasConstraintName("agent_threads_user_id_user_id_fk");
        });

        modelBuilder.Entity<AgentTurn>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("agent_turns_pkey");

            entity.HasOne(d => d.Thread).WithMany(p => p.AgentTurns).HasConstraintName("agent_turns_thread_id_agent_threads_id_fk");
        });

        modelBuilder.Entity<AiMatch>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_matches_pkey");

            entity.HasOne(d => d.Observation).WithMany(p => p.AiMatches).HasConstraintName("ai_matches_observation_id_ai_observations_id_fk");
        });

        modelBuilder.Entity<AiObservation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_observations_pkey");

            entity.Property(e => e.Status).HasDefaultValueSql("'pending'::text");

            entity.HasOne(d => d.Prompt).WithMany(p => p.AiObservations).HasConstraintName("ai_observations_prompt_id_ai_prompts_id_fk");

            entity.HasOne(d => d.Run).WithMany(p => p.AiObservations).HasConstraintName("ai_observations_run_id_ai_runs_id_fk");
        });

        modelBuilder.Entity<AiPrompt>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_prompts_pkey");

            entity.HasOne(d => d.Tracker).WithMany(p => p.AiPrompts).HasConstraintName("ai_prompts_tracker_id_ai_trackers_id_fk");
        });

        modelBuilder.Entity<AiRun>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_runs_pkey");

            entity.HasIndex(e => e.TrackerId, "ai_runs_one_active_idx")
                .IsUnique()
                .HasFilter("(status = ANY (ARRAY['queued'::text, 'running'::text]))");

            entity.Property(e => e.Status).HasDefaultValueSql("'queued'::text");

            entity.HasOne(d => d.Project).WithMany(p => p.AiRuns).HasConstraintName("ai_runs_project_id_projects_id_fk");

            entity.HasOne(d => d.Tracker).WithOne(p => p.AiRun).HasConstraintName("ai_runs_tracker_id_ai_trackers_id_fk");
        });

        modelBuilder.Entity<AiSource>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_sources_pkey");

            entity.HasOne(d => d.Observation).WithMany(p => p.AiSources).HasConstraintName("ai_sources_observation_id_ai_observations_id_fk");
        });

        modelBuilder.Entity<AiTracker>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_trackers_pkey");

            entity.Property(e => e.Chatgpt).HasDefaultValue(true);
            entity.Property(e => e.LanguageCode).HasDefaultValueSql("'en'::text");
            entity.Property(e => e.LocationCode).HasDefaultValue(2840);
            entity.Property(e => e.ScheduleInterval).HasDefaultValueSql("'weekly'::text");

            entity.HasOne(d => d.Project).WithOne(p => p.AiTracker).HasConstraintName("ai_trackers_project_id_projects_id_fk");
        });

        modelBuilder.Entity<AnalyticsKeyConnection>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("analytics_key_connections_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithMany(p => p.AnalyticsKeyConnections).HasConstraintName("analytics_key_connections_organization_id_organization_id_fk");

            entity.HasOne(d => d.Project).WithMany(p => p.AnalyticsKeyConnections).HasConstraintName("analytics_key_connections_project_id_projects_id_fk");
        });

        modelBuilder.Entity<Apikey>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("apikey_pkey");

            entity.Property(e => e.ConfigId).HasDefaultValueSql("'default'::text");
            entity.Property(e => e.Enabled).HasDefaultValue(true);
            entity.Property(e => e.RateLimitEnabled).HasDefaultValue(true);
            entity.Property(e => e.RateLimitMax).HasDefaultValue(120);
            entity.Property(e => e.RateLimitTimeWindow).HasDefaultValue(60000);
            entity.Property(e => e.RequestCount).HasDefaultValue(0);
        });

        modelBuilder.Entity<Audit>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audits_pkey");

            entity.HasIndex(e => e.ProjectId, "audits_running_scheduled_idx")
                .IsUnique()
                .HasFilter("((trigger = 'scheduled'::text) AND (status = 'running'::text))");

            entity.HasIndex(e => new { e.ProjectId, e.ScheduledFor }, "audits_scheduled_slot_idx")
                .IsUnique()
                .HasFilter("(scheduled_for IS NOT NULL)");

            entity.Property(e => e.Config).HasDefaultValueSql("'{}'::text");
            entity.Property(e => e.CurrentPhase).HasDefaultValueSql("'discovery'::text");
            entity.Property(e => e.StartedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.Status).HasDefaultValueSql("'running'::text");
            entity.Property(e => e.Trigger).HasDefaultValueSql("'manual'::text");

            entity.HasOne(d => d.Project).WithOne(p => p.Audit).HasConstraintName("audits_project_id_projects_id_fk");
        });

        modelBuilder.Entity<AuditIssue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audit_issues_pkey");

            entity.Property(e => e.Severity).HasDefaultValueSql("'info'::text");

            entity.HasOne(d => d.Audit).WithMany(p => p.AuditIssues).HasConstraintName("audit_issues_audit_id_audits_id_fk");

            entity.HasOne(d => d.Page).WithMany(p => p.AuditIssues)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("audit_issues_page_id_audit_pages_id_fk");
        });

        modelBuilder.Entity<AuditLighthouseResult>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audit_lighthouse_results_pkey");

            entity.HasOne(d => d.Audit).WithMany(p => p.AuditLighthouseResults).HasConstraintName("audit_lighthouse_results_audit_id_audits_id_fk");

            entity.HasOne(d => d.Page).WithMany(p => p.AuditLighthouseResults).HasConstraintName("audit_lighthouse_results_page_id_audit_pages_id_fk");
        });

        modelBuilder.Entity<AuditPage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audit_pages_pkey");

            entity.Property(e => e.FetchClass).HasDefaultValueSql("'ok'::text");
            entity.Property(e => e.IsIndexable).HasDefaultValue(true);

            entity.HasOne(d => d.Audit).WithMany(p => p.AuditPages).HasConstraintName("audit_pages_audit_id_audits_id_fk");
        });

        modelBuilder.Entity<AuditSchedule>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("audit_schedules_pkey");

            entity.Property(e => e.ExcludePaths).HasDefaultValueSql("'[]'::text");
            entity.Property(e => e.LighthouseStrategy).HasDefaultValueSql("'none'::text");
            entity.Property(e => e.MaxPages).HasDefaultValue(50);
            entity.Property(e => e.Revision).HasDefaultValue(1);
            entity.Property(e => e.ScheduleInterval).HasDefaultValueSql("'manual'::text");

            entity.HasOne(d => d.Project).WithOne(p => p.AuditSchedule).HasConstraintName("audit_schedules_project_id_projects_id_fk");
        });

        modelBuilder.Entity<BacklinkSnapshot>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("backlink_snapshots_pkey");

            entity.Property(e => e.CapturedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.BacklinkSnapshots).HasConstraintName("backlink_snapshots_project_id_projects_id_fk");
        });

        modelBuilder.Entity<BillingCustomerStatus>(entity =>
        {
            entity.HasKey(e => e.OrganizationId).HasName("billing_customer_status_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithOne(p => p.BillingCustomerStatus).HasConstraintName("billing_customer_status_organization_id_organization_id_fk");
        });

        modelBuilder.Entity<CrawlerCredential>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("crawler_credentials_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.CrawlerCredentials).HasConstraintName("crawler_credentials_project_id_projects_id_fk");
        });

        modelBuilder.Entity<DashboardStepDismissal>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.ProjectId, e.Step }).HasName("dashboard_step_dismissals_user_id_project_id_step_pk");

            entity.HasOne(d => d.Project).WithMany(p => p.DashboardStepDismissals).HasConstraintName("dashboard_step_dismissals_project_id_projects_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.DashboardStepDismissals).HasConstraintName("dashboard_step_dismissals_user_id_user_id_fk");
        });

        modelBuilder.Entity<DataRefreshClaim>(entity =>
        {
            entity.HasKey(e => e.Key).HasName("data_refresh_claims_pkey");

            entity.HasOne(d => d.Organization).WithMany(p => p.DataRefreshClaims).HasConstraintName("data_refresh_claims_organization_id_organization_id_fk");
        });

        modelBuilder.Entity<EveryAppTransfer>(entity =>
        {
            entity.HasKey(e => e.SecretHash).HasName("every_app_transfers_pkey");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.EveryAppTransfers).HasConstraintName("every_app_transfers_created_by_user_id_user_id_fk");
        });

        modelBuilder.Entity<EveryAppTransferUser>(entity =>
        {
            entity.HasKey(e => new { e.SecretHash, e.PreviousUserId }).HasName("every_app_transfer_users_secret_hash_previous_user_id_pk");

            entity.HasOne(d => d.SecretHashNavigation).WithMany(p => p.EveryAppTransferUsers).HasConstraintName("every_app_transfer_users_secret_hash_every_app_transfers_secret");

            entity.HasOne(d => d.User).WithMany(p => p.EveryAppTransferUsers).HasConstraintName("every_app_transfer_users_user_id_user_id_fk");
        });

        modelBuilder.Entity<Ga4Connection>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ga4_connections_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithMany(p => p.Ga4Connections).HasConstraintName("ga4_connections_organization_id_organization_id_fk");

            entity.HasOne(d => d.Project).WithOne(p => p.Ga4Connection).HasConstraintName("ga4_connections_project_id_projects_id_fk");
        });

        modelBuilder.Entity<GscConnection>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("gsc_connections_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithMany(p => p.GscConnections).HasConstraintName("gsc_connections_organization_id_organization_id_fk");

            entity.HasOne(d => d.Project).WithOne(p => p.GscConnection).HasConstraintName("gsc_connections_project_id_projects_id_fk");
        });

        modelBuilder.Entity<GuestAccount>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("guest_accounts_pkey");

            entity.HasOne(d => d.ClaimedByUser).WithMany(p => p.GuestAccounts)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("guest_accounts_claimed_by_user_id_user_id_fk");
        });

        modelBuilder.Entity<Invitation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("invitation_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.Status).HasDefaultValueSql("'pending'::text");

            entity.HasOne(d => d.Inviter).WithMany(p => p.Invitations).HasConstraintName("invitation_inviter_id_user_id_fk");

            entity.HasOne(d => d.Organization).WithMany(p => p.Invitations).HasConstraintName("invitation_organization_id_organization_id_fk");

            entity.HasMany(d => d.Projects).WithMany(p => p.Invitations)
                .UsingEntity<Dictionary<string, object>>(
                    "InvitationProject",
                    r => r.HasOne<Project>().WithMany()
                        .HasForeignKey("ProjectId")
                        .HasConstraintName("invitation_projects_project_id_projects_id_fk"),
                    l => l.HasOne<Invitation>().WithMany()
                        .HasForeignKey("InvitationId")
                        .HasConstraintName("invitation_projects_invitation_id_invitation_id_fk"),
                    j =>
                    {
                        j.HasKey("InvitationId", "ProjectId").HasName("invitation_projects_invitation_id_project_id_pk");
                        j.ToTable("invitation_projects");
                        j.HasIndex(new[] { "ProjectId" }, "invitation_projects_project_idx");
                        j.IndexerProperty<string>("InvitationId").HasColumnName("invitation_id");
                        j.IndexerProperty<string>("ProjectId").HasColumnName("project_id");
                    });
        });

        modelBuilder.Entity<KeywordMetric>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("keyword_metrics_pkey");

            entity.Property(e => e.FetchedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.LanguageCode).HasDefaultValueSql("'en'::text");

            entity.HasOne(d => d.Project).WithMany(p => p.KeywordMetrics).HasConstraintName("keyword_metrics_project_id_projects_id_fk");
        });

        modelBuilder.Entity<LocalRankBusiness>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_businesses_pkey");

            entity.HasOne(d => d.Scan).WithMany(p => p.LocalRankBusinesses).HasConstraintName("local_rank_businesses_scan_id_local_rank_scans_id_fk");
        });

        modelBuilder.Entity<LocalRankCheck>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_checks_pkey");

            entity.HasIndex(e => e.TrackerId, "local_rank_checks_one_active_idx")
                .IsUnique()
                .HasFilter("(status = ANY (ARRAY['queued'::text, 'running'::text]))");

            entity.Property(e => e.Trigger).HasDefaultValueSql("'manual'::text");

            entity.HasOne(d => d.Project).WithMany(p => p.LocalRankChecks).HasConstraintName("local_rank_checks_project_id_projects_id_fk");

            entity.HasOne(d => d.Tracker).WithOne(p => p.LocalRankCheck).HasConstraintName("local_rank_checks_tracker_id_local_rank_trackers_id_fk");
        });

        modelBuilder.Entity<LocalRankKeyword>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_keywords_pkey");

            entity.HasOne(d => d.Tracker).WithMany(p => p.LocalRankKeywords).HasConstraintName("local_rank_keywords_tracker_id_local_rank_trackers_id_fk");
        });

        modelBuilder.Entity<LocalRankPoint>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_points_pkey");

            entity.HasOne(d => d.Scan).WithMany(p => p.LocalRankPoints).HasConstraintName("local_rank_points_scan_id_local_rank_scans_id_fk");
        });

        modelBuilder.Entity<LocalRankResult>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_results_pkey");

            entity.HasOne(d => d.Business).WithMany(p => p.LocalRankResults).HasConstraintName("local_rank_results_business_id_local_rank_businesses_id_fk");

            entity.HasOne(d => d.Point).WithMany(p => p.LocalRankResults).HasConstraintName("local_rank_results_point_id_local_rank_points_id_fk");
        });

        modelBuilder.Entity<LocalRankScan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_scans_pkey");

            entity.HasOne(d => d.Check).WithMany(p => p.LocalRankScans).HasConstraintName("local_rank_scans_check_id_local_rank_checks_id_fk");

            entity.HasOne(d => d.Keyword).WithMany(p => p.LocalRankScans).HasConstraintName("local_rank_scans_keyword_id_local_rank_keywords_id_fk");

            entity.HasOne(d => d.Project).WithMany(p => p.LocalRankScans).HasConstraintName("local_rank_scans_project_id_projects_id_fk");

            entity.HasOne(d => d.Tracker).WithMany(p => p.LocalRankScans).HasConstraintName("local_rank_scans_tracker_id_local_rank_trackers_id_fk");
        });

        modelBuilder.Entity<LocalRankTracker>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("local_rank_trackers_pkey");

            entity.Property(e => e.ScheduleInterval).HasDefaultValueSql("'manual'::text");

            entity.HasOne(d => d.Project).WithMany(p => p.LocalRankTrackers).HasConstraintName("local_rank_trackers_project_id_projects_id_fk");
        });

        modelBuilder.Entity<Member>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("member_pkey");

            entity.Property(e => e.Role).HasDefaultValueSql("'member'::text");

            entity.HasOne(d => d.Organization).WithMany(p => p.Members).HasConstraintName("member_organization_id_organization_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.Members).HasConstraintName("member_user_id_user_id_fk");

            entity.HasMany(d => d.Projects).WithMany(p => p.Members)
                .UsingEntity<Dictionary<string, object>>(
                    "MemberProject",
                    r => r.HasOne<Project>().WithMany()
                        .HasForeignKey("ProjectId")
                        .HasConstraintName("member_projects_project_id_projects_id_fk"),
                    l => l.HasOne<Member>().WithMany()
                        .HasForeignKey("MemberId")
                        .HasConstraintName("member_projects_member_id_member_id_fk"),
                    j =>
                    {
                        j.HasKey("MemberId", "ProjectId").HasName("member_projects_member_id_project_id_pk");
                        j.ToTable("member_projects");
                        j.HasIndex(new[] { "ProjectId" }, "member_projects_project_idx");
                        j.IndexerProperty<string>("MemberId").HasColumnName("member_id");
                        j.IndexerProperty<string>("ProjectId").HasColumnName("project_id");
                    });
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("notifications_pkey");

            entity.HasOne(d => d.Audit).WithOne(p => p.NotificationAudit)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("notifications_audit_id_audits_id_fk");

            entity.HasOne(d => d.Connection).WithMany(p => p.Notifications)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("notifications_connection_id_gsc_connections_id_fk");

            entity.HasOne(d => d.PreviousAudit).WithMany(p => p.NotificationPreviousAudits)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("notifications_previous_audit_id_audits_id_fk");

            entity.HasOne(d => d.Project).WithMany(p => p.Notifications).HasConstraintName("notifications_project_id_projects_id_fk");
        });

        modelBuilder.Entity<NotificationRead>(entity =>
        {
            entity.HasKey(e => new { e.NotificationId, e.UserId }).HasName("notification_reads_notification_id_user_id_pk");

            entity.HasOne(d => d.Notification).WithMany(p => p.NotificationReads).HasConstraintName("notification_reads_notification_id_notifications_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.NotificationReads).HasConstraintName("notification_reads_user_id_user_id_fk");
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("organization_pkey");
        });

        modelBuilder.Entity<OrganizationActivationState>(entity =>
        {
            entity.HasKey(e => e.OrganizationId).HasName("organization_activation_state_pkey");

            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithOne(p => p.OrganizationActivationState).HasConstraintName("organization_activation_state_organization_id_organization_id_f");
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("projects_pkey");

            entity.HasIndex(e => e.OrganizationId, "projects_one_default_per_organization_idx")
                .IsUnique()
                .HasFilter("((name = 'Default'::text) AND (domain IS NULL) AND (archived_at IS NULL))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.LanguageCode).HasDefaultValueSql("'en'::text");
            entity.Property(e => e.LocationCode).HasDefaultValue(2840);

            entity.HasOne(d => d.Organization).WithOne(p => p.Project).HasConstraintName("projects_organization_id_organization_id_fk");
        });

        modelBuilder.Entity<ProjectActivationState>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("project_activation_state_pkey");

            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithOne(p => p.ProjectActivationState).HasConstraintName("project_activation_state_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ProjectCompetitor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("project_competitors_pkey");

            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectCompetitors).HasConstraintName("project_competitors_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ProjectContextSection>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.Key }).HasName("project_context_sections_project_id_key_pk");

            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectContextSections).HasConstraintName("project_context_sections_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ProjectEmbed>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("project_embeds_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.ProjectEmbeds).HasConstraintName("project_embeds_created_by_user_id_user_id_fk");

            entity.HasOne(d => d.Project).WithOne(p => p.ProjectEmbed).HasConstraintName("project_embeds_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ProjectKeyPage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("project_key_pages_pkey");

            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectKeyPages).HasConstraintName("project_key_pages_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ProjectResearchLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("project_research_log_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectResearchLogs).HasConstraintName("project_research_log_project_id_projects_id_fk");
        });

        modelBuilder.Entity<RankCheckRun>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("rank_check_runs_pkey");

            entity.HasIndex(e => e.ConfigId, "rank_check_runs_one_active_per_config_idx")
                .IsUnique()
                .HasFilter("(status = ANY (ARRAY['pending'::text, 'running'::text]))");

            entity.Property(e => e.StartedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.Status).HasDefaultValueSql("'pending'::text");

            entity.HasOne(d => d.Config).WithOne(p => p.RankCheckRun).HasConstraintName("rank_check_runs_config_id_rank_tracking_configs_id_fk");

            entity.HasOne(d => d.Project).WithMany(p => p.RankCheckRuns).HasConstraintName("rank_check_runs_project_id_projects_id_fk");
        });

        modelBuilder.Entity<RankSnapshot>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("rank_snapshots_pkey");

            entity.Property(e => e.CheckedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Run).WithMany(p => p.RankSnapshots).HasConstraintName("rank_snapshots_run_id_rank_check_runs_id_fk");
        });

        modelBuilder.Entity<RankTrackingConfig>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("rank_tracking_configs_pkey");

            entity.HasIndex(e => new { e.ProjectId, e.Domain, e.LocationCode, e.LanguageCode, e.LocationName }, "rank_tracking_configs_local_idx")
                .IsUnique()
                .HasFilter("(location_name IS NOT NULL)");

            entity.HasIndex(e => new { e.ProjectId, e.Domain, e.LocationCode, e.LanguageCode }, "rank_tracking_configs_national_idx")
                .IsUnique()
                .HasFilter("(location_name IS NULL)");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.Devices).HasDefaultValueSql("'both'::text");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LanguageCode).HasDefaultValueSql("'en'::text");
            entity.Property(e => e.LocationCode).HasDefaultValue(2840);
            entity.Property(e => e.ScheduleInterval).HasDefaultValueSql("'weekly'::text");

            entity.HasOne(d => d.Project).WithMany(p => p.RankTrackingConfigs).HasConstraintName("rank_tracking_configs_project_id_projects_id_fk");
        });

        modelBuilder.Entity<RankTrackingKeyword>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("rank_tracking_keywords_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Config).WithMany(p => p.RankTrackingKeywords).HasConstraintName("rank_tracking_keywords_config_id_rank_tracking_configs_id_fk");
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("reports_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.Reports).HasConstraintName("reports_project_id_projects_id_fk");
        });

        modelBuilder.Entity<ReportTemplate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("report_templates_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.ReportTemplates).HasConstraintName("report_templates_project_id_projects_id_fk");
        });

        modelBuilder.Entity<SamSession>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("sam_sessions_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.Title).HasDefaultValueSql("'New chat'::text");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.SamSessions).HasConstraintName("sam_sessions_project_id_projects_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.SamSessions).HasConstraintName("sam_sessions_user_id_user_id_fk");
        });

        modelBuilder.Entity<SavedKeyword>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("saved_keywords_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.LanguageCode).HasDefaultValueSql("'en'::text");
            entity.Property(e => e.LocationCode).HasDefaultValue(2840);

            entity.HasOne(d => d.Project).WithMany(p => p.SavedKeywords).HasConstraintName("saved_keywords_project_id_projects_id_fk");
        });

        modelBuilder.Entity<SavedKeywordTag>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("saved_keyword_tags_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Project).WithMany(p => p.SavedKeywordTags).HasConstraintName("saved_keyword_tags_project_id_projects_id_fk");
        });

        modelBuilder.Entity<SavedKeywordTagAssignment>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.SavedKeyword).WithMany().HasConstraintName("saved_keyword_tag_assignments_saved_keyword_id_saved_keywords_i");

            entity.HasOne(d => d.Tag).WithMany().HasConstraintName("saved_keyword_tag_assignments_tag_id_saved_keyword_tags_id_fk");
        });

        modelBuilder.Entity<SearchNotificationState>(entity =>
        {
            entity.HasKey(e => e.ConnectionId).HasName("search_notification_state_pkey");

            entity.HasOne(d => d.Connection).WithOne(p => p.SearchNotificationState).HasConstraintName("search_notification_state_connection_id_gsc_connections_id_fk");
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("session_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(d => d.User).WithMany(p => p.Sessions).HasConstraintName("session_user_id_user_id_fk");
        });

        modelBuilder.Entity<StripeProjectsGrant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("stripe_projects_grant_pkey");

            entity.HasOne(d => d.Organization).WithMany(p => p.StripeProjectsGrants).HasConstraintName("stripe_projects_grant_organization_id_organization_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.StripeProjectsGrants).HasConstraintName("stripe_projects_grant_user_id_user_id_fk");
        });

        modelBuilder.Entity<StripeProjectsResource>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("stripe_projects_resource_pkey");

            entity.HasOne(d => d.Organization).WithMany(p => p.StripeProjectsResources).HasConstraintName("stripe_projects_resource_organization_id_organization_id_fk");

            entity.HasOne(d => d.User).WithMany(p => p.StripeProjectsResources).HasConstraintName("stripe_projects_resource_user_id_user_id_fk");
        });

        modelBuilder.Entity<TelemetryState>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("telemetry_state_pkey");

            entity.Property(e => e.Id).HasDefaultValue(1);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("user_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<UserOnboardingAnswer>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("user_onboarding_answers_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");
            entity.Property(e => e.InterestedFeatures).HasDefaultValueSql("'[]'::text");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD\"T\"HH24:MI:SS.MS\"Z\"'::text)");

            entity.HasOne(d => d.Organization).WithMany(p => p.UserOnboardingAnswers).HasConstraintName("user_onboarding_answers_organization_id_organization_id_fk");

            entity.HasOne(d => d.User).WithOne(p => p.UserOnboardingAnswer).HasConstraintName("user_onboarding_answers_user_id_user_id_fk");
        });

        modelBuilder.Entity<UserSignupCampaign>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("user_signup_campaigns_pkey");

            entity.HasOne(d => d.Organization).WithMany(p => p.UserSignupCampaigns)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("user_signup_campaigns_organization_id_organization_id_fk");

            entity.HasOne(d => d.User).WithOne(p => p.UserSignupCampaign).HasConstraintName("user_signup_campaigns_user_id_user_id_fk");
        });

        modelBuilder.Entity<Verification>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("verification_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<WeeklyReportSend>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.WeekStart }).HasName("weekly_report_sends_user_id_week_start_pk");

            entity.HasOne(d => d.User).WithMany(p => p.WeeklyReportSends).HasConstraintName("weekly_report_sends_user_id_user_id_fk");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
