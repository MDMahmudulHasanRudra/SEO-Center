using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("session")]
[Index("Token", Name = "session_token_unique", IsUnique = true)]
[Index("UpdatedAt", "UserId", Name = "session_updatedAt_userId_idx")]
[Index("UserId", Name = "session_userId_idx")]
public partial class Session
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("token")]
    public string Token { get; set; } = null!;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [Column("ip_address")]
    public string? IpAddress { get; set; }

    [Column("user_agent")]
    public string? UserAgent { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("active_organization_id")]
    public string? ActiveOrganizationId { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Sessions")]
    public virtual User User { get; set; } = null!;
}
