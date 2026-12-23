using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("apikey")]
[Index("ConfigId", Name = "apikey_configId_idx")]
[Index("Key", Name = "apikey_key_idx")]
[Index("ReferenceId", Name = "apikey_referenceId_idx")]
public partial class Apikey
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("config_id")]
    public string ConfigId { get; set; } = null!;

    [Column("name")]
    public string? Name { get; set; }

    [Column("start")]
    public string? Start { get; set; }

    [Column("prefix")]
    public string? Prefix { get; set; }

    [Column("key")]
    public string Key { get; set; } = null!;

    [Column("reference_id")]
    public string ReferenceId { get; set; } = null!;

    [Column("refill_interval")]
    public int? RefillInterval { get; set; }

    [Column("refill_amount")]
    public int? RefillAmount { get; set; }

    [Column("last_refill_at")]
    public DateTime? LastRefillAt { get; set; }

    [Column("enabled")]
    public bool? Enabled { get; set; }

    [Column("rate_limit_enabled")]
    public bool? RateLimitEnabled { get; set; }

    [Column("rate_limit_time_window")]
    public int? RateLimitTimeWindow { get; set; }

    [Column("rate_limit_max")]
    public int? RateLimitMax { get; set; }

    [Column("request_count")]
    public int? RequestCount { get; set; }

    [Column("remaining")]
    public int? Remaining { get; set; }

    [Column("last_request")]
    public DateTime? LastRequest { get; set; }

    [Column("expires_at")]
    public DateTime? ExpiresAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [Column("permissions")]
    public string? Permissions { get; set; }

    [Column("metadata")]
    public string? Metadata { get; set; }
}
