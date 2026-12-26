using Seo.Api.Core;

namespace Seo.Api.Autopilot;

// Owned by the package "finder".
[Service(As = typeof(ILeadReader))]
public class LeadReader(LeadBook book) : ILeadReader
{
    public Task<Lead?> Refresh(string projectId, string leadId, CancellationToken stop = default) => book.Find(projectId, leadId);
}
