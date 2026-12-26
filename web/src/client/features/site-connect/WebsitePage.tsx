import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  checkSite,
  connectGitHub,
  connectWordPress,
  disconnectSite,
  getSite,
  startWordPress,
  pasteByHand,
  type SiteAnswer,
  type SiteStatus,
} from "@/api/site";
import {
  Btn,
  ConfirmAction,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  SkeletonRows,
} from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

const PLUGINS = {
  yoast: "Yoast SEO",
  rankmath: "Rank Math",
  aioseo: "All in One SEO",
};

const WAYS = [
  { value: "wordpress", label: "WordPress" },
  { value: "github", label: "GitHub" },
  { value: "paste", label: "Any other site" },
] as const;
type Way = (typeof WAYS)[number]["value"];

export function WebsitePage({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  const query = useQuery({
    queryKey: ["site", projectId],
    queryFn: () => getSite({ projectId }),
    // The approve page opens in this tab or another: look again on the way back.
    refetchOnWindowFocus: true,
  });
  const refresh = () =>
    client.invalidateQueries({ queryKey: ["site", projectId] });

  useEffect(() => {
    const url = new URL(window.location.href);
    const result = url.searchParams.get("result");
    if (!result) return;
    if (result === "connected") toast.success("Your website is connected.");
    else if (result === "rejected")
      toast.info("Nothing was connected: you did not approve it.");
    else toast.error("That didn't work. The reason is below.");
    url.searchParams.delete("result");
    window.history.replaceState(window.history.state, "", url);
  }, []);

  const data = query.data;
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Growth}
          description="How SEO Center reaches your website to improve it."
        />
      }
    >
      {query.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="This page didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading your website connection" />
        </Panel>
      ) : (
        <>
          {data.kind && (
            <Connected projectId={projectId} site={data} onChange={refresh} />
          )}
          {(!data.kind || !data.ok || data.kind === "paste") && (
            <Connect projectId={projectId} site={data} onChange={refresh} />
          )}
        </>
      )}
    </PageFrame>
  );
}

/** Every button here answers with a sentence: show it, and read the state again. */
function useAct(run: () => Promise<SiteAnswer>, onChange: () => unknown) {
  return useMutation({
    mutationFn: run,
    onSuccess: async (answer) => {
      if (answer.ok) toast.success(answer.message);
      else toast.error(answer.message);
      await onChange();
    },
    onError: () => toast.error("That didn't work. Try again."),
  });
}

function Connected({
  projectId,
  site,
  onChange,
}: {
  projectId: string;
  site: SiteStatus;
  onChange: () => unknown;
}) {
  const [asking, setAsking] = useState(false);
  const check = useAct(() => checkSite({ projectId }), onChange);
  const remove = useAct(() => disconnectSite({ projectId }), onChange);
  const how =
    site.kind === "wordpress"
      ? `WordPress, signed in as ${site.username}${site.plugin ? `, with ${PLUGINS[site.plugin]}` : ""}.`
      : site.kind === "github"
        ? `GitHub, ${site.repository}. Changes arrive as pull requests for you to merge.`
        : "By hand: each change comes as text for you to paste, and we check that it is live.";
  return (
    <Panel labelledBy="site-connected">
      <PanelHead
        id="site-connected"
        title={site.ok ? "Connected" : "Needs your attention"}
        actions={
          <span className="flex flex-wrap gap-2">
            {site.kind !== "paste" && (
              <Btn
                size="sm"
                pending={check.isPending}
                onClick={() => check.mutate()}
              >
                Check again
              </Btn>
            )}
            <Btn size="sm" onClick={() => setAsking(true)}>
              Disconnect
            </Btn>
          </span>
        }
      />
      <div className="grid gap-2 px-5 pb-5">
        <p className="break-words">{site.url}</p>
        <p className="text-[var(--o-ink-2)]">{how}</p>
        {site.message && <p role="alert">{site.message}</p>}
      </div>
      {asking && (
        <ConfirmAction
          title="Disconnect the website?"
          confirmLabel="Disconnect"
          pending={remove.isPending}
          onClose={() => setAsking(false)}
          onConfirm={() =>
            remove.mutate(undefined, { onSettled: () => setAsking(false) })
          }
        >
          Changes already made stay on your website, but can't be undone from
          here until you connect again.
        </ConfirmAction>
      )}
    </Panel>
  );
}

function Input({
  label,
  hint,
  ...props
}: {
  label: string;
  hint?: string;
  value: string;
  onChange: (e: { target: { value: string } }) => void;
  type?: string;
  required?: boolean;
  autoComplete?: string;
}) {
  return (
    <label className="grid gap-1">
      <span>{label}</span>
      <input className="o-input w-full" {...props} />
      {hint && <span className="text-[var(--o-ink-3)]">{hint}</span>}
    </label>
  );
}

function Connect({
  projectId,
  site,
  onChange,
}: {
  projectId: string;
  site: SiteStatus;
  onChange: () => unknown;
}) {
  const [way, setWay] = useState<Way>("wordpress");
  return (
    <Panel labelledBy="site-connect">
      <PanelHead id="site-connect" title="Connect your website" />
      <div className="grid max-w-xl gap-4 px-5 pb-5">
        {!site.message && !site.kind && (
          <p className="text-[var(--o-ink-2)]">
            What is your website made with? If you don't know, try WordPress: we
            will tell you if it is something else.
          </p>
        )}
        {!site.kind && site.message && <p role="alert">{site.message}</p>}
        <Seg
          label="Kind of website"
          options={[...WAYS]}
          value={way}
          onChange={(value: Way) => setWay(value)}
        />
        {way === "wordpress" ? (
          <WordPress projectId={projectId} site={site} onChange={onChange} />
        ) : way === "github" ? (
          <GitHub projectId={projectId} onChange={onChange} />
        ) : (
          <ByHand projectId={projectId} site={site} onChange={onChange} />
        )}
      </div>
    </Panel>
  );
}

function WordPress({
  projectId,
  site,
  onChange,
}: {
  projectId: string;
  site: SiteStatus;
  onChange: () => unknown;
}) {
  const [url, setUrl] = useState(site.domain ?? "");
  const [manual, setManual] = useState(false);
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [approve, setApprove] = useState<SiteAnswer | null>(null);
  const start = useMutation({
    mutationFn: () => startWordPress({ projectId, url }),
    onSuccess: (answer) => {
      setApprove(answer);
      if (!answer.ok) toast.error(answer.message);
    },
    onError: () => toast.error("That didn't work. Try again."),
  });
  const save = useAct(
    () => connectWordPress({ projectId, url, username, password }),
    onChange,
  );
  const submit = (e: FormEvent) => {
    e.preventDefault();
    if (manual) save.mutate();
    else start.mutate();
  };
  return (
    <form onSubmit={submit} className="grid gap-3">
      <Input
        label="Your website's address"
        value={url}
        onChange={(e) => {
          setUrl(e.target.value);
          setApprove(null);
        }}
        required
      />
      {manual ? (
        <>
          <p className="text-[var(--o-ink-2)]">
            In WordPress, open Users, then Profile. Under "Application
            Passwords", type the name SEO Center and press Add. Copy the password
            here. This is not your sign-in password.
          </p>
          <Input
            label="WordPress username"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            autoComplete="off"
            required
          />
          <Input
            label="Application password"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="new-password"
            required
          />
          <Btn type="submit" variant="primary" pending={save.isPending}>
            Connect
          </Btn>
        </>
      ) : (
        <>
          <p className="text-[var(--o-ink-2)]">
            You sign in to WordPress and press one button. Nothing to type here.
          </p>
          <Btn type="submit" variant="primary" pending={start.isPending}>
            Continue
          </Btn>
          {approve && (
            <div role="status" className="grid gap-2">
              <p>{approve.message}</p>
              {approve.approveUrl && (
                <a
                  className="underline"
                  href={approve.approveUrl}
                  rel="noreferrer"
                >
                  Open WordPress to approve
                </a>
              )}
            </div>
          )}
        </>
      )}
      <button
        type="button"
        className="justify-self-start underline"
        onClick={() => setManual(!manual)}
      >
        {manual
          ? "Use the one-button way instead"
          : "I have an application password"}
      </button>
    </form>
  );
}

function GitHub({
  projectId,
  onChange,
}: {
  projectId: string;
  onChange: () => unknown;
}) {
  const [repository, setRepository] = useState("");
  const [token, setToken] = useState("");
  const [folder, setFolder] = useState("");
  const save = useAct(
    () => connectGitHub({ projectId, repository, token, folder }),
    onChange,
  );
  return (
    <form
      className="grid gap-3"
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate();
      }}
    >
      <p className="text-[var(--o-ink-2)]">
        For websites built from a GitHub repository.{" "}
        <a
          className="underline"
          target="_blank"
          rel="noreferrer"
          href="https://github.com/settings/personal-access-tokens/new?name=SEO+Center&contents=write&pull_requests=write&expires_in=366"
        >
          Make a key
        </a>{" "}
        for this one repository, with write access to Contents and Pull requests.
      </p>
      <Input
        label="Repository (owner/name)"
        value={repository}
        onChange={(e) => setRepository(e.target.value)}
        required
      />
      <Input
        label="GitHub key"
        type="password"
        value={token}
        onChange={(e) => setToken(e.target.value)}
        autoComplete="new-password"
        required
      />
      <Input
        label="Folder for new articles (optional)"
        hint="For example content/blog"
        value={folder}
        onChange={(e) => setFolder(e.target.value)}
      />
      <Btn type="submit" variant="primary" pending={save.isPending}>
        Connect
      </Btn>
    </form>
  );
}

function ByHand({
  projectId,
  site,
  onChange,
}: {
  projectId: string;
  site: SiteStatus;
  onChange: () => unknown;
}) {
  const save = useAct(() => pasteByHand({ projectId }), onChange);
  return (
    <div className="grid gap-3">
      <p className="text-[var(--o-ink-2)]">
        Wix, Shopify, Squarespace and everything else: we write the exact text
        and say where to paste it, then check that it is live.
      </p>
      {site.kind === "paste" ? (
        <p role="status">This is what you use now.</p>
      ) : (
        <Btn
          variant="primary"
          pending={save.isPending}
          onClick={() => save.mutate()}
        >
          Use copy and paste
        </Btn>
      )}
    </div>
  );
}
