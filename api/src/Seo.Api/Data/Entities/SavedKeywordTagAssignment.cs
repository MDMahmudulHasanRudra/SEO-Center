using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Keyless]
[Table("saved_keyword_tag_assignments")]
[Index("TagId", Name = "saved_keyword_tag_assignments_tag_idx")]
[Index("SavedKeywordId", "TagId", Name = "saved_keyword_tag_assignments_unique_idx", IsUnique = true)]
public partial class SavedKeywordTagAssignment
{
    [Column("saved_keyword_id")]
    public string SavedKeywordId { get; set; } = null!;

    [Column("tag_id")]
    public string TagId { get; set; } = null!;

    [Column("created_at")]
    public string CreatedAt { get; set; } = null!;

    [ForeignKey("SavedKeywordId")]
    public virtual SavedKeyword SavedKeyword { get; set; } = null!;

    [ForeignKey("TagId")]
    public virtual SavedKeywordTag Tag { get; set; } = null!;
}
