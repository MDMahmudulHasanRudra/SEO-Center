using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("project_embeds")]
[Index("Token", Name = "project_embeds_token_idx", IsUnique = true)]
public partial class ProjectEmbed
{
    [Key]
    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("token")]
    public string Token { get; set; } = null!;

    [Column("created_by_user_id")]
    public string CreatedByUserId { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("ProjectEmbeds")]
    public virtual User CreatedByUser { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("ProjectEmbed")]
    public virtual Project Project { get; set; } = null!;
}
