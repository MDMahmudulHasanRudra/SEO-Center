using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("member")]
[Index("OrganizationId", Name = "member_organizationId_idx")]
[Index("OrganizationId", "UserId", Name = "member_organizationId_userId_uidx", IsUnique = true)]
[Index("UserId", Name = "member_userId_idx")]
public partial class Member
{
    [Key]
    [Column("id")]
    public string Id { get; set; } = null!;

    [Column("organization_id")]
    public string OrganizationId { get; set; } = null!;

    [Column("user_id")]
    public string UserId { get; set; } = null!;

    [Column("role")]
    public string Role { get; set; } = null!;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("OrganizationId")]
    [InverseProperty("Members")]
    public virtual Organization Organization { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("Members")]
    public virtual User User { get; set; } = null!;

    [ForeignKey("MemberId")]
    [InverseProperty("Members")]
    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
