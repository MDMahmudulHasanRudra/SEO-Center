using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("data_refresh_claims")]
public partial class DataRefreshClaim
{
    [Key]
    [Column("key")]
    public string Key { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("token")]
    public string Token { get; set; } = null!;

    [Column("next_attempt_at")]
    public long NextAttemptAt { get; set; }

    [ForeignKey("OrganizationId")]
    [InverseProperty("DataRefreshClaims")]
    public virtual Organization Organization { get; set; } = null!;
}
