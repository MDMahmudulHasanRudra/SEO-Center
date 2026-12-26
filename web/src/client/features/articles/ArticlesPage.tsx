import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  addIdea,
  findIdeas,
  getArticle,
  listArticles,
  moveIdea,
  publishArticle,
  rejectArticle,
  saveArticle,
  writeArticle,
  type Article,
  type Articles,
} from "@/api/articles";
import {
  Btn,
  GlassDialog,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import { formatDay } from "@/client/lib/relative-time";

const row = "flex flex-wrap items-center gap-2 border-t px-5 py-3";
const text = "min-w-0 flex-1 basis-60 break-words";
const muted = "block text-sm opacity-70";
const failed = () => toast.error("That didn't work. Please try again.");

/** Shows what the server said, then reads the list again. */
function useAct<In>(
  projectId: string,
  run: (input: In) => Promise<{ ok: boolean; message: string } | void>,
  then?: () => void,
) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: run,
    onSuccess: (done) => {
      if (done) (done.ok ? toast.success : toast.error)(done.message);
      if (!done || done.ok) then?.();
    },
    onError: failed,
    onSettled: () =>
      client.invalidateQueries({ queryKey: ["articles", projectId] }),
  });
}

export function ArticlesPage({ projectId }: { projectId: string }) {
  const [open, setOpen] = useState<string | null>(null);
  const query = useQuery({
    queryKey: ["articles", projectId],
    queryFn: () => listArticles({ projectId }),
    refetchInterval: (q) => (q.state.data?.writing.length ? 5000 : false),
  });
  const data = query.data;

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Growth}
          description="Articles written for what people search."
        />
      }
    >
      {data ? (
        <>
          <Notes data={data} />
          <Waiting projectId={projectId} data={data} onOpen={setOpen} />
          <Ideas projectId={projectId} data={data} />
          <Published data={data} />
        </>
      ) : (
        <Panel>
          {query.isError ? (
            <SectionMessage
              tone="bad"
              title="The articles didn't load"
              actions={<Btn onClick={() => query.refetch()}>Try again</Btn>}
            />
          ) : (
            <SkeletonRows label="Loading articles" />
          )}
        </Panel>
      )}
      {open ? (
        <Editor
          projectId={projectId}
          id={open}
          website={data?.website ?? null}
          onClose={() => setOpen(null)}
        />
      ) : null}
    </PageFrame>
  );
}

function Notes({ data }: { data: Articles }) {
  const notes: [string, string][] = [];
  if (!data.aiReady)
    notes.push([
      "Connect an AI helper to write articles",
      "Ideas still collect here. Connect one on the Integrations page.",
    ]);
  if (data.factCount < 2)
    notes.push([
      "Add two true facts about your business",
      "Prices, the area you serve or how many years you have worked. Add them in the autopilot setup; articles use only what you tell us.",
    ]);
  if (!data.website)
    notes.push([
      "Your website isn't connected",
      "Connect it under Website, so articles can be published.",
    ]);
  if (data.perWeek === 0)
    notes.push([
      "Writing by itself is switched off",
      "You can still pick an idea and press Write now.",
    ]);
  return notes.length ? (
    <Panel>
      {notes.map(([title, body]) => (
        <SectionMessage key={title} tone="warn" title={title} compact>
          {body}
        </SectionMessage>
      ))}
    </Panel>
  ) : null;
}

function Waiting({
  projectId,
  data,
  onOpen,
}: {
  projectId: string;
  data: Articles;
  onOpen: (id: string) => void;
}) {
  if (!data.waiting.length && !data.writing.length) return null;
  return (
    <Panel>
      <PanelHead title="Waiting for you" count={data.waiting.length} />
      {data.writing.map((a) => (
        <div key={a.id} className={row} role="status">
          <span className={text}>
            {a.topic}
            <span className={muted}>Being written. This takes a few minutes.</span>
          </span>
        </div>
      ))}
      {data.waiting.map((a) => (
        <div key={a.id} className={row}>
          <span className={text}>
            {a.title}
            <span className={muted}>
              {a.onWebsite === "byhand"
                ? "Ready to paste on your website. See Website changes."
                : a.onWebsite === "waiting"
                  ? "Waiting for your yes in Website changes."
                  : (a.message ??
                    (a.checks.length
                      ? `${a.checks.length} thing${a.checks.length > 1 ? "s" : ""} to check`
                      : "Ready to read"))}
            </span>
          </span>
          {a.onWebsite ? null : (
            <Btn variant="primary" size="sm" onClick={() => onOpen(a.id)}>
              Read
            </Btn>
          )}
        </div>
      ))}
    </Panel>
  );
}

function Ideas({ projectId, data }: { projectId: string; data: Articles }) {
  const [topic, setTopic] = useState("");
  const add = useAct(
    projectId,
    () => addIdea({ projectId, topic }),
    () => setTopic(""),
  );
  const find = useAct(projectId, () => findIdeas({ projectId }));
  const move = useAct(projectId, (i: { id: string; up: boolean }) =>
    moveIdea({ projectId, ...i }),
  );
  const reject = useAct(projectId, (id: string) =>
    rejectArticle({ projectId, id }),
  );
  const write = useAct(projectId, (id: string) =>
    writeArticle({ projectId, id }),
  );

  return (
    <Panel>
      <PanelHead
        title="Ideas"
        count={data.ideas.length}
        actions={
          <Btn size="sm" pending={find.isPending} onClick={() => find.mutate(undefined)}>
            Find ideas
          </Btn>
        }
      />
      <form
        className={row}
        onSubmit={(e) => {
          e.preventDefault();
          if (topic.trim()) add.mutate(undefined);
        }}
      >
        <input
          className="o-input min-w-0 flex-1"
          aria-label="Your own idea"
          placeholder="Your own idea, such as: how to care for a new filling"
          maxLength={120}
          value={topic}
          onChange={(e) => setTopic(e.target.value)}
        />
        <Btn type="submit" size="sm" pending={add.isPending}>
          Add
        </Btn>
      </form>
      {data.ideas.length === 0 ? (
        <SectionMessage title="No ideas yet" compact>
          Press Find ideas, or type your own. The one at the top is written first.
        </SectionMessage>
      ) : null}
      {data.ideas.map((idea, i) => (
        <div key={idea.id} className={row}>
          <span className={text}>
            {idea.topic}
            <span className={muted}>{idea.message ?? idea.why}</span>
          </span>
          <Btn
            size="sm"
            variant="quiet"
            aria-label={`Move up: ${idea.topic}`}
            disabled={i === 0 || move.isPending}
            onClick={() => move.mutate({ id: idea.id, up: true })}
          >
            ↑
          </Btn>
          <Btn
            size="sm"
            variant="quiet"
            aria-label={`Move down: ${idea.topic}`}
            disabled={i === data.ideas.length - 1 || move.isPending}
            onClick={() => move.mutate({ id: idea.id, up: false })}
          >
            ↓
          </Btn>
          <Btn size="sm" variant="quiet" onClick={() => reject.mutate(idea.id)}>
            Remove
          </Btn>
          <Btn size="sm" disabled={write.isPending} onClick={() => write.mutate(idea.id)}>
            Write now
          </Btn>
        </div>
      ))}
    </Panel>
  );
}

function Published({ data }: { data: Articles }) {
  return (
    <Panel>
      <PanelHead title="Published" count={data.published.length} />
      {data.published.length === 0 ? (
        <SectionMessage title="Nothing published yet" compact>
          Published articles show here with how often Google showed them.
        </SectionMessage>
      ) : null}
      {data.published.map((a) => (
        <div key={a.id} className={row}>
          <span className={text}>
            {a.url ? (
              <a className="link" href={a.url} target="_blank" rel="noreferrer">
                {a.title}
              </a>
            ) : (
              a.title
            )}
            <span className={muted}>
              {a.sentAt ? `${formatDay(a.sentAt)} · ` : ""}
              {a.result}
            </span>
          </span>
        </div>
      ))}
    </Panel>
  );
}

function Editor({
  projectId,
  id,
  website,
  onClose,
}: {
  projectId: string;
  id: string;
  website: string | null;
  onClose: () => void;
}) {
  const query = useQuery({
    queryKey: ["article", projectId, id],
    queryFn: () => getArticle({ projectId, id }),
    gcTime: 0,
    refetchOnWindowFocus: false,
  });
  return query.data ? (
    <Form
      projectId={projectId}
      article={query.data}
      website={website}
      onClose={onClose}
    />
  ) : (
    <GlassDialog title="Article" onClose={onClose} size="wide" closeButton>
      {query.isError ? "The article didn't load." : <SkeletonRows label="Loading articles" />}
    </GlassDialog>
  );
}

function Form({
  projectId,
  article,
  website,
  onClose,
}: {
  projectId: string;
  article: Article;
  website: string | null;
  onClose: () => void;
}) {
  const id = article.id;
  const [title, setTitle] = useState(article.title);
  const [description, setDescription] = useState(article.description);
  const [body, setBody] = useState(article.body);
  const [checks, setChecks] = useState(article.checks);
  const [blocked, setBlocked] = useState(article.blocked);
  const dirty =
    title !== article.title ||
    description !== article.description ||
    body !== article.body;

  const keep = async () => {
    const saved = await saveArticle({ projectId, id, title, description, body });
    setChecks(saved.checks);
    setBlocked(saved.blocked);
    return saved;
  };
  const save = useAct(projectId, async () => {
    await keep();
    return { ok: true, message: "Saved." };
  });
  const publish = useAct(
    projectId,
    async (draft: boolean) => {
      // What is on screen is what goes out.
      if (dirty && (await keep()).blocked)
        return { ok: false, message: "Fix the problems listed first." };
      return publishArticle({ projectId, id, draft });
    },
    onClose,
  );
  const remove = useAct(
    projectId,
    () => rejectArticle({ projectId, id }),
    onClose,
  );
  const busy = save.isPending || publish.isPending || remove.isPending;

  return (
    <GlassDialog
      title="Read before it goes out"
      onClose={onClose}
      size="wide"
      closeButton
      busy={busy}
      actions={
        <>
          <Btn variant="quiet" disabled={busy} onClick={() => remove.mutate(undefined)}>
            Reject
          </Btn>
          <Btn disabled={busy} pending={save.isPending} onClick={() => save.mutate(undefined)}>
            Save
          </Btn>
          {website === "wordpress" ? (
            <Btn disabled={busy || blocked} onClick={() => publish.mutate(true)}>
              Save as draft on website
            </Btn>
          ) : null}
          <Btn
            variant="primary"
            disabled={busy || blocked || !website}
            pending={publish.isPending}
            onClick={() => publish.mutate(false)}
          >
            Publish
          </Btn>
        </>
      }
    >
      <div className="flex flex-col gap-3">
        {website ? null : (
          <p>
            Connect your website under Website growth, Connection to publish
            this. You can already read and save it.
          </p>
        )}
        {checks.length ? (
          <div role="alert">
            <strong>
              {blocked ? "Fix these first:" : "Check these before you publish:"}
            </strong>
            <ul className="list-disc pl-5">
              {checks.map((c) => (
                <li key={c}>{c}</li>
              ))}
            </ul>
          </div>
        ) : null}
        <label className="flex flex-col gap-1">
          Title
          <input
            className="o-input"
            maxLength={150}
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
        </label>
        <label className="flex flex-col gap-1">
          Short description for Google
          <input
            className="o-input"
            maxLength={300}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </label>
        <label className="flex flex-col gap-1">
          Text (## starts a heading, - starts a list item)
          <textarea
            className="o-input"
            maxLength={30000}
            value={body}
            onChange={(e) => setBody(e.target.value)}
          />
        </label>
      </div>
    </GlassDialog>
  );
}
