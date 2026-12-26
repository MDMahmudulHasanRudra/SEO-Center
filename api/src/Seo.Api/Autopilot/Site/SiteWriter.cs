using Seo.Api.Core;

namespace Seo.Api.Autopilot;

// Owned by the package "website".
[Service(As = typeof(ISiteWriter))]
public class SiteWriter : ISiteWriter
{
    public Task<string?> Kind(string projectId) => Task.FromResult<string?>(null);
    public Task<PageSnapshot?> Read(string projectId, string url, CancellationToken stop = default) => Task.FromResult<PageSnapshot?>(null);
    public Task<ChangeResult> Propose(string projectId, ProposedChange change, bool ask, CancellationToken stop = default) => throw new AppError("VALIDATION_ERROR", "Connect the website first.");
    public Task<ChangeResult> Apply(string projectId, string changeId, CancellationToken stop = default) => throw AppError.NotFound();
    public Task<ChangeResult> Undo(string projectId, string changeId, CancellationToken stop = default) => throw AppError.NotFound();
}

/// <summary>Where WordPress sends the owner back after "Approve": GET /connect/wordpress.</summary>
public static class WebsiteReturn
{
    public static void Map(WebApplication app) { }
}
