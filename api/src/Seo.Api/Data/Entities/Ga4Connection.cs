using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("ga4_connections")]
[Index("ConnectedByUserId", "Ga4AccountId", Name = "ga4_connections_connector_idx")]
[Index("OrganizationId", Name = "ga4_connections_organization_idx")]
[Index("ProjectId", Name = "ga4_connections_project_idx", IsUnique = true)]
public partial class Ga4Connection
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("property_id")]
    public string PropertyId { get; set; } = null!;

    [Column("property_display_name")]
    public string PropertyDisplayName { get; set; } = null!;

    [Column("property_time_zone")]
    public string PropertyTimeZone { get; set; } = null!;

    [Column("property_currency_code")]
    public string PropertyCurrencyCode { get; set; } = null!;

    [Column("connected_by_user_id")]
    public string ConnectedByUserId { get; set; } = null!;

    [Column("ga4_account_id")]
    public string Ga4AccountId { get; set; } = null!;

    [Column("connected_account_email")]
    public string? ConnectedAccountEmail { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("Ga4Connections")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("Ga4Connection")]
    public virtual Project Project { get; set; } = null!;
}
