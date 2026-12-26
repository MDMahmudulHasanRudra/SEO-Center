import { useState, type ReactNode } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  addLeadNote,
  blockLead,
  deleteLead,
  getLead,
  moveLead,
  setLeadValue,
  type LeadDetails,
  type LeadStage,
} from "@/api/leads";
import {
  Btn,
  btnClass,
  ConfirmAction,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
} from "@/client/components/ui/sheet";
import { LeadConversation } from "@/client/features/outreach/LeadConversation";
import { date, eventText, STAGES, words } from "./leadText";

type Props = {
  projectId: string;
  leadId: string | null;
  onClose: () => void;
  onChanged: () => void;
};

export function LeadSheet({ projectId, leadId, onClose, onChanged }: Props) {
  const query = useQuery({
    queryKey: ["leads", projectId, "one", leadId],
    queryFn: () => getLead({ projectId, id: leadId! }),
    enabled: !!leadId,
  });
  return (
    <Sheet open={!!leadId} onOpenChange={(open) => !open && onClose()}>
      <SheetContent className="w-full gap-0 overflow-y-auto p-4 data-[side=right]:w-full data-[side=right]:sm:max-w-xl">
        <SheetTitle className="pr-10 break-words">
          {query.data?.lead.name ?? "Lead"}
        </SheetTitle>
        <SheetDescription>
          {query.data
            ? [
                query.data.lead.category && words(query.data.lead.category),
                query.data.lead.city,
                `added ${date(query.data.lead.createdAt)}`,
              ]
                .filter(Boolean)
                .join(" · ")
            : "Details"}
        </SheetDescription>
        {query.isError && !query.data ? (
          <SectionMessage
            tone="bad"
            title="This lead didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        ) : !query.data ? (
          <SkeletonRows label="Loading this lead" />
        ) : (
          <Details
            key={query.data.lead.id}
            projectId={projectId}
            data={query.data}
            onChanged={onChanged}
            onClose={onClose}
          />
        )}
      </SheetContent>
    </Sheet>
  );
}

const Part = ({ title, children }: { title: string; children: ReactNode }) => (
  <section className="border-t py-3">
    <h3 className="o-sub-title pb-2">{title}</h3>
    {children}
  </section>
);

const Outside = ({ href, children }: { href: string; children: ReactNode }) => (
  <a
    className="underline break-all"
    href={/^https?:\/\//i.test(href) ? href : `https://${href}`}
    target="_blank"
    rel="noreferrer noopener"
  >
    {children}
  </a>
);

function Details({
  projectId,
  data,
  onChanged,
  onClose,
}: {
  projectId: string;
  data: LeadDetails;
  onChanged: () => void;
  onClose: () => void;
}) {
  const client = useQueryClient();
  const { lead } = data;
  const one = { projectId, id: lead.id };
  const [note, setNote] = useState("");
  const [value, setValue] = useState(lead.value?.toString() ?? "");
  const [currency, setCurrency] = useState(lead.currency ?? "BDT");
  const [ask, setAsk] = useState<"block" | "delete" | null>(null);
  const [neverAgain, setNeverAgain] = useState(true);
  const done = () => {
    onChanged();
    void client.invalidateQueries({ queryKey: ["leads", projectId] });
  };
  const failed = () => toast.error("That didn't work. Try again.");
  const move = useMutation({
    mutationFn: (stage: LeadStage) => moveLead({ ...one, stage }),
    onSuccess: done,
    onError: failed,
  });
  const addNote = useMutation({
    mutationFn: () => addLeadNote({ ...one, text: note }),
    onSuccess: () => {
      setNote("");
      done();
    },
    onError: failed,
  });
  const save = useMutation({
    mutationFn: () =>
      setLeadValue({
        ...one,
        value: value.trim() === "" ? null : Number(value),
        currency,
      }),
    onSuccess: () => {
      toast.success("Saved.");
      done();
    },
    onError: failed,
  });
  const block = useMutation({
    mutationFn: () => blockLead(one),
    onSuccess: () => {
      setAsk(null);
      toast.success("They won't be contacted again.");
      done();
    },
    onError: failed,
  });
  const remove = useMutation({
    mutationFn: () => deleteLead({ ...one, neverAgain }),
    onSuccess: () => {
      toast.success("Deleted.");
      onClose();
      client.removeQueries({ queryKey: ["leads", projectId, "one", lead.id] });
      onChanged();
    },
    onError: failed,
  });

  return (
    <div className="flex flex-col pt-3">
      {data.blocked && (
        <p className="pb-3 font-medium" role="status">
          They are not to be contacted.
        </p>
      )}
      <div className="flex flex-wrap gap-2 pb-3">
        {data.whatsapp && (
          <a
            className={btnClass("secondary")}
            href={data.whatsapp}
            target="_blank"
            rel="noreferrer noopener"
          >
            Open WhatsApp
          </a>
        )}
        {data.call && (
          <a className={btnClass("secondary")} href={data.call}>
            Call {lead.phone}
          </a>
        )}
      </div>

      <Part title="Stage">
        <div className="flex flex-wrap gap-1.5" role="group" aria-label="Stage">
          {STAGES.map((s) => (
            <Btn
              key={s.value}
              variant={s.value === lead.stage ? "secondary" : "quiet"}
              aria-pressed={s.value === lead.stage}
              disabled={move.isPending}
              onClick={() => s.value !== lead.stage && move.mutate(s.value)}
            >
              {s.value === lead.stage ? "✓ " : ""}
              {s.label}
            </Btn>
          ))}
        </div>
        {lead.lostReason && <p className="pt-2">{lead.lostReason}</p>}
        <form
          className="flex flex-wrap items-end gap-2 pt-3"
          onSubmit={(e) => {
            e.preventDefault();
            save.mutate();
          }}
        >
          <label className="flex flex-col gap-1 text-xs">
            What this could be worth
            <input
              className="o-input w-40"
              type="number"
              min={0}
              step="any"
              value={value}
              onChange={(e) => setValue(e.target.value)}
            />
          </label>
          <label className="flex flex-col gap-1 text-xs">
            Currency
            <input
              className="o-input w-20"
              maxLength={3}
              value={currency}
              onChange={(e) => setCurrency(e.target.value.toUpperCase())}
            />
          </label>
          <Btn type="submit" variant="quiet" pending={save.isPending}>
            Save
          </Btn>
        </form>
      </Part>

      <Part title="How to reach them">
        {lead.contacts.length === 0 &&
        !lead.email &&
        !lead.phone &&
        !lead.website ? (
          <p>No contact found yet.</p>
        ) : null}
        <ul className="flex flex-col gap-1.5">
          {[
            ...lead.contacts,
            // What is on the lead but has no finding of its own.
            ...(
              [
                ["email", lead.email],
                ["phone", lead.phone],
                ["website", lead.website],
              ] as const
            )
              .filter(
                ([kind, v]) => v && !lead.contacts.some((c) => c.kind === kind),
              )
              .map(([kind, v]) => ({
                kind,
                value: v!,
                sourceUrl: "",
                at: lead.createdAt,
              })),
          ].map((c) => (
            <li key={`${c.kind}:${c.value}`} className="break-all">
              <span className="opacity-70">{words(c.kind)}: </span>
              {/^https?:\/\//i.test(c.value) || c.kind === "website" ? (
                <Outside href={c.value}>{c.value}</Outside>
              ) : (
                c.value
              )}
              <span className="block text-xs opacity-70">
                {/^https?:\/\//i.test(c.sourceUrl) ? (
                  <>
                    Found on <Outside href={c.sourceUrl}>{c.sourceUrl}</Outside>
                    , {date(c.at)}
                  </>
                ) : lead.source === "manual" ? (
                  "Typed in by your team"
                ) : lead.source === "import" ? (
                  "From your file"
                ) : (
                  `From ${words(lead.source)}`
                )}
              </span>
            </li>
          ))}
        </ul>
        {lead.address && <p className="pt-2">{lead.address}</p>}
        {lead.licence && (
          <p className="pt-2 text-xs opacity-70">
            Business data licence: {lead.licence}
          </p>
        )}
        {lead.consent && (
          <p className="pt-2">
            They asked to be contacted on {date(lead.consent.at)}: “
            {lead.consent.words}”
          </p>
        )}
      </Part>

      <Part title="What we saw on their website">
        {lead.signals.length === 0 ? (
          <p>
            {lead.checkedAt ? "Nothing to point out." : "Not looked at yet."}
          </p>
        ) : (
          <ul className="flex list-disc flex-col gap-1 pl-5">
            {lead.signals.map((s) => (
              <li key={s.id + s.url}>
                {s.text}{" "}
                {s.url && <Outside href={s.url}>See the page</Outside>}
              </li>
            ))}
          </ul>
        )}
      </Part>

      <Part
        title={lead.score === null ? "Score" : `Score ${lead.score} of 100`}
      >
        {lead.reasons.length === 0 ? (
          <p>Not scored yet.</p>
        ) : (
          <ul className="flex list-disc flex-col gap-1 pl-5">
            {lead.reasons.map((r) => (
              <li key={r}>{r}</li>
            ))}
          </ul>
        )}
      </Part>

      <Part title="Messages">
        <LeadConversation projectId={projectId} leadId={lead.id} />
      </Part>

      <Part title="Notes and history">
        <form
          className="flex flex-col items-start gap-2 pb-3"
          onSubmit={(e) => {
            e.preventDefault();
            if (note.trim()) addNote.mutate();
          }}
        >
          <textarea
            className="o-input w-full"
            aria-label="New note"
            rows={2}
            maxLength={2000}
            value={note}
            onChange={(e) => setNote(e.target.value)}
          />
          <Btn
            type="submit"
            variant="quiet"
            disabled={!note.trim()}
            pending={addNote.isPending}
          >
            Add note
          </Btn>
        </form>
        <ol className="flex flex-col gap-2">
          {data.events.map((e, i) => (
            <li key={i} className="break-words whitespace-pre-line">
              {eventText(e.kind, e.text)}
              <span className="block text-xs opacity-70">
                {date(e.at)}
                {e.by ? ` · ${e.by}` : ""}
              </span>
            </li>
          ))}
        </ol>
      </Part>

      <div className="flex flex-wrap gap-2 border-t pt-3">
        {!data.blocked && (
          <Btn variant="quiet" onClick={() => setAsk("block")}>
            Don't contact again
          </Btn>
        )}
        {data.canRemove && (
          <Btn variant="danger" onClick={() => setAsk("delete")}>
            Delete this lead
          </Btn>
        )}
      </div>

      {ask === "block" && (
        <ConfirmAction
          title={`Never contact ${lead.name} again?`}
          confirmLabel="Don't contact again"
          pending={block.isPending}
          onClose={() => setAsk(null)}
          onConfirm={() => block.mutate()}
        >
          Their email addresses, phone numbers and website are blocked for your
          whole team, and messages not yet sent are cancelled. This can't be
          undone.
        </ConfirmAction>
      )}
      {ask === "delete" && (
        <ConfirmAction
          title={`Delete ${lead.name}?`}
          confirmLabel="Delete"
          pending={remove.isPending}
          onClose={() => setAsk(null)}
          onConfirm={() => remove.mutate()}
          extra={
            <label className="flex items-center gap-2">
              <input
                type="checkbox"
                checked={neverAgain}
                onChange={(e) => setNeverAgain(e.target.checked)}
              />
              Also never contact them again
            </label>
          }
        >
          Everything about this lead is removed for good: contacts, notes and
          messages. An existing block stays.
          {lead.chithiiId ? " The copy in Chithii is not removed." : ""}
        </ConfirmAction>
      )}
    </div>
  );
}
