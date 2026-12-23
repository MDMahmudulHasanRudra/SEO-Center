using System.ComponentModel.DataAnnotations;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The free website profile: one call per card, so a slow source holds up only its own.</summary>
public class DomainProfile(DomainFacts facts)
{
    public record SiteInput([Required, MaxLength(300)] string Site);
    public record SitesInput([Required, MinLength(1), MaxLength(4)] string[] Sites);

    static string Host(string site) => Targets.Parse(site).Host;

    [Rpc("domainProfile/start", Scope.Project)]
    public object Start(Ctx ctx)
    {
        try { return new { Site = (string?)Host(ctx.Project.Domain ?? "") }; }
        catch (AppError) { return new { Site = (string?)null }; }
    }

    /// <summary>What a typed address is looked up as, or why it can't be.</summary>
    [Rpc("domainProfile/check", Scope.Project)]
    public object Check(SiteInput input)
    {
        try { return new { Site = (string?)Host(input.Site), Message = (string?)null }; }
        catch (AppError e) { return new { Site = (string?)null, Message = (string?)e.Message }; }
    }

    [Rpc("domainProfile/registration", Scope.Project)]
    public Task<Card<DomainRecord>> Registration(SiteInput input) => facts.Registration(Host(input.Site));
    [Rpc("domainProfile/dns", Scope.Project)]
    public Task<Card<DnsFacts>> Dns(SiteInput input) => facts.Dns(Host(input.Site));
    [Rpc("domainProfile/popularity", Scope.Project)]
    public Task<Card<Popularity>> Popularity(SiteInput input) => facts.Popular(Host(input.Site));
    [Rpc("domainProfile/firstSeen", Scope.Project)]
    public Task<Card<Archive>> FirstSeen(SiteInput input) => facts.FirstSeen(Host(input.Site));
    [Rpc("domainProfile/subdomains", Scope.Project)]
    public Task<Card<Subdomains>> Subdomains(SiteInput input) => facts.Subdomains(Host(input.Site));
    [Rpc("domainProfile/technology", Scope.Project)]
    public Task<Card<Technology>> Technology(SiteInput input) => facts.Technology(Host(input.Site));
    [Rpc("domainProfile/pageRank", Scope.Project)]
    public Task<Card<List<PageRank>>> PageRank(SitesInput input) => facts.PageRanks(input.Sites.Select(Host).Distinct().ToList());
}
