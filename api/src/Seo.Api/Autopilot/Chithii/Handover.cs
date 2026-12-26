using Seo.Api.Core;

namespace Seo.Api.Autopilot;

// Owned by the package "chithii".
[Service(As = typeof(IHandover))]
public class Handover : IHandover
{
    public Task<bool> Connected(string projectId) => Task.FromResult(false);
    public Task Give(Lead lead, string summary, CancellationToken stop = default) => Task.CompletedTask;
    public Task<string?> Link(string projectId, Lead? lead = null) => Task.FromResult<string?>(null);
}

/// <summary>What Chithii tells us: POST /hooks/chithii/{key}.</summary>
public static class ChithiiHooks
{
    public static void Map(WebApplication app) { }
}
