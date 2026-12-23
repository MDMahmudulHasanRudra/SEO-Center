import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { toast } from "sonner";
import {
  getSpeedOverview,
  runSpeedTest,
  type SpeedDevice,
  type SpeedRun,
} from "@/api/speed";
import {
  Btn,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  Spinner,
} from "@/client/components/optic";
import { Score } from "@/client/features/audit/display";
import { ConnectCard, useConnection } from "@/client/features/connect/ConnectCard";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import { TestPanel, VisitorPanel } from "./Results";
import { shortUrl, when } from "./words";

export function SpeedPage({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  const google = useConnection("google-api");
  const key = ["speed", projectId, google.on];
  const overview = useQuery({
    queryKey: key,
    queryFn: () => getSpeedOverview({ projectId }),
    // Tests run in the background; look again while one is going.
    refetchInterval: (q) =>
      q.state.data?.runs.some((r) => r.status === "running") ? 3000 : false,
  });
  const [typed, setTyped] = useState<string>();
  const [chosen, setChosen] = useState<string>();
  const [device, setDevice] = useState<SpeedDevice>("mobile");

  const start = useMutation({
    mutationFn: (url: string) => runSpeedTest({ projectId, url }),
    onSuccess: async (answer) => {
      if (!answer.ok) return void toast.error(answer.message);
      await client.invalidateQueries({ queryKey: ["speed", projectId] });
      setChosen(answer.url ?? undefined);
      setTyped(answer.url ?? undefined);
    },
    onError: () => toast.error("The test could not start. Try again."),
  });

  const data = overview.data;
  const runs = data?.runs ?? [];
  const url = chosen ?? runs[0]?.url;
  const mine = runs.filter((r) => r.url === url && r.strategy === device);
  const testing = runs.some((r) => r.url === url && r.status === "running");
  const latest = mine.find((r) => r.status !== "running");
  const history = mine.filter((r) => r.status === "done");
  const input = typed ?? url ?? data?.homepage ?? "";

  return (
    <div className="o-area-audit">
      <PageFrame
        head={
          <ToolPageHead
            tool={Tool.Audit}
            description="How fast your pages load on phones and computers, and what to fix."
          />
        }
      >
        {!data ? (
          <Panel>
            {overview.isError ? (
              <SectionMessage
                tone="bad"
                title="This page could not be loaded"
                actions={
                  <Btn onClick={() => void overview.refetch()}>Try again</Btn>
                }
              />
            ) : (
              <SectionMessage title="Loading…" />
            )}
          </Panel>
        ) : (
          <>
            <Panel>
              {data.source ? (
                <form
                  className="flex flex-wrap items-end gap-3 p-5"
                  onSubmit={(e) => {
                    e.preventDefault();
                    if (input.trim()) start.mutate(input);
                  }}
                >
                  <label className="grid min-w-0 flex-1 basis-64 gap-1">
                    Page address
                    <input
                      className="o-input w-full"
                      value={input}
                      onChange={(e) => setTyped(e.target.value)}
                      list="speed-pages"
                      required
                    />
                  </label>
                  <datalist id="speed-pages">
                    {[data.homepage, ...data.pages].map((page) => (
                      <option key={page} value={page} />
                    ))}
                  </datalist>
                  <Btn
                    type="submit"
                    variant="primary"
                    pending={start.isPending}
                  >
                    Test this page
                  </Btn>
                  {data.source === "dataforseo" ? (
                    <p className="basis-full">
                      Each test uses a little of your DataForSEO balance.
                    </p>
                  ) : null}
                </form>
              ) : (
                <div className="p-5">
                  <ConnectCard id="google-api" title="Test your page speed">
                    <p>A free Google key runs Google's own speed test here.</p>
                  </ConnectCard>
                </div>
              )}
            </Panel>

            {url ? (
              <>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <h2 className="o-panel-title min-w-0 break-all">
                    {shortUrl(url)}
                  </h2>
                  <Seg
                    label="Device"
                    value={device}
                    onChange={setDevice}
                    options={[
                      { value: "mobile", label: "Phone" },
                      { value: "desktop", label: "Computer" },
                    ]}
                  />
                </div>
                {testing ? (
                  <Panel>
                    <p className="flex items-center gap-3 p-5" role="status">
                      <Spinner size="sm" />
                      Google is testing this page. It takes 10 to 60 seconds.
                      You can leave this page; the result is saved.
                    </p>
                  </Panel>
                ) : null}
                {!testing || latest ? (
                  <TestPanel projectId={projectId} run={latest} />
                ) : null}
                <VisitorPanel
                  projectId={projectId}
                  url={url}
                  device={device}
                  connected={data.visitorData}
                />
                {history.length > 1 ? <History runs={history} /> : null}
              </>
            ) : null}

            <TestedPages runs={runs} current={url} onPick={(next) => {
              setChosen(next);
              setTyped(next);
            }} />
          </>
        )}
      </PageFrame>
    </div>
  );
}

function History({ runs }: { runs: SpeedRun[] }) {
  return (
    <Panel>
      <PanelHead title="Past tests of this page" />
      <div className="overflow-x-auto px-5 pb-3">
        <table className="w-full text-left">
          <thead>
            <tr>
              <th className="py-2 pr-3">When</th>
              <th className="pr-3">Speed</th>
              <th className="pr-3">Accessibility</th>
              <th className="pr-3">Best practices</th>
              <th>SEO</th>
            </tr>
          </thead>
          <tbody>
            {runs.slice(0, 20).map((run) => (
              <tr key={run.id}>
                <td className="py-1 pr-3">{when(run.createdAt)}</td>
                <td className="pr-3">
                  <Score score={run.performance} />
                </td>
                <td className="pr-3">
                  <Score score={run.accessibility} />
                </td>
                <td className="pr-3">
                  <Score score={run.bestPractices} />
                </td>
                <td>
                  <Score score={run.seo} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Panel>
  );
}

function TestedPages({
  runs,
  current,
  onPick,
}: {
  runs: SpeedRun[];
  current: string | undefined;
  onPick: (url: string) => void;
}) {
  const urls = [...new Set(runs.map((r) => r.url))];
  if (urls.length < 2) return null;
  const score = (url: string, device: SpeedDevice) =>
    runs.find(
      (r) => r.url === url && r.strategy === device && r.status === "done",
    )?.performance ?? null;
  return (
    <Panel>
      <PanelHead title="Pages you have tested" count={urls.length} />
      <ul className="px-5 pb-3">
        {urls.map((url) => (
          <li key={url} className="flex items-center gap-3 py-1">
            <button
              type="button"
              className="min-w-0 flex-1 truncate text-left underline"
              aria-current={url === current || undefined}
              onClick={() => onPick(url)}
            >
              {shortUrl(url)}
            </button>
            <span>
              Phone <Score score={score(url, "mobile")} />
            </span>
            <span>
              Computer <Score score={score(url, "desktop")} />
            </span>
          </li>
        ))}
      </ul>
    </Panel>
  );
}
