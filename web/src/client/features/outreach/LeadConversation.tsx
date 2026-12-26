/** The messages with one lead and the box to answer. Shown inside a lead's details. */
export function LeadConversation({
  leadId,
}: {
  projectId: string;
  leadId: string;
}) {
  return <p data-lead={leadId}>No messages yet.</p>;
}
