using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[PrimaryKey("NotificationId", "UserId")]
[Table("notification_reads")]
[Index("UserId", Name = "notification_reads_user_idx")]
public partial class NotificationRead
{
    [Key]
    [Column("notification_id")]
    public string NotificationId { get; set; } = null!;

    [Key]
    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("read_at")]
    public string ReadAt { get; set; } = null!;

    [ForeignKey("NotificationId")]
    [InverseProperty("NotificationReads")]
    public virtual Notification Notification { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("NotificationReads")]
    public virtual User User { get; set; } = null!;
}
