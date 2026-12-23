using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("verification")]
[Index("ExpiresAt", Name = "verification_expiresAt_idx")]
[Index("Identifier", Name = "verification_identifier_idx")]
public partial class Verification
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("identifier")]
    public string Identifier { get; set; } = null!;

    [Column("value")]
    public string Value { get; set; } = null!;

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }
}
