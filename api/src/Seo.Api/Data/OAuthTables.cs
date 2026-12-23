using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Data.Entities;

namespace Seo.Api.Data
{
    public partial class SeoDb
    {
        public DbSet<OauthClient> OauthClients => Set<OauthClient>();
        public DbSet<OauthGrant> OauthGrants => Set<OauthGrant>();
        public DbSet<OauthCode> OauthCodes => Set<OauthCode>();
        public DbSet<OauthToken> OauthTokens => Set<OauthToken>();

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OauthClient>().ToTable("oauth_clients").HasKey(x => x.Id);
            modelBuilder.Entity<OauthGrant>().ToTable("oauth_grants").HasKey(x => x.Id);
            modelBuilder.Entity<OauthGrant>().HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId);
            modelBuilder.Entity<OauthCode>().ToTable("oauth_codes").HasKey(x => x.Hash);
            modelBuilder.Entity<OauthCode>().HasOne(x => x.Grant).WithMany().HasForeignKey(x => x.GrantId);
            modelBuilder.Entity<OauthToken>().ToTable("oauth_tokens").HasKey(x => x.Hash);
            modelBuilder.Entity<OauthToken>().HasOne(x => x.Grant).WithMany().HasForeignKey(x => x.GrantId);
            foreach (var type in new[] { typeof(OauthClient), typeof(OauthGrant), typeof(OauthCode), typeof(OauthToken) })
                foreach (var p in modelBuilder.Entity(type).Metadata.GetProperties())
                    p.SetColumnName(Regex.Replace(p.Name, "(?<=[a-z])[A-Z]", m => "_" + m.Value).ToLowerInvariant());
        }
    }
}

namespace Seo.Api.Data.Entities
{
    /// <summary>An outside app, such as Claude or ChatGPT, that registered itself.</summary>
    public class OauthClient { public required string Id { get; set; } public string? Name { get; set; } public required string[] RedirectUris { get; set; } public required string AuthMethod { get; set; } public string? SecretHash { get; set; } public DateTime CreatedAt { get; set; } public DateTime ExpiresAt { get; set; } }
    /// <summary>One person letting one app into one organization.</summary>
    public class OauthGrant { public required string Id { get; set; } public required string ClientId { get; set; } public OauthClient Client { get; set; } = null!; public required string UserId { get; set; } public required string OrganizationId { get; set; } public required string RedirectHost { get; set; } public DateTime CreatedAt { get; set; } }
    public class OauthCode { public required string Hash { get; set; } public required string GrantId { get; set; } public OauthGrant Grant { get; set; } = null!; public required string RedirectUri { get; set; } public required string Challenge { get; set; } public DateTime ExpiresAt { get; set; } }
    public class OauthToken { public required string Hash { get; set; } public required string GrantId { get; set; } public OauthGrant Grant { get; set; } = null!; public bool Refresh { get; set; } public DateTime ExpiresAt { get; set; } public DateTime? ReplacedAt { get; set; } }
}
