using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("billing_customer_status")]
public partial class BillingCustomerStatus
{
    [Key]
    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("is_paying")]
    public bool IsPaying { get; set; }

    [Column("paid_plan_id")]
    public string? PaidPlanId { get; set; }

    [Column("paid_plan_status")]
    public string? PaidPlanStatus { get; set; }

    [Column("customer_json")]
    public string CustomerJson { get; set; } = null!;

    [Column("synced_at")]
    public string SyncedAt { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("updated_at")]
    public string UpdatedAt { get; set; } = null!;

    [ForeignKey("OrganizationId")]
    [InverseProperty("BillingCustomerStatus")]
    public virtual Organization Organization { get; set; } = null!;
}
