import { createContext, useContext, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CheckCircleIcon, WarningIcon, XIcon } from "@phosphor-icons/react";
import {
  quickConnect,
  saveIntegration,
  type Integration,
} from "@/api/integrations";
import { Btn, Notice, Panel, Spinner } from "@/client/components/optic";
import { SafeExternalLink } from "@/client/components/SafeExternalLink";
import { Input } from "@/client/components/ui/input";
import { ConnectDialog } from "@/client/features/connect/ConnectDialog";
import {
  cleanValue,
  integrationsQuery,
  refreshAfterChange,
} from "@/client/features/connect/connect";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { dismiss, useCards, type Card, type Result } from "./store";

/** The project the chat is about, for links inside its cards. */
export const ChatProject = createContext("");

/** Pages that connect one website, not the whole team. */
const PAGES: Record<string, { name: string; text: string; path: string; steps: string }> = {
  website: {
    name: "Your website",
    text: "Lets the app fix titles and publish articles on your website.",
    path: "/growth/website",
    steps: "Open the Website page, type your website's address and follow the one button shown.",
  },
  "search-console": {
    name: "Google Search Console",
    text: "Shows what people searched on Google to find you.",
    path: "/integrations#this-website",
    steps: "Open the page below, go to “This website” and press Connect on Google Search Console.",
  },
};

export function ConnectList({ ids, left }: { ids: string[]; left?: boolean }) {
  const query = useQuery(integrationsQuery);
  const shown = ids.filter(
    (id) => !left || query.data?.items.find((item) => item.id === id)?.status !== "on",
  );
  if (!query.data)
    return query.isError ? (
      <Notice tone="bad" icon={WarningIcon} title="Couldn't load the connections.">
        <Btn onClick={() => void query.refetch()}>Try again</Btn>
      </Notice>
    ) : (
      <Spinner />
    );
  if (!shown.length) return <p>Everything here is connected.</p>;
  return (
    <div className="space-y-2">
      {shown.map((id) =>
        id === "any" ? (
          <AnyKey key={id} />
        ) : PAGES[id] ? (
          <PageCard key={id} page={PAGES[id]} />
        ) : (
          <ServiceCard key={id} item={query.data.items.find((item) => item.id === id)} />
        ),
      )}
    </div>
  );
}

function PageCard({ page }: { page: (typeof PAGES)[string] }) {
  const projectId = useContext(ChatProject);
  return (
    <Panel className="space-y-2 p-3">
      <h3 className="font-semibold">{page.name}</h3>
      <p className="text-muted-foreground">{page.text}</p>
      <p>{page.steps}</p>
      <a className="underline underline-offset-4" href={`/p/${projectId}${page.path}`}>
        Show me where
      </a>
    </Panel>
  );
}

function ServiceCard({ item }: { item?: Integration }) {
  const projectId = useContext(ChatProject);
  const [where, setWhere] = useState(false);
  const [dialog, setDialog] = useState(false);
  if (!item)
    return (
      <a className="underline underline-offset-4" href={`/p/${projectId}/integrations`}>
        Open the Integrations page
      </a>
    );
  const required = item.fields.filter((f) => f.required && f.default === null);
  // Which AI or search service a key belongs to is read from the key itself.
  const quick = item.id === "ai" || item.id === "web-search";
  const single = !quick && required.length === 1 && required[0].kind === "secret" ? required[0] : null;
  return (
    <Panel className="space-y-2 p-3">
      <h3 className="font-semibold">{item.name}</h3>
      {item.status === "on" ? (
        <p>
          <CheckCircleIcon aria-hidden className="inline" /> Connected. Now works:{" "}
          {item.unlocks.join("; ")}.
        </p>
      ) : (
        <>
          <p className="text-muted-foreground">
            {item.status === "problem" ? item.message : item.summary} {item.costNote}
          </p>
          {!item.canManage ? (
            <p>
              {item.shared
                ? "The team that runs this server has to connect this."
                : "Ask an administrator to connect this."}
            </p>
          ) : (
            <>
              {quick || single ? (
                <PasteBox
                  label={`Paste your ${item.name} key here`}
                  send={(text) =>
                    single
                      ? saveIntegration({ id: item.id, values: { [single.key]: cleanValue(text) } })
                      : quickConnect({ text })
                  }
                />
              ) : (
                <Btn variant="primary" onClick={() => setDialog(true)}>
                  Type it in here
                </Btn>
              )}
              <div className="flex flex-wrap gap-2">
                <Btn aria-expanded={where} onClick={() => setWhere(!where)}>
                  Show me where
                </Btn>
              </div>
              {where ? (
                <>
                  <ol className="list-decimal space-y-2 pl-5">
                    {item.steps.map((step) => (
                      <li key={step.text}>
                        {step.text}
                        {step.url ? (
                          <div>
                            <SafeExternalLink url={step.url} label={step.urlLabel ?? "Open"} className="o-ws-ext" />
                          </div>
                        ) : null}
                      </li>
                    ))}
                  </ol>
                  {item.keyPage ? (
                    <SafeExternalLink url={item.keyPage} label="Open the page where the key is made" className="o-ws-ext" />
                  ) : null}
                </>
              ) : null}
            </>
          )}
        </>
      )}
      {dialog ? <ConnectDialog id={item.id} onClose={() => setDialog(false)} /> : null}
    </Panel>
  );
}

function AnyKey() {
  return (
    <Panel className="space-y-2 p-3">
      <h3 className="font-semibold">Paste your key</h3>
      <PasteBox label="Paste your key" send={(text) => quickConnect({ text })} />
    </Panel>
  );
}

function PasteBox({
  label,
  send,
}: {
  label: string;
  send: (text: string, choice?: string) => Promise<Result>;
}) {
  const client = useQueryClient();
  const [text, setText] = useState("");
  const save = useMutation({
    mutationFn: (choice?: string) =>
      choice ? quickConnect({ text, choice }) : send(text),
    onSuccess: (result) => {
      if (!result.item) return;
      setText("");
      void refreshAfterChange(client, result.item);
    },
    meta: { errorToast: false },
  });
  return (
    <div className="space-y-2">
      <form
        className="flex flex-wrap gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          if (text.trim() && !save.isPending) save.mutate(undefined);
        }}
      >
        <Input
          type="password"
          autoComplete="new-password"
          spellCheck={false}
          aria-label={label}
          placeholder={label}
          className="min-w-0 flex-1 basis-40"
          value={text}
          onChange={(event) => {
            setText(event.target.value);
            save.reset();
          }}
        />
        <Btn type="submit" variant="primary" pending={save.isPending} disabled={!text.trim() || save.isPending}>
          {save.isPending ? "Testing…" : "Connect"}
        </Btn>
      </form>
      <div aria-live="polite">
        {save.data ? (
          <Outcome result={save.data} choose={(choice) => save.mutate(choice)} />
        ) : save.error ? (
          <Notice tone="bad" icon={WarningIcon} title={getStandardErrorMessage(save.error)} />
        ) : null}
      </div>
    </div>
  );
}

function Outcome({ result, choose }: { result: Result; choose?: (choice: string) => void }) {
  if (result.choices)
    return (
      <div className="space-y-2">
        <p className="font-medium">Which service is this for? It is only sent to the one you pick.</p>
        <div className="flex flex-wrap gap-2">
          {result.choices.map((choice) => (
            <Btn key={choice.id} onClick={() => choose?.(choice.id)}>
              {choice.label}
              {choice.replaces ? " (replace the current one)" : ""}
            </Btn>
          ))}
        </div>
      </div>
    );
  return (
    <Notice
      tone={result.ok ? "info" : "bad"}
      icon={result.ok ? CheckCircleIcon : WarningIcon}
      title={result.item ? `${result.item.name}: ${result.message}` : result.message}
    >
      {result.fix}
      {result.ok && result.item ? `Now works: ${result.item.unlocks.join("; ")}.` : null}
    </Notice>
  );
}

function SecretCard({ card }: { card: Card }) {
  return (
    <Panel className="space-y-2 p-3">
      <div className="flex items-start justify-between gap-2">
        <p className="min-w-0 break-all font-mono">{card.mask}</p>
        <Btn variant="quiet" size="sm" className="o-icon-btn" aria-label="Close this card" onClick={() => dismiss(card.id)}>
          <XIcon />
        </Btn>
      </div>
      {card.result ? (
        <>
          <Outcome result={card.result} choose={card.choose} />
          {card.result.cards ? <ConnectList ids={card.result.cards} /> : null}
        </>
      ) : (
        <p>Hidden from the chat. Connecting…</p>
      )}
    </Panel>
  );
}

/** Cards for what was just pasted, above the message box. */
export function SecretCards() {
  const cards = useCards(useContext(ChatProject));
  if (!cards.length) return null;
  return (
    <div aria-live="polite" className="o-scroll mb-2 max-h-[40dvh] space-y-2 overflow-y-auto">
      {cards.map((card) => (
        <SecretCard key={card.id} card={card} />
      ))}
    </div>
  );
}
