using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("search_notification_state")]
public partial class SearchNotificationState
{
    [Key]
    [Column("connection_id")]
    public string ConnectionId { get; set; } = null!;

    [Column("end_date")]
    public string EndDate { get; set; } = null!;

    [Column("decline")]
    public string Decline { get; set; } = null!;

    [Column("last_win")]
    public string? LastWin { get; set; }

    [ForeignKey("ConnectionId")]
    [InverseProperty("SearchNotificationState")]
    public virtual GscConnection Connection { get; set; } = null!;
}
