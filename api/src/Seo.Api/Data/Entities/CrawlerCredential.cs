using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("crawler_credentials")]
[Index("ProjectId", "Host", Name = "crawler_credentials_project_host_idx", IsUnique = true)]
public partial class CrawlerCredential
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("host")]
    public string Host { get; set; } = null!;

    [Column("provider")]
    public string Provider { get; set; } = null!;

    [Column("signature_input")]
    public string SignatureInput { get; set; } = null!;

    [Column("signature")]
    public string Signature { get; set; } = null!;

    [Column("expires_at")]
    public string? ExpiresAt { get; set; }

    [Column("created_by_user_id")]
    public string? CreatedByUserId { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("CrawlerCredentials")]
    public virtual Project Project { get; set; } = null!;
}
