import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  getAlerts,
  setAlert,
  testAlert,
  type AlertChannel,
  type AlertKind,
} from "@/api/alerts";
import {
  Btn,
  Panel,
  PanelHead,
  SectionMessage,
  SkeletonRows,
  Switch,
} from "@/client/components/optic";
import {
  ConnectCard,
  integrationsQuery,
} from "@/client/features/connect/ConnectCard";

const KINDS: { id: AlertKind; label: string }[] = [
  { id: "monitor", label: "Website problems" },
  { id: "audit", label: "Site check findings" },
  { id: "search", label: "Google traffic changes" },
  { id: "weekly", label: "Monday report" },
  { id: "autopilot", label: "Autopilot needs you" },
];

/** "Where alerts go": which connected channels get this project's alerts. */
export function AlertsPanel({ projectId }: { projectId: string }) {
  const client = useQueryClient();
  // Connecting a service in the dialog must show up here without a reload.
  const connected = useQuery(integrationsQuery)
    .data?.items.filter((item) => item.status !== "off")
    .map((item) => item.id)
    .join();
  const key = ["alerts", projectId, connected];
  const query = useQuery({
    queryKey: key,
    placeholderData: (previous) => previous,
    queryFn: () => getAlerts({ projectId }),
    // A queued alert turns into "sent" or "failed" a moment later.
    refetchInterval: (q) =>
      q.state.data?.log.some((entry) => entry.status === "waiting")
        ? 5000
        : false,
  });
  const save = useMutation({
    mutationFn: (input: {
      channel: string;
      on: boolean;
      kinds?: AlertKind[];
    }) => setAlert({ projectId, ...input }),
    onSuccess: (data) => client.setQueryData(key, data),
    onError: () => toast.error("That couldn't be saved. Try again."),
  });
  const test = useMutation({
    mutationFn: (channel: string) => testAlert({ projectId, channel }),
    onSuccess: (result) => {
      (result.ok ? toast.success : toast.error)(result.message);
      void client.invalidateQueries({ queryKey: key });
    },
    onError: () => toast.error("The test couldn't be sent. Try again."),
  });

  const row = (channel: AlertChannel) => {
    const id = `alert-${channel.id}`;
    if (!channel.connected)
      return (
        <li key={channel.id}>
          <ConnectCard compact id={channel.id} title={channel.name} />
        </li>
      );
    return (
      <li key={channel.id} className="flex flex-col gap-2">
        <div className="flex flex-wrap items-center gap-3">
          <Switch
            id={id}
            checked={channel.on}
            disabled={save.isPending}
            onCheckedChange={(on) => save.mutate({ channel: channel.id, on })}
          />
          <label htmlFor={id} className="font-medium">
            {channel.name}
            {channel.id === "email" ? ` to ${query.data?.userEmail}` : ""}
          </label>
          <span className="flex-1" />
          <Btn
            size="sm"
            pending={test.isPending && test.variables === channel.id}
            onClick={() => test.mutate(channel.id)}
          >
            Send a test
          </Btn>
        </div>
        {channel.on ? (
          <div className="flex flex-wrap gap-x-4 gap-y-2 text-[13px]">
            {KINDS.filter(
              // The Monday email already has its own setting in your account.
              (kind) => kind.id !== "weekly" || channel.id !== "email",
            ).map((kind) => (
              <label key={kind.id} className="flex items-center gap-2">
                <input
                  type="checkbox"
                  checked={channel.kinds.includes(kind.id)}
                  disabled={save.isPending}
                  onChange={(event) =>
                    save.mutate({
                      channel: channel.id,
                      on: true,
                      kinds: event.target.checked
                        ? [...channel.kinds, kind.id]
                        : channel.kinds.filter((k) => k !== kind.id),
                    })
                  }
                />
                {kind.label}
              </label>
            ))}
          </div>
        ) : null}
      </li>
    );
  };

  return (
    <Panel labelledBy="alerts-title">
      <PanelHead id="alerts-title" title="Where alerts go" />
      {query.isPending ? (
        <SkeletonRows label="Loading alert settings" rows={3} />
      ) : query.isError ? (
        <SectionMessage
          tone="bad"
          title="Alert settings didn't load"
          actions={<Btn onClick={() => void query.refetch()}>Try again</Btn>}
        />
      ) : (
        <div className="flex flex-col gap-4 px-5 pt-1 pb-5">
          <ul className="flex flex-col gap-4">
            {query.data.channels.map(row)}
          </ul>
          {query.data.log.length > 0 ? (
            <details>
              <summary className="cursor-pointer text-[13px]">
                Recently sent
              </summary>
              <ul className="mt-2 flex flex-col gap-1 text-[12px]">
                {query.data.log.map((entry, index) => (
                  <li key={index} className="break-words">
                    {new Date(entry.at).toLocaleString()} · {entry.channel} ·{" "}
                    {entry.title} ·{" "}
                    <b>{entry.status === "skipped" ? "not sent (switched off)" : entry.status}</b>
                    {entry.error ? `: ${entry.error}` : ""}
                  </li>
                ))}
              </ul>
            </details>
          ) : null}
        </div>
      )}
    </Panel>
  );
}
