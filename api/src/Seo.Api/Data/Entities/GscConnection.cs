using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("gsc_connections")]
[Index("OrganizationId", Name = "gsc_connections_organization_idx")]
[Index("ProjectId", Name = "gsc_connections_project_idx", IsUnique = true)]
public partial class GscConnection
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("site_url")]
    public string SiteUrl { get; set; } = null!;

    [Column("connected_by_user_id")]
    public string ConnectedByUserId { get; set; } = null!;

    [Column("connected_account_email")]
    public string? ConnectedAccountEmail { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [Column("gsc_account_id")]
    public string? GscAccountId { get; set; }

    [Column("platform")]
    public string? Platform { get; set; }

    [Column("platform_handle")]
    public string? PlatformHandle { get; set; }

    [InverseProperty("Connection")]
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    [ForeignKey("OrganizationId")]
    [InverseProperty("GscConnections")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("GscConnection")]
    public virtual Project Project { get; set; } = null!;

    [InverseProperty("Connection")]
    public virtual SearchNotificationState? SearchNotificationState { get; set; }
}
