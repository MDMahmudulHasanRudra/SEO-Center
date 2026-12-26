import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { toast } from "sonner";
import {
  approveAllChanges,
  approveChange,
  checkPasted,
  getChange,
  listChanges,
  rejectChange,
  undoChange,
  type Change,
  type ChangeList,
} from "@/api/changes";
import {
  Btn,
  ConfirmAction,
  CopyButton,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

const day = (iso: string) =>
  new Date(iso).toLocaleDateString(undefined, {
    day: "numeric",
    month: "short",
    year: "numeric",
  });

const open = (change: Change) =>
  change.status === "waiting" || change.status === "byhand";

export function ChangesPage({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  const query = useQuery({
    queryKey: ["changes", projectId],
    queryFn: () => listChanges({ projectId }),
    refetchInterval: 60_000,
  });
  const data = query.data;
  const refresh = () =>
    client.invalidateQueries({ queryKey: ["changes", projectId] });
  const all = useMutation({
    mutationFn: () => approveAllChanges({ projectId }),
    onSuccess: async (done) => {
      (done.ok ? toast.success : toast.error)(done.message);
      await refresh();
    },
    onError: () => toast.error("That didn't work. Try again."),
  });
  const waiting = data?.changes.filter(open) ?? [];
  const rest = data?.changes.filter((change) => !open(change)) ?? [];
  const approvable = waiting.filter(
    (change) => change.status === "waiting" && change.recipe !== "article",
  ).length;

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Growth}
          description="What was changed on your website, why, and whether it helped."
        />
      }
    >
      {query.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="The changes didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading website changes" />
        </Panel>
      ) : (
        <>
          <Notes projectId={projectId} data={data} />
          {waiting.length > 0 ? (
            <Panel labelledBy="waiting-title">
              <PanelHead
                id="waiting-title"
                title={`Waiting for you (${waiting.length})`}
                actions={
                  approvable > 1 ? (
                    <Btn
                      variant="primary"
                      size="sm"
                      pending={all.isPending}
                      onClick={() => all.mutate()}
                    >
                      Approve all {approvable}
                    </Btn>
                  ) : undefined
                }
              />
              <Items
                projectId={projectId}
                changes={waiting}
                refresh={refresh}
              />
            </Panel>
          ) : null}
          {rest.length > 0 ? (
            <Panel labelledBy="done-title">
              <PanelHead id="done-title" title="Earlier changes" />
              <Items projectId={projectId} changes={rest} refresh={refresh} />
            </Panel>
          ) : null}
          {data.changes.length === 0 ? (
            <Panel>
              <SectionMessage size="page" title="No changes yet">
                {data.on
                  ? "Once a day your website is looked over. What can be improved shows up here."
                  : "Switch on website improvements on the Autopilot page. They then show up here."}
              </SectionMessage>
            </Panel>
          ) : null}
        </>
      )}
    </PageFrame>
  );
}

function Notes({ projectId, data }: { projectId: string; data: ChangeList }) {
  if (!data.site)
    return (
      <Panel>
        <SectionMessage
          tone="warn"
          title="Your website is not connected"
          actions={
            <Link
              to="/p/$projectId/growth/website"
              params={{ projectId }}
              className="o-btn o-btn-primary"
            >
              Connect it
            </Link>
          }
        >
          Until then, nothing can be improved on it.
        </SectionMessage>
      </Panel>
    );
  if (data.paused || !data.on)
    return (
      <Panel>
        <SectionMessage
          title={
            data.paused
              ? "The autopilot is paused"
              : "Website improvements are switched off"
          }
          actions={
            <Link
              to="/p/$projectId/autopilot"
              params={{ projectId }}
              className="o-btn o-btn-secondary"
            >
              Open Autopilot
            </Link>
          }
        >
          No new changes are made. You can still undo earlier ones.
        </SectionMessage>
      </Panel>
    );
  return null;
}

function Items(props: {
  projectId: string;
  changes: Change[];
  refresh: () => Promise<void>;
}) {
  return (
    <ul>
      {props.changes.map((change) => (
        <Item
          key={change.id}
          projectId={props.projectId}
          change={change}
          refresh={props.refresh}
        />
      ))}
    </ul>
  );
}

function state(change: Change) {
  switch (change.status) {
    case "waiting":
      return "Waiting for your OK";
    case "byhand":
      return "For you to paste";
    case "applied":
      return change.appliedAt
        ? `On your website since ${day(change.appliedAt)}`
        : "On your website";
    case "undone":
      return "Put back as it was";
    case "rejected":
      return "Rejected";
    case "failed":
      return "Could not be made";
    default:
      return "Being made";
  }
}

/** What happened to a change that is on the website. */
function outcome(change: Change) {
  if (change.result) return change.result;
  if (change.status !== "applied" || !change.appliedAt) return null;
  const days = Math.floor((Date.now() - Date.parse(change.appliedAt)) / 86_400_000);
  return `Too early to say (${days} ${days === 1 ? "day" : "days"}). This needs Google Search Console and about five weeks.`;
}

function Item({
  projectId,
  change,
  refresh,
}: {
  projectId: string;
  change: Change;
  refresh: () => Promise<void>;
}) {
  const [confirm, setConfirm] = useState(false);
  const [more, setMore] = useState(false);
  const act = useMutation({
    mutationFn: (run: typeof approveChange) =>
      run({ projectId, id: change.id }),
    onSuccess: async (done) => {
      (done.ok ? toast.success : toast.error)(done.message);
      await refresh();
    },
    onError: () => toast.error("That didn't work. Try again."),
  });
  const article = change.recipe === "article";
  const result = outcome(change);
  const hasText = !!change.linkText || article || change.recipe === "refresh";

  return (
    <li
      className="flex flex-col gap-2 px-5 py-4 text-[13px]"
      style={{ borderTop: "1px solid var(--o-slab-edge)" }}
    >
      <div>
        <h3 className="text-[15px] font-medium">{change.title}</h3>
        <p style={{ color: "var(--o-ink-3)" }}>
          {state(change)}
          {change.url ? (
            <>
              {" · "}
              <a
                className="underline break-all"
                href={change.url}
                target="_blank"
                rel="noreferrer"
              >
                Open the page
              </a>
            </>
          ) : null}
        </p>
      </div>
      <p>{change.reason}</p>
      <Before label="Title" from={change.oldTitle} to={change.newTitle} />
      <Before
        label="Description"
        from={change.oldDescription}
        to={change.newDescription}
      />
      {change.linkText ? (
        <p className="break-all">
          The words “{change.linkText}” become a link to {change.linkTo}
        </p>
      ) : null}
      {change.status === "byhand" ? <Paste change={change} /> : null}
      {result ? <p className="font-medium">{result}</p> : null}
      {change.message ? (
        <p style={{ color: "var(--o-ink-2)" }}>{change.message}</p>
      ) : null}
      {more ? <Whole projectId={projectId} id={change.id} /> : null}
      <div className="flex flex-wrap items-center gap-2">
        {article && change.status === "waiting" ? (
          <Link
            to="/p/$projectId/growth/articles"
            params={{ projectId }}
            className="o-btn o-btn-secondary"
          >
            Read it on the Articles page
          </Link>
        ) : null}
        {change.status === "waiting" && !article ? (
          <Btn
            size="sm"
            pending={act.isPending}
            onClick={() => act.mutate(approveChange)}
          >
            Approve
          </Btn>
        ) : null}
        {change.status === "byhand" ? (
          <Btn
            size="sm"
            pending={act.isPending}
            onClick={() => act.mutate(checkPasted)}
          >
            I pasted it, check
          </Btn>
        ) : null}
        {open(change) && !article ? (
          <Btn
            size="sm"
            variant="quiet"
            disabled={act.isPending}
            onClick={() => act.mutate(rejectChange)}
          >
            Reject
          </Btn>
        ) : null}
        {change.status === "applied" ? (
          <Btn
            size="sm"
            pending={act.isPending}
            onClick={() => setConfirm(true)}
          >
            Undo
          </Btn>
        ) : null}
        {hasText ? (
          <Btn
            size="sm"
            variant="quiet"
            aria-expanded={more}
            onClick={() => setMore(!more)}
          >
            {more ? "Hide the text" : "Show the text"}
          </Btn>
        ) : null}
      </div>
      {confirm ? (
        <ConfirmAction
          title="Put the page back as it was?"
          confirmLabel="Undo the change"
          onClose={() => setConfirm(false)}
          onConfirm={() => {
            setConfirm(false);
            act.mutate(undoChange);
          }}
        >
          If somebody edited the page since, it is left alone and you are told.
        </ConfirmAction>
      ) : null}
    </li>
  );
}

function Before({
  label,
  from,
  to,
}: {
  label: string;
  from: string | null;
  to: string | null;
}) {
  if (!to) return null;
  return (
    <dl className="grid gap-x-3 gap-y-1 sm:grid-cols-[7rem_1fr]">
      <dt style={{ color: "var(--o-ink-3)" }}>{label} before</dt>
      <dd className="break-words">{from || "(none)"}</dd>
      <dt style={{ color: "var(--o-ink-3)" }}>{label} after</dt>
      <dd className="break-words font-medium">{to}</dd>
    </dl>
  );
}

function Paste({ change }: { change: Change }) {
  const texts = [
    ["title", change.newTitle],
    ["description", change.newDescription],
    ["code for search engines", change.jsonLd],
    ["page text", change.html],
  ].filter((pair): pair is [string, string] => !!pair[1]);
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span>Put this on the page yourself:</span>
      {texts.map(([name, value]) => (
        <CopyButton
          key={name}
          label={`Copy ${name}`}
          value={
            name === "code for search engines"
              ? `<script type="application/ld+json">${value}</script>`
              : value
          }
        />
      ))}
    </div>
  );
}

/** The page's text before and after, as written: never rendered as a page. */
function Whole({ projectId, id }: { projectId: string; id: string }) {
  const query = useQuery({
    queryKey: ["changes", projectId, id],
    queryFn: () => getChange({ projectId, id }),
  });
  if (query.isError) return <p>The text couldn't be loaded.</p>;
  if (!query.data) return <SkeletonRows label="Loading the text" />;
  return (
    <div className="grid gap-3 md:grid-cols-2">
      {[
        ["Before", query.data.oldHtml],
        ["After", query.data.html],
      ].map(([label, text]) =>
        text ? (
          <div key={label}>
            <p style={{ color: "var(--o-ink-3)" }}>{label}</p>
            <pre
              tabIndex={0}
              className="max-h-64 overflow-auto whitespace-pre-wrap break-words text-[12px]"
            >
              {text}
            </pre>
          </div>
        ) : null,
      )}
    </div>
  );
}
