using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("every_app_transfers")]
public partial class EveryAppTransfer
{
    [Key]
    [Column("secret_hash")]
    public string SecretHash { get; set; } = null!;

    [Column("created_by_user_id")]
    public string CreatedByUserId { get; set; } = null!;

    [Column("expires_at")]
    public string ExpiresAt { get; set; } = null!;

    [Column("active_at")]
    public string? ActiveAt { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("EveryAppTransfers")]
    public virtual User CreatedByUser { get; set; } = null!;

    [InverseProperty("SecretHashNavigation")]
    public virtual ICollection<EveryAppTransferUser> EveryAppTransferUsers { get; set; } = new List<EveryAppTransferUser>();
}
