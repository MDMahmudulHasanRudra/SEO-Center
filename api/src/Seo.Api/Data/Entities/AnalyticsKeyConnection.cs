using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("analytics_key_connections")]
[Index("OrganizationId", Name = "analytics_key_connections_organization_idx")]
[Index("ProjectId", "Provider", Name = "analytics_key_connections_project_provider_idx", IsUnique = true)]
public partial class AnalyticsKeyConnection
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("provider")]
    public string Provider { get; set; } = null!;

    [Column("host")]
    public string Host { get; set; } = null!;

    [Column("encrypted_api_key")]
    public string? EncryptedApiKey { get; set; }

    [Column("api_key_hint")]
    public string? ApiKeyHint { get; set; }

    [Column("site_id")]
    public string SiteId { get; set; } = null!;

    [Column("site_name")]
    public string SiteName { get; set; } = null!;

    [Column("time_zone")]
    public string TimeZone { get; set; } = null!;

    [Column("connected_by_user_id")]
    public string ConnectedByUserId { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("AnalyticsKeyConnections")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("AnalyticsKeyConnections")]
    public virtual Project Project { get; set; } = null!;
}
