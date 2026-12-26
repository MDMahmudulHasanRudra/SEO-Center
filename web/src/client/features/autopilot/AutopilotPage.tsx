import { useState } from "react";
import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { toast } from "sonner";
import { RobotIcon } from "@phosphor-icons/react";
import {
  getAutopilot,
  getClicks,
  getFeed,
  switchAutopilot,
  type Half,
  type Overview,
  type Week,
} from "@/api/autopilot";
import {
  Btn,
  PageFrame,
  PageHead,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  SkeletonRows,
  Switch,
} from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { formatTime } from "@/client/lib/relative-time";
import { AskChoice, PauseButton, overviewKey, stateLine } from "./parts";


const NUMBERS: [keyof Week, string, Half][] = [
  ["found", "Businesses found", "customers"],
  ["written", "Written to", "customers"],
  ["answered", "Answered", "customers"],
  ["interested", "Interested", "customers"],
  ["won", "Won", "customers"],
  ["pages", "Pages improved", "seo"],
  ["articles", "Articles", "seo"],
];

const PAGES = {
  setup: "/p/$projectId/autopilot/setup",
  website: "/p/$projectId/growth/website",
  google: "/p/$projectId/search-performance",
  alerts: "/p/$projectId/monitor",
} as const;

export function AutopilotPage({ projectId }: { projectId: string }) {
  const query = useQuery({
    queryKey: overviewKey(projectId),
    queryFn: () => getAutopilot({ projectId }),
    refetchInterval: 15_000,
  });
  const data = query.data;
  const started = data && (data.state !== "off" || data.approvedAt);

  return (
    <PageFrame
      head={
        <PageHead
          title="Autopilot"
          description={data ? stateLine(data) : undefined}
          actions={
            data ? (
              <>
                <Link
                  to="/p/$projectId/autopilot/setup"
                  params={{ projectId }}
                  className="o-btn o-btn-secondary"
                >
                  Setup
                </Link>
                {started ? (
                  <PauseButton
                    projectId={projectId}
                    paused={data.state === "paused"}
                  />
                ) : null}
              </>
            ) : null
          }
        />
      }
    >
      {query.isError && !data ? (
        <Panel>
          <SectionMessage
            tone="bad"
            title="The autopilot didn't load"
            actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
          />
        </Panel>
      ) : !data ? (
        <Panel>
          <SkeletonRows label="Loading the autopilot" />
        </Panel>
      ) : (
        <>
          {!started ? (
            <Panel>
              <SectionMessage
                icon={RobotIcon}
                size="page"
                title="Set it up once, then just watch"
                actions={
                  <Link
                    to="/p/$projectId/autopilot/setup"
                    params={{ projectId }}
                    className="o-btn o-btn-primary"
                  >
                    Start the setup
                  </Link>
                }
              >
                It finds businesses that could buy from you, writes to them after
                you have read samples, and improves your website. A few
                short steps, mostly filled in for you.
              </SectionMessage>
            </Panel>
          ) : null}
          <Needs data={data} />
          {started ? <Numbers projectId={projectId} data={data} /> : null}
          {started ? <Feed projectId={projectId} /> : null}
          <Panel>
            <PanelHead title="What happens next" />
            <ul className="list-disc space-y-1 pr-5 pb-4 pl-9">
              {data.next.map((line) => (
                <li key={line}>{line}</li>
              ))}
            </ul>
          </Panel>
          <Missing projectId={projectId} data={data} />
          {started && data.canManage ? (
            <Switches projectId={projectId} data={data} />
          ) : null}
        </>
      )}
    </PageFrame>
  );
}

function Needs({ data }: { data: Overview }) {
  if (data.needs.length === 0) return null;
  return (
    <Panel>
      <PanelHead title="Needs you" count={data.needs.length} />
      <ul className="divide-y">
        {data.needs.map((need) => (
          <li
            key={need.id}
            className="flex flex-wrap items-center justify-between gap-2 px-5 py-3"
          >
            <span className="min-w-0 flex-1">{need.text}</span>
            {need.link ? (
              <a className="o-btn o-btn-primary o-sm" href={need.link}>
                Look
              </a>
            ) : null}
          </li>
        ))}
      </ul>
    </Panel>
  );
}

function Numbers({ projectId, data }: { projectId: string; data: Overview }) {
  const clicks = useQuery({
    queryKey: ["autopilotClicks", projectId],
    queryFn: () => getClicks({ projectId }),
    staleTime: 3_600_000,
  }).data;
  const shown = NUMBERS.filter(([key, , half]) =>
    half === "customers"
      ? data.customersOn || data.week[key] > 0
      : data.seoOn || data.week[key] > 0,
  ).map(([key, label]) => ({
    label,
    now: data.week[key],
    before: data.lastWeek[key],
  }));
  if (clicks?.connected)
    shown.push({
      label: "Clicks from Google",
      now: clicks.now,
      before: clicks.before,
    });
  return (
    <Panel>
      <PanelHead title="Last 7 days" />
      <dl className="grid grid-cols-2 gap-4 px-5 pb-4 sm:grid-cols-4">
        {shown.map((item) => (
          <div key={item.label}>
            <dt className="text-muted-foreground">{item.label}</dt>
            <dd className="text-2xl font-semibold">{item.now}</dd>
            <dd className="text-muted-foreground">{item.before} the week before</dd>
          </div>
        ))}
      </dl>
    </Panel>
  );
}

function Feed({ projectId }: { projectId: string }) {
  const [half, setHalf] = useState<"all" | "customers" | "seo">("all");
  const query = useInfiniteQuery({
    queryKey: ["autopilotFeed", projectId, half],
    queryFn: ({ pageParam }) =>
      getFeed({
        projectId,
        half: half === "all" ? null : half,
        before: pageParam,
      }),
    initialPageParam: null as number | null,
    getNextPageParam: (last) =>
      last.more ? last.items[last.items.length - 1].id : undefined,
    refetchInterval: 10_000,
  });
  const items = query.data?.pages.flatMap((page) => page.items) ?? [];
  return (
    <Panel>
      <PanelHead
        title="What it did"
        actions={
          <Seg
            label="Show"
            size="sm"
            value={half}
            onChange={setHalf}
            options={[
              { value: "all", label: "All" },
              { value: "customers", label: "Customers" },
              { value: "seo", label: "Website" },
            ]}
          />
        }
      />
      {query.isError && items.length === 0 ? (
        <SectionMessage
          tone="bad"
          title="The list didn't load"
          actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
        />
      ) : !query.data ? (
        <SkeletonRows label="Loading what it did" />
      ) : items.length === 0 ? (
        <SectionMessage compact title="Nothing yet">
          Each finished job shows up here by itself.
        </SectionMessage>
      ) : (
        <ul className="divide-y">
          {items.map((item) => (
            <li key={item.id} className="flex flex-wrap gap-x-3 px-5 py-2">
              <time className="text-muted-foreground" dateTime={item.at}>
                {formatTime(item.at)}
              </time>
              <span className="min-w-0 flex-1">
                {item.link ? (
                  <a className="underline" href={item.link}>
                    {item.text}
                  </a>
                ) : (
                  item.text
                )}
              </span>
            </li>
          ))}
        </ul>
      )}
      {query.hasNextPage ? (
        <div className="p-3">
          <Btn
            size="sm"
            pending={query.isFetchingNextPage}
            onClick={() => void query.fetchNextPage()}
          >
            Show older
          </Btn>
        </div>
      ) : null}
    </Panel>
  );
}

function Missing({ projectId, data }: { projectId: string; data: Overview }) {
  if (data.missing.length === 0) return null;
  return (
    <Panel>
      <PanelHead title="To do more" />
      <ul className="divide-y">
        {data.missing.map((gap) => (
          <li key={gap.title} className="px-5 py-3">
            {gap.connect ? (
              <ConnectCard id={gap.connect} title={gap.title} compact>
                {gap.text}
              </ConnectCard>
            ) : (
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="min-w-0 flex-1">
                <span className="block font-medium">{gap.title}</span>
                <span className="block text-muted-foreground">{gap.text}</span>
              </span>
              {gap.to ? (
                <Link
                  to={PAGES[gap.to]}
                  params={{ projectId }}
                  className="o-btn o-btn-secondary o-sm"
                >
                  Open
                </Link>
              ) : null}
            </div>
            )}
          </li>
        ))}
      </ul>
    </Panel>
  );
}

function Switches({ projectId, data }: { projectId: string; data: Overview }) {
  const client = useQueryClient();
  const change = useMutation({
    mutationFn: (values: Omit<Parameters<typeof switchAutopilot>[0], "projectId">) =>
      switchAutopilot({ projectId, ...values }),
    onSuccess: (result) => {
      if (!result.ok) toast.error(result.message);
      return client.invalidateQueries({ queryKey: overviewKey(projectId) });
    },
    onError: () => toast.error("That wasn't saved. Try again."),
  });
  return (
    <Panel>
      <PanelHead title="What it may do" />
      <div className="space-y-3 px-5 pb-4">
        <label className="flex items-center justify-between gap-3">
          <span>Find customers and write to them</span>
          <Switch
            checked={data.customersOn}
            onCheckedChange={(on) => change.mutate({ customersOn: on })}
          />
        </label>
        {data.customersOn ? (
          <AskChoice
            title="Writing to new people"
            auto="Write by itself"
            ask={data.askCustomers}
            onChange={(ask) => change.mutate({ askCustomers: ask })}
          />
        ) : null}
        <label className="flex items-center justify-between gap-3">
          <span>Improve my website</span>
          <Switch
            checked={data.seoOn}
            onCheckedChange={(on) => change.mutate({ seoOn: on })}
          />
        </label>
        {data.seoOn ? (
          <>
            <AskChoice
              title="Changing pages"
              auto="Improve by itself"
              ask={data.askSeo}
              onChange={(ask) => change.mutate({ askSeo: ask })}
            />
            <AskChoice
              title="New articles"
              auto="Publish by itself"
              ask={data.askArticles}
              onChange={(ask) => change.mutate({ askArticles: ask })}
            />
          </>
        ) : null}
      </div>
    </Panel>
  );
}
