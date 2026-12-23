using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("saved_keywords")]
[Index("ProjectId", "CreatedAt", Name = "saved_keywords_project_created_idx")]
[Index("ProjectId", "Keyword", "LocationCode", "LanguageCode", Name = "saved_keywords_unique_project_keyword_location_language", IsUnique = true)]
public partial class SavedKeyword
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("project_id")]
    public string ProjectId { get; set; } = null!;

    [Column("keyword")]
    public string Keyword { get; set; } = null!;

    [Column("location_code")]
    public int LocationCode { get; set; }

    [Column("language_code")]
    public string LanguageCode { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("ProjectId")]
    [InverseProperty("SavedKeywords")]
    public virtual Project Project { get; set; } = null!;
}
