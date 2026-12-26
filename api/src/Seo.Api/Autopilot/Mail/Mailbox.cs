using Seo.Api.Core;

namespace Seo.Api.Autopilot;

// Owned by the package "mailbox".
[Service(As = typeof(IMailbox))]
public class Mailbox : IMailbox
{
    public Task<MailboxStatus> Status(CancellationToken stop = default) => Task.FromResult(new MailboxStatus(false, null, false, "No mailbox is connected yet.", false, null));
    public Task<Sent> Send(OutgoingMail mail, CancellationToken stop = default) => Task.FromResult(new Sent("failed", "No mailbox is connected yet."));
    public Task<int> Read(Func<IncomingMail, Task> handle, CancellationToken stop = default) => Task.FromResult(0);
    public Task<bool?> Reachable(string email, CancellationToken stop = default) => Task.FromResult<bool?>(null);
}
