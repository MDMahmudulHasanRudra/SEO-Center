using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("account_deletion_requests")]
[Index("DeleteAfter", Name = "account_deletion_requests_delete_after_idx")]
public partial class AccountDeletionRequest
{
    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("requested_at")]
    public string RequestedAt { get; set; } = null!;

    [Column("delete_after")]
    public string DeleteAfter { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("AccountDeletionRequest")]
    public virtual User User { get; set; } = null!;
}
