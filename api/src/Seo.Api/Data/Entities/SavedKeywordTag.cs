using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("saved_keyword_tags")]
[Index("ProjectId", "Name", Name = "saved_keyword_tags_project_name_idx")]
[Index("ProjectId", "NormalizedName", Name = "saved_keyword_tags_project_normalized_name_idx", IsUnique = true)]
public partial class SavedKeywordTag
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("normalized_name")]
    public string NormalizedName { get; set; } = null!;

    [Column("color")]
    public string? Color { get; set; }

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("SavedKeywordTags")]
    public virtual Project Project { get; set; } = null!;
}
