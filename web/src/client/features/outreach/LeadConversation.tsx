import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { draftMessage, replyMessage, thread } from "@/api/messages";
import { Btn, SectionMessage, SkeletonRows } from "@/client/components/optic";
import { formatTime } from "@/client/lib/relative-time";
import { useMessageAction } from "@/client/features/outreach/useMessageAction";

const states: Record<string, string> = {
  waiting: "Waits for your yes",
  queued: "Will be sent soon",
  sending: "Sending",
  sent: "Sent",
  unknown: "May have been sent",
  failed: "Not delivered",
  received: "Received",
};

/** The messages with one lead and the box to answer. Shown inside a lead's details. */
export function LeadConversation({
  projectId,
  leadId,
}: {
  projectId: string;
  leadId: string;
}) {
  const [text, setText] = useState("");
  const query = useQuery({
    queryKey: ["messages", projectId, "thread", leadId],
    queryFn: () => thread({ projectId, leadId }),
    refetchInterval: 30_000,
  });
  const reply = useMessageAction(
    projectId,
    (value: string) => replyMessage({ projectId, leadId, text: value }),
    () => setText(""),
  );
  const draft = useMessageAction(projectId, () =>
    draftMessage({ projectId, leadId }),
  );

  if (query.isError && !query.data)
    return (
      <SectionMessage
        tone="bad"
        title="The messages didn't load"
        actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
      />
    );
  if (!query.data) return <SkeletonRows label="Loading the messages" />;
  const { messages, canReply, why, canDraft } = query.data;

  return (
    <div className="flex flex-col gap-3">
      {messages.length === 0 ? (
        <p>No messages yet.</p>
      ) : (
        <ol className="flex flex-col gap-3">
          {messages.map((m) => (
            <li
              key={m.id}
              className={`rounded-lg border p-3 text-[13px] ${m.direction === "in" ? "mr-6" : "ml-6"}`}
            >
              <p className="font-semibold">
                {m.direction === "in" ? m.leadName : "You"}
                <span className="font-normal opacity-70">
                  {" "}
                  · {states[m.status] ?? m.status} ·{" "}
                  {formatTime(m.at)}
                </span>
              </p>
              {m.subject && <p>{m.subject}</p>}
              <p className="mt-1 whitespace-pre-wrap break-words">{m.body}</p>
              {m.error && <p className="mt-1 opacity-70">{m.error}</p>}
            </li>
          ))}
        </ol>
      )}
      {canDraft && (
        <div>
          <Btn
            pending={draft.isPending}
            onClick={() => draft.mutate(undefined)}
          >
            Write a first message
          </Btn>
        </div>
      )}
      {canReply ? (
        <form
          className="flex flex-col gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            if (text.trim()) reply.mutate(text);
          }}
        >
          <textarea
            className="o-input min-h-24 w-full py-2"
            aria-label="Your answer"
            maxLength={4000}
            value={text}
            onChange={(event) => setText(event.target.value)}
          />
          <div>
            <Btn
              type="submit"
              variant="primary"
              pending={reply.isPending}
              disabled={!text.trim()}
            >
              Send answer
            </Btn>
          </div>
        </form>
      ) : (
        messages.length > 0 && why && <p className="opacity-70">{why}</p>
      )}
    </div>
  );
}
