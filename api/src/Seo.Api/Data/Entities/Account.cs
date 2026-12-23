using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("account")]
[Index("AccountId", "ProviderId", Name = "account_accountId_providerId_idx")]
[Index("UserId", Name = "account_userId_idx")]
public partial class Account
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("account_id")]
    public string AccountId { get; set; } = null!;

    [Column("provider_id")]
    public string ProviderId { get; set; } = null!;

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("access_token")]
    public string? AccessToken { get; set; }

    [Column("refresh_token")]
    public string? RefreshToken { get; set; }

    [Column("id_token")]
    public string? IdToken { get; set; }

    [Column("access_token_expires_at")]
    public DateTime? AccessTokenExpiresAt { get; set; }

    [Column("refresh_token_expires_at")]
    public DateTime? RefreshTokenExpiresAt { get; set; }

    [Column("scope")]
    public string? Scope { get; set; }

    [Column("password")]
    public string? Password { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Accounts")]
    public virtual User User { get; set; } = null!;
}
