using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[PrimaryKey("SecretHash", "PreviousUserId")]
[Table("every_app_transfer_users")]
public partial class EveryAppTransferUser
{
    [Key]
    [Column("secret_hash")]
    public string SecretHash { get; set; } = null!;

    [Key]
    [Column("previous_user_id")]
    public string PreviousUserId { get; set; } = null!;

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [ForeignKey("SecretHash")]
    [InverseProperty("EveryAppTransferUsers")]
    public virtual EveryAppTransfer SecretHashNavigation { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("EveryAppTransferUsers")]
    public virtual User User { get; set; } = null!;
}
