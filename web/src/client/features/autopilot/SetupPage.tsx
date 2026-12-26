import { useEffect, useRef, useState, type ReactNode } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { toast } from "sonner";
import {
  finderArea,
  finderKinds,
  finderRun,
  finderStatus,
  getAutopilot,
  sampleMessages,
  saveProfile,
  startAutopilot,
  suggestProfile,
  type GoalKind,
  type Overview,
  type Profile,
  type Suggestion,
} from "@/api/autopilot";
import {
  Btn,
  PageFrame,
  PageHead,
  Panel,
  PanelHead,
  SectionMessage,
  SkeletonRows,
} from "@/client/components/optic";
import { AlertsPanel } from "@/client/features/alerts/AlertsPanel";
import {
  ConnectCard,
  useConnection,
} from "@/client/features/connect/ConnectCard";
import { AskChoice, area, input, overviewKey } from "./parts";

const STEPS = [
  "What you sell",
  "Who buys it",
  "Where they are",
  "True facts",
  "Who writes",
  "Connections",
  "Read and start",
];

const GOALS: { value: GoalKind; label: string; ask?: string }[] = [
  { value: "reply", label: "They just answer my email" },
  {
    value: "whatsapp",
    label: "They message me on WhatsApp",
    ask: "WhatsApp number, with country code",
  },
  { value: "chithii", label: "They chat with me on Chithii" },
  { value: "call", label: "They call me", ask: "Phone number" },
  {
    value: "link",
    label: "They open a page (booking, order form)",
    ask: "Address of the page, starting with https://",
  },
];

export function SetupPage({ projectId }: { projectId: string }) {
  const query = useQuery({
    queryKey: overviewKey(projectId),
    queryFn: () => getAutopilot({ projectId }),
  });
  return (
    <PageFrame
      head={
        <PageHead
          title="Set up the autopilot"
          description="A few short steps. Each one is saved, so you can stop and come back."
        />
      }
    >
      {query.isError && !query.data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="The setup didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !query.data ? (
        <Panel>
          <SkeletonRows label="Loading the setup" />
        </Panel>
      ) : !query.data.canManage ? (
        <Panel>
          <SectionMessage title="An administrator sets this up">
            You can watch the autopilot and pause it.
          </SectionMessage>
        </Panel>
      ) : (
        <Steps projectId={projectId} data={query.data} />
      )}
    </PageFrame>
  );
}

/** What the website says goes only where nothing has been written yet. */
function filled(profile: Profile, from: Suggestion): Profile {
  return {
    ...profile,
    business: profile.business || from.business,
    sells: profile.sells || from.sells,
    idealCustomer: profile.idealCustomer || from.idealCustomer,
    offer: profile.offer || from.offer,
    facts: profile.facts.length ? profile.facts : from.facts,
    language: profile.sells ? profile.language : from.language,
    sender: {
      ...profile.sender,
      business: profile.sender.business || from.business,
      postalAddress: profile.sender.postalAddress || from.postalAddress,
      phone: profile.sender.phone || from.phone,
    },
  };
}

function Steps({ projectId, data }: { projectId: string; data: Overview }) {
  const client = useQueryClient();
  const [step, setStep] = useState(0);
  const [profile, setProfile] = useState<Profile>(() =>
    data.profile.sells
      ? data.profile
      : {
          ...data.profile,
          timeZone:
            Intl.DateTimeFormat().resolvedOptions().timeZone ||
            data.profile.timeZone,
        },
  );
  const set = (part: Partial<Profile>) =>
    setProfile((old) => ({ ...old, ...part }));
  const fresh = useRef(!data.profile.sells);
  const suggestion = useQuery({
    queryKey: ["autopilotSuggest", projectId],
    queryFn: () => suggestProfile({ projectId }),
    enabled: fresh.current,
    staleTime: Infinity,
    retry: false,
  });
  const from = suggestion.data?.suggestion;
  useEffect(() => {
    if (from) setProfile((old) => filled(old, from));
  }, [from]);

  const save = useMutation({
    mutationFn: async (next: number) => {
      const result = await saveProfile({ projectId, profile });
      if (!result.ok) throw new Error(result.message);
      return next;
    },
    onSuccess: (next) => {
      setStep(next);
      void client.invalidateQueries({ queryKey: overviewKey(projectId) });
    },
    onError: (error) =>
      toast.error(error.message || "That wasn't saved. Try again."),
  });

  const reading = fresh.current && suggestion.isFetching;
  return (
    <>
      <nav aria-label="Setup steps">
        <ol className="flex flex-wrap gap-1">
          {STEPS.map((name, index) => (
            <li key={name}>
              <Btn
                size="sm"
                variant={index === step ? "primary" : "quiet"}
                aria-current={index === step ? "step" : undefined}
                disabled={save.isPending || reading}
                onClick={() => save.mutate(index)}
              >
                {index + 1}. {name}
              </Btn>
            </li>
          ))}
        </ol>
      </nav>
      {reading ? (
        <Panel>
          <SectionMessage compact title="Reading your website…">
            This fills in most of the answers for you.
          </SectionMessage>
          <SkeletonRows label="Reading your website" />
        </Panel>
      ) : step === 6 ? (
        <Start
          projectId={projectId}
          data={data}
          profile={profile}
          onStep={setStep}
        />
      ) : (
        <Panel>
          <PanelHead title={STEPS[step]} />
          <Sheet
            // The connections step holds dialogs with forms of their own.
            form={step < 5}
            onSubmit={() => save.mutate(step + 1)}
          >
            {step === 0 ? (
              <>
                {suggestion.data ? <p>{suggestion.data.message}</p> : null}
                <Field label="What do you sell?">
                  <textarea
                    className={area}
                    rows={3}
                    maxLength={600}
                    value={profile.sells}
                    onChange={(e) => set({ sells: e.target.value })}
                  />
                </Field>
                <Field
                  label="What can a new person get first?"
                  hint="Something small and easy to say yes to, such as a free visit or a price list."
                >
                  <input
                    className={input}
                    maxLength={200}
                    value={profile.offer}
                    onChange={(e) => set({ offer: e.target.value })}
                  />
                </Field>
                <Btn variant="quiet" onClick={() => save.mutate(6)}>
                  I only want my website improved
                </Btn>
              </>
            ) : step === 1 ? (
              <Buyers
                projectId={projectId}
                profile={profile}
                set={set}
                words={from?.customers ?? []}
              />
            ) : step === 2 ? (
              <Places
                projectId={projectId}
                profile={profile}
                set={set}
                city={from?.city ?? ""}
              />
            ) : step === 3 ? (
              <>
                <Field
                  label="True facts about you, one per line"
                  hint="Messages and articles may use only these numbers and claims. Delete anything that isn't true."
                >
                  <textarea
                    className={area}
                    rows={7}
                    value={profile.facts.join("\n")}
                    onChange={(e) => set({ facts: e.target.value.split("\n") })}
                  />
                </Field>
                <Field label="Anything it must never say or promise?">
                  <textarea
                    className={area}
                    rows={2}
                    maxLength={600}
                    value={profile.never}
                    onChange={(e) => set({ never: e.target.value })}
                  />
                </Field>
              </>
            ) : step === 4 ? (
              <Signer profile={profile} set={set} />
            ) : (
              <Connections projectId={projectId} />
            )}
            <div className="flex gap-2">
              {step > 0 ? (
                <Btn onClick={() => setStep(step - 1)}>Back</Btn>
              ) : null}
              <Btn
                type={step < 5 ? "submit" : "button"}
                variant="primary"
                pending={save.isPending}
                onClick={step < 5 ? undefined : () => save.mutate(step + 1)}
              >
                Save and go on
              </Btn>
            </div>
          </Sheet>
        </Panel>
      )}
    </>
  );
}

function Sheet({
  form,
  onSubmit,
  children,
}: {
  form: boolean;
  onSubmit: () => void;
  children: ReactNode;
}) {
  const className = "space-y-4 px-5 pb-5";
  if (!form) return <div className={className}>{children}</div>;
  return (
    <form
      className={className}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      {children}
    </form>
  );
}

function Field({
  label,
  hint,
  children,
}: {
  label: string;
  hint?: string;
  children: ReactNode;
}) {
  return (
    <label className="block space-y-1">
      <span className="block font-medium">{label}</span>
      {children}
      {hint ? (
        <span className="block text-muted-foreground">{hint}</span>
      ) : null}
    </label>
  );
}

type Part = {
  profile: Profile;
  set: (part: Partial<Profile>) => void;
};

function Buyers({
  projectId,
  profile,
  set,
  words,
}: Part & { projectId: string; words: string[] }) {
  const query = useQuery({
    queryKey: ["finderKinds", projectId],
    queryFn: () => finderKinds({ projectId }),
  });
  const groups = query.data?.groups;
  // Ticks the kinds the website points to, once, and only when nothing is ticked.
  const ticked = useRef(false);
  useEffect(() => {
    if (!groups || ticked.current || profile.kinds.length || !words.length)
      return;
    ticked.current = true;
    const wanted = words.map((w) => w.toLowerCase().replace(/s$/, ""));
    set({
      kinds: groups
        .flatMap((group) => group.kinds)
        .filter((kind) =>
          wanted.some((w) => kind.label.toLowerCase().includes(w)),
        )
        .map((kind) => kind.id),
    });
  }, [groups, words, profile.kinds.length, set]);
  const toggle = (id: string) =>
    set({
      kinds: profile.kinds.includes(id)
        ? profile.kinds.filter((kind) => kind !== id)
        : [...profile.kinds, id],
    });
  return (
    <>
      <Field label="Who usually buys from you?">
        <textarea
          className={area}
          rows={2}
          maxLength={600}
          value={profile.idealCustomer}
          onChange={(e) => set({ idealCustomer: e.target.value })}
        />
      </Field>
      {query.isError ? (
        <SectionMessage
          tone="bad"
          title="The list of businesses didn't load"
          actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
        />
      ) : !groups ? (
        <SkeletonRows label="Loading kinds of business" />
      ) : (
        <>
          <p>
            Tick the kinds of business to look for ({profile.kinds.length}{" "}
            ticked).
          </p>
          {groups.map((group) => (
            <fieldset key={group.label}>
              <legend className="font-medium">{group.label}</legend>
              <div className="flex flex-wrap gap-x-4 gap-y-1">
                {group.kinds.map((kind) => (
                  <label key={kind.id} className="flex items-center gap-1.5">
                    <input
                      type="checkbox"
                      checked={profile.kinds.includes(kind.id)}
                      onChange={() => toggle(kind.id)}
                    />
                    {kind.label}
                  </label>
                ))}
              </div>
            </fieldset>
          ))}
        </>
      )}
    </>
  );
}

function Places({
  projectId,
  profile,
  set,
  city,
}: Part & { projectId: string; city: string }) {
  const [text, setText] = useState(profile.areas.length ? "" : city);
  const search = useMutation({
    mutationFn: () => finderArea({ projectId, query: text.trim() }),
    onError: () => toast.error("The search didn't work. Try again."),
  });
  const find = () => {
    if (text.trim()) search.mutate();
  };
  return (
    <>
      <div className="flex flex-wrap items-end gap-2">
        <div className="min-w-0 flex-1">
          <Field label="City or area">
            <input
              className={input}
              value={text}
              placeholder="Dhanmondi, Dhaka"
              onChange={(e) => setText(e.target.value)}
              onKeyDown={(e) => {
                // Enter searches; it must not move to the next step.
                if (e.key !== "Enter") return;
                e.preventDefault();
                find();
              }}
            />
          </Field>
        </div>
        <Btn pending={search.isPending} onClick={find}>
          Search
        </Btn>
      </div>
      {search.data && !search.data.ok ? (
        <p role="alert">{search.data.message}</p>
      ) : null}
      <ul className="space-y-1">
        {search.data?.areas.map((place) => (
          <li key={place.label}>
            <Btn
              size="sm"
              onClick={() => {
                set({
                  areas: [
                    ...profile.areas.filter((a) => a.label !== place.label),
                    place,
                  ],
                });
                search.reset();
                setText("");
              }}
            >
              Add {place.label}
            </Btn>
          </li>
        ))}
      </ul>
      {profile.areas.length ? (
        <ul className="space-y-1">
          {profile.areas.map((place) => (
            <li key={place.label} className="flex items-center gap-2">
              <span>{place.label}</span>
              <Btn
                size="sm"
                variant="quiet"
                aria-label={`Remove ${place.label}`}
                onClick={() =>
                  set({ areas: profile.areas.filter((a) => a !== place) })
                }
              >
                Remove
              </Btn>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-muted-foreground">No place added yet.</p>
      )}
      <Field label="Language of messages and articles">
        <select
          className={input}
          value={profile.language}
          onChange={(e) => set({ language: e.target.value as "en" | "bn" })}
        >
          <option value="en">English</option>
          <option value="bn">Bangla</option>
        </select>
      </Field>
    </>
  );
}

function Signer({ profile, set }: Part) {
  const sender = (part: Partial<Profile["sender"]>) =>
    set({ sender: { ...profile.sender, ...part } });
  const goal = GOALS.find((entry) => entry.value === profile.goal.kind);
  return (
    <>
      <Field label="Your name, as it signs the messages">
        <input
          className={input}
          maxLength={100}
          autoComplete="name"
          value={profile.sender.name}
          onChange={(e) => sender({ name: e.target.value })}
        />
      </Field>
      <Field label="Business name">
        <input
          className={input}
          maxLength={120}
          value={profile.sender.business}
          onChange={(e) => sender({ business: e.target.value })}
        />
      </Field>
      <Field
        label="Postal address"
        hint="Every first message shows it. Several countries require this by law."
      >
        <textarea
          className={area}
          rows={2}
          maxLength={300}
          value={profile.sender.postalAddress}
          onChange={(e) => sender({ postalAddress: e.target.value })}
        />
      </Field>
      <fieldset className="space-y-1">
        <legend className="font-medium">
          When somebody is interested, how do they go on?
        </legend>
        {GOALS.map((entry) => (
          <label key={entry.value} className="flex items-center gap-2">
            <input
              type="radio"
              name="goal"
              checked={profile.goal.kind === entry.value}
              onChange={() =>
                set({ goal: { kind: entry.value, value: null } })
              }
            />
            {entry.label}
          </label>
        ))}
      </fieldset>
      {goal?.ask ? (
        <Field label={goal.ask}>
          <input
            className={input}
            maxLength={500}
            value={profile.goal.value ?? ""}
            onChange={(e) =>
              set({ goal: { kind: goal.value, value: e.target.value } })
            }
          />
        </Field>
      ) : null}
    </>
  );
}

function Connection({ id, name, why }: { id: string; name: string; why: string }) {
  const { on } = useConnection(id);
  return (
    <li className="py-3">
      {on === false ? (
        <ConnectCard id={id} title={name} compact>
          {why}
        </ConnectCard>
      ) : (
        <>
          <span className="block font-medium">
            {name}
            {on ? " — connected" : ""}
          </span>
          <span className="block text-muted-foreground">{why}</span>
        </>
      )}
    </li>
  );
}

function Connections({ projectId }: { projectId: string }) {
  const link = "o-btn o-btn-secondary shrink-0";
  return (
    <>
      <p>
        Connect what you can now. Anything you skip can be added later; it just
        does less until then.
      </p>
      <ul className="divide-y">
        <Connection
          id="mailbox"
          name="Your mailbox"
          why="Messages go out from your own address. Use one on your own domain."
        />
        <Connection
          id="ai"
          name="AI helper"
          why="Writes better messages and articles."
        />
        <Connection
          id="chithii"
          name="Chithii"
          why="Interested people land in your customer chat."
        />
        <li className="flex items-center justify-between gap-4 py-3">
          <span className="min-w-0">
            <span className="block font-medium">Your website</span>
            <span className="block text-muted-foreground">
              So pages can be improved for you.
            </span>
          </span>
          <Link
            to="/p/$projectId/growth/website"
            params={{ projectId }}
            className={link}
          >
            Connect
            <span className="sr-only"> the website</span>
          </Link>
        </li>
        <li className="flex items-center justify-between gap-4 py-3">
          <span className="min-w-0">
            <span className="block font-medium">Google Search Console</span>
            <span className="block text-muted-foreground">
              Shows what people search before they reach you.
            </span>
          </span>
          <Link
            to="/p/$projectId/search-performance"
            params={{ projectId }}
            className={link}
          >
            Connect
            <span className="sr-only"> Google</span>
          </Link>
        </li>
      </ul>
      <p>Where should it tell you that something waits for you?</p>
      <AlertsPanel projectId={projectId} />
    </>
  );
}

function Start({
  projectId,
  data,
  profile,
  onStep,
}: {
  projectId: string;
  data: Overview;
  profile: Profile;
  onStep: (step: number) => void;
}) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const ready = !!(
    profile.sells &&
    profile.kinds.length &&
    profile.areas.length &&
    profile.sender.name &&
    profile.sender.business &&
    profile.sender.postalAddress
  );
  const running = data.customersOn || data.seoOn;
  const [customers, setCustomers] = useState(
    running ? data.customersOn : ready,
  );
  const [seo, setSeo] = useState(running ? data.seoOn : true);
  const [askCustomers, setAskCustomers] = useState(data.askCustomers);
  const [askSeo, setAskSeo] = useState(data.askSeo);
  const [askArticles, setAskArticles] = useState(data.askArticles);

  const samples = useQuery({
    queryKey: ["autopilotSamples", projectId],
    queryFn: () => sampleMessages({ projectId }),
    enabled: customers && ready,
    staleTime: 0,
    // Writing them takes a small AI a while: not again just for coming back.
    refetchOnWindowFocus: false,
    retry: false,
    // Finding the first businesses takes a few minutes.
    refetchInterval: (q) =>
      q.state.data && q.state.data.samples.length === 0 ? 20_000 : false,
  });
  const none = samples.data?.samples.length === 0;
  const asked = useRef(false);
  useEffect(() => {
    if (!none || asked.current) return;
    asked.current = true;
    finderRun({ projectId }).catch(() =>
      toast.error("The search for businesses couldn't be started."),
    );
  }, [none, projectId]);
  const finder = useQuery({
    queryKey: ["finderStatus", projectId],
    queryFn: () => finderStatus({ projectId }),
    enabled: none,
    refetchInterval: 5_000,
  });

  const start = useMutation({
    mutationFn: () =>
      startAutopilot({
        projectId,
        customers,
        seo,
        askCustomers,
        askSeo,
        askArticles,
        samplesRead: customers && !!samples.data?.samples.length,
      }),
    onSuccess: async (result) => {
      if (!result.ok) {
        toast.error(result.message);
        return;
      }
      toast.success(result.message);
      await client.invalidateQueries({ queryKey: overviewKey(projectId) });
      await navigate({ to: "/p/$projectId/autopilot", params: { projectId } });
    },
    onError: () => toast.error("It couldn't be started. Try again."),
  });
  const unread =
    customers && !data.approvedAt && !samples.data?.samples.length;

  return (
    <>
      <Panel>
        <PanelHead title="What should it do?" />
        <div className="space-y-2 px-5 pb-5">
          <label className="flex items-center gap-2">
            <input
              type="checkbox"
              checked={customers}
              onChange={(e) => setCustomers(e.target.checked)}
            />
            Find customers and write to them
          </label>
          <label className="flex items-center gap-2">
            <input
              type="checkbox"
              checked={seo}
              onChange={(e) => setSeo(e.target.checked)}
            />
            Improve my website on Google
          </label>
        </div>
      </Panel>
      {customers ? (
        <Panel>
          <PanelHead title="Read three real messages" />
          <div className="space-y-3 px-5 pb-5">
            {!ready ? (
              <>
                <p>Some answers for writing to people are still missing.</p>
                <Btn onClick={() => onStep(profile.sells ? 1 : 0)}>
                  Fill them in
                </Btn>
              </>
            ) : samples.isError ? (
              <SectionMessage
                tone="bad"
                title="The samples didn't load"
                actions={
                  <Btn onClick={() => void samples.refetch()}>Try again</Btn>
                }
              />
            ) : !samples.data ? (
              <SkeletonRows label="Writing sample messages" />
            ) : none ? (
              <p role="status">
                {finder.data?.message ??
                  samples.data.message ??
                  "Looking for the first businesses."}{" "}
                This can take a few minutes. The messages appear here by
                themselves.
              </p>
            ) : (
              <>
                <p>Nothing has been sent. This is how it will write:</p>
                {samples.data.samples.map((sample) => (
                  <article key={sample.leadId} className="rounded-md border p-3">
                    <h3 className="font-medium">To {sample.leadName}</h3>
                    <p className="text-muted-foreground">{sample.subject}</p>
                    <p className="mt-2 break-words whitespace-pre-wrap">
                      {sample.body}
                    </p>
                  </article>
                ))}
              </>
            )}
          </div>
        </Panel>
      ) : null}
      <Panel>
        <PanelHead title="How much may it do alone?" />
        <div className="space-y-3 px-5 pb-5">
          {customers ? (
            <AskChoice
              title="Writing to new people"
              auto="Write by itself"
              ask={askCustomers}
              onChange={setAskCustomers}
            />
          ) : null}
          {seo ? (
            <>
              <AskChoice
                title="Changing pages"
                auto="Improve by itself"
                ask={askSeo}
                onChange={setAskSeo}
              />
              <AskChoice
                title="New articles"
                auto="Publish by itself"
                ask={askArticles}
                onChange={setAskArticles}
              />
            </>
          ) : null}
          <p className="text-muted-foreground">
            You can pause everything at any time with one button.
          </p>
          <div className="flex gap-2">
            <Btn onClick={() => onStep(5)}>Back</Btn>
            <Btn
              variant="primary"
              pending={start.isPending}
              disabled={(!customers && !seo) || (customers && !ready) || unread}
              onClick={() => start.mutate()}
            >
              Looks good, start
            </Btn>
          </div>
        </div>
      </Panel>
    </>
  );
}
