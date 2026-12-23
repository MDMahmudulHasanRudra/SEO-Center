using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("guest_accounts")]
[Index("ClaimToken", Name = "guest_accounts_claim_token_unique", IsUnique = true)]
[Index("IpHash", "Slot", Name = "guest_accounts_ip_hash_slot_idx", IsUnique = true)]
public partial class GuestAccount
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("ip_hash")]
    public string IpHash { get; set; } = null!;

    [Column("claim_token")]
    public string ClaimToken { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [Column("slot")]
    public int Slot { get; set; }

    [Column("agent")]
    public string? Agent { get; set; }

    [Column("claimed_by_user_id")]
    public string? ClaimedByUserId { get; set; }

    [ForeignKey("ClaimedByUserId")]
    [InverseProperty("GuestAccounts")]
    public virtual User? ClaimedByUser { get; set; }
}
