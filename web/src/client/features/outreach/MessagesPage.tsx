import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import {
  approveAll,
  approveMessage,
  editMessage,
  listMessages,
  messageStatus,
  rejectMessage,
  type Waiting,
} from "@/api/messages";
import {
  Btn,
  ConfirmAction,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import { LeadConversation } from "@/client/features/outreach/LeadConversation";
import { formatTime } from "@/client/lib/relative-time";
import { useMessageAction } from "@/client/features/outreach/useMessageAction";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function MessagesPage({ projectId }: { projectId: string }) {
  // A "needs you" line links here with the lead to open.
  const [open, setOpen] = useState(() =>
    new URLSearchParams(window.location.search).get("lead"),
  );
  const [confirm, setConfirm] = useState(false);
  const list = useQuery({
    queryKey: ["messages", projectId, "list"],
    queryFn: () => listMessages({ projectId }),
    refetchInterval: 30_000,
  });
  const status = useQuery({
    queryKey: ["messages", projectId, "status"],
    queryFn: () => messageStatus({ projectId }),
    refetchInterval: 60_000,
  });
  const all = useMessageAction(
    projectId,
    () => approveAll({ projectId }),
    () => setConfirm(false),
  );
  const data = list.data;
  const today = status.data;
  const toggle = (id: string) => setOpen(open === id ? null : id);
  const conversation = (leadId: string) =>
    open === leadId && (
      <div className="pb-3">
        <LeadConversation projectId={projectId} leadId={leadId} />
      </div>
    );

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="What was sent, what came back, and what waits for your yes."
        />
      }
    >
      {list.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="The messages didn't load"
            actions={<Btn onClick={() => void list.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading the messages" />
        </Panel>
      ) : (
        <>
          {today && (
            <Panel>
              <PanelHead
                id="today-title"
                title={`Today: ${today.sent} of ${today.today} sent`}
              />
              <div className="flex flex-col gap-1 px-5 pb-5 text-[13px]">
                {today.blockers.length > 0 ? (
                  <>
                    <p>Nothing is sent to new people until this is done:</p>
                    <ul className="list-disc space-y-1 pl-4">
                      {today.blockers.map((b) => (
                        <li key={b}>{b}</li>
                      ))}
                    </ul>
                    <Link
                      to="/p/$projectId/autopilot/setup"
                      params={{ projectId }}
                      className="o-btn o-btn-secondary o-sm mt-2 self-start"
                    >
                      Open the setup
                    </Link>
                  </>
                ) : (
                  <p>
                    {today.reason} Messages leave one by one, in office hours
                    where the business is.
                  </p>
                )}
                {data.queued > 0 && <p>{data.queued} approved and in line.</p>}
              </div>
            </Panel>
          )}

          <Panel>
            <PanelHead
              id="waiting-title"
              title="Waiting for you"
              count={data.waiting.length}
              actions={
                data.waiting.length > 1 && (
                  <Btn size="sm" onClick={() => setConfirm(true)}>
                    Send all
                  </Btn>
                )
              }
            />
            {data.waiting.length === 0 ? (
              <SectionMessage title="Nothing waits for you">
                New drafts show up here when you asked to read them first.
              </SectionMessage>
            ) : (
              <ul className="flex flex-col gap-4 px-5 pb-5">
                {data.waiting.map((m) => (
                  <Draft
                    key={`${m.id}:${m.body}`}
                    projectId={projectId}
                    m={m}
                  />
                ))}
              </ul>
            )}
          </Panel>

          <Panel>
            <PanelHead
              id="talks-title"
              title="Conversations"
              count={data.conversations.length}
            />
            {data.conversations.length === 0 ? (
              <SectionMessage title="No answers yet">
                When somebody answers, the conversation shows up here.
              </SectionMessage>
            ) : (
              <ul className="divide-y px-5 pb-3 text-[13px]">
                {data.conversations.map((c) => (
                  <li key={c.leadId}>
                    <button
                      type="button"
                      className="w-full py-3 text-left"
                      aria-expanded={open === c.leadId}
                      onClick={() => toggle(c.leadId)}
                    >
                      <b>{c.leadName}</b>
                      {c.needsYou && " · Needs you"} · {formatTime(c.lastAt)}
                      <span className="block truncate opacity-70">
                        {c.fromThem ? "" : "You: "}
                        {c.lastText}
                      </span>
                    </button>
                    {conversation(c.leadId)}
                  </li>
                ))}
              </ul>
            )}
            {open && !data.conversations.some((c) => c.leadId === open) && (
              <div className="px-5 pb-5">
                <LeadConversation projectId={projectId} leadId={open} />
              </div>
            )}
          </Panel>

          <Panel>
            <PanelHead id="sent-title" title="Sent" count={data.sent.length} />
            {data.sent.length === 0 ? (
              <SectionMessage title="Nothing has been sent yet" />
            ) : (
              <ul className="divide-y px-5 pb-3 text-[13px]">
                {data.sent.map((m) => (
                  <li key={m.id}>
                    <details className="py-3">
                      <summary>
                        <b>{m.leadName}</b> · {m.subject} · {formatTime(m.at)}
                        {m.status === "failed" && " · Not delivered"}
                        {m.status === "unknown" && " · May have been sent"}
                      </summary>
                      <p className="mt-2 whitespace-pre-wrap break-words">
                        {m.body}
                      </p>
                    </details>
                  </li>
                ))}
              </ul>
            )}
          </Panel>
        </>
      )}
      {confirm && data && (
        <ConfirmAction
          title={`Send ${data.waiting.length} messages?`}
          confirmLabel="Send them"
          tone="default"
          pending={all.isPending}
          onConfirm={() => all.mutate(undefined)}
          onClose={() => setConfirm(false)}
        >
          They leave one by one, within today's limit. Sent messages cannot be
          taken back.
        </ConfirmAction>
      )}
    </PageFrame>
  );
}

function Draft({ projectId, m }: { projectId: string; m: Waiting }) {
  const [subject, setSubject] = useState(m.subject ?? "");
  const [body, setBody] = useState(m.body);
  const changed = subject !== (m.subject ?? "") || body !== m.body;
  const save = () =>
    editMessage({ projectId, messageId: m.id, subject, body });
  const edit = useMessageAction(projectId, save);
  const send = useMessageAction(projectId, async () => {
    // What is on the screen is what is sent.
    if (changed) {
      const saved = await save();
      if (!saved.ok) return saved;
    }
    return approveMessage({ projectId, messageId: m.id });
  });
  const reject = useMessageAction(projectId, () =>
    rejectMessage({ projectId, messageId: m.id }),
  );
  return (
    <li className="flex flex-col gap-2 rounded-lg border p-3 text-[13px]">
      <p>
        To <b>{m.leadName}</b> · {m.email}
      </p>
      {m.note && <p className="opacity-70">{m.note}</p>}
      <input
        className="o-input w-full"
        aria-label={`Subject for ${m.leadName}`}
        maxLength={150}
        value={subject}
        onChange={(e) => setSubject(e.target.value)}
      />
      <textarea
        className="o-input min-h-40 w-full py-2"
        aria-label={`Message to ${m.leadName}`}
        maxLength={4000}
        value={body}
        onChange={(e) => setBody(e.target.value)}
      />
      {m.footer && (
        <p className="whitespace-pre-wrap break-words opacity-70">{m.footer}</p>
      )}
      <div className="flex flex-wrap gap-2">
        <Btn
          variant="primary"
          size="sm"
          pending={send.isPending}
          disabled={!subject.trim() || !body.trim()}
          onClick={() => send.mutate(undefined)}
        >
          Send
        </Btn>
        <Btn
          size="sm"
          pending={edit.isPending}
          disabled={!changed || !subject.trim() || !body.trim()}
          onClick={() => edit.mutate(undefined)}
        >
          Save changes
        </Btn>
        <Btn
          size="sm"
          pending={reject.isPending}
          onClick={() => reject.mutate(undefined)}
        >
          Don't send
        </Btn>
      </div>
    </li>
  );
}
