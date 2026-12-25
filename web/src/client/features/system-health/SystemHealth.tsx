import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Btn, Panel } from "@/client/components/optic";
import {
  GhostRows,
  LoadError,
  Section,
} from "@/client/features/settings/optic/layout";
import { rpc } from "@/client/lib/rpc";

type Failure = {
  kind: string;
  id: string;
  label: string;
  project: string | null;
  at: string;
  reason: string;
  canRetry: boolean;
  paid: boolean;
};

type Health = {
  failed: Failure[];
  /** Only for the team that runs the server. */
  server: {
    version: string;
    databaseBytes: number;
    diskFreeBytes: number;
    diskTotalBytes: number;
    schedules: {
      name: string;
      lastRunAt: string | null;
      nextRunAt: string | null;
      failed: boolean;
    }[];
  } | null;
};

const getHealth = rpc("system/health");
const retry = rpc("system/retry");
const key = ["system-health"];

const when = (iso: string | null) =>
  iso
    ? new Date(iso).toLocaleString(undefined, {
        dateStyle: "medium",
        timeStyle: "short",
      })
    : "not yet";

const size = (bytes: number) =>
  bytes >= 1e9
    ? `${(bytes / 1e9).toFixed(1)} GB`
    : `${Math.max(1, Math.round(bytes / 1e6))} MB`;

/** For workspace admins; the server refuses everyone else. */
export function SystemHealth() {
  const client = useQueryClient();
  const [started, setStarted] = useState<string[]>([]);
  const query = useQuery({
    queryKey: key,
    queryFn: (): Promise<Health> => getHealth(),
  });
  const again = useMutation({
    mutationFn: (item: Failure) =>
      retry({ data: { kind: item.kind, id: item.id } }),
    onSuccess: (_, item) => setStarted((ids) => [...ids, item.id]),
    onSettled: () => client.invalidateQueries({ queryKey: key }),
  });
  const data = query.data;
  const server = data?.server;

  return (
    <Section
      id="system-health"
      title="System health"
      description="Whether the work behind the scenes is running. Only admins see this."
    >
      {data ? (
        <div className="grid min-w-0 gap-4 py-4">
          {server ? (
            <p>
              Version {server.version}. Database {size(server.databaseBytes)}.
              Disk: {size(server.diskFreeBytes)} free of{" "}
              {size(server.diskTotalBytes)}.
              {server.diskFreeBytes < 5e9
                ? " The disk is almost full: free some space soon."
                : ""}
            </p>
          ) : null}

          <div className="grid gap-2">
            <h3 className="font-semibold">Failed in the last 7 days</h3>
            {again.isError ? (
              <p role="alert">
                Couldn&apos;t start it again. Open the project and start it
                there to see why.
              </p>
            ) : null}
            {data.failed.length === 0 ? (
              <p className="text-muted-foreground">Nothing failed.</p>
            ) : (
              <ul className="grid gap-2">
                {data.failed.map((item) => (
                  <li key={`${item.kind}:${item.id}`}>
                    <Panel className="flex flex-wrap items-center justify-between gap-2 p-3">
                      <div className="min-w-0 break-words">
                        <p className="font-medium">{item.label}</p>
                        <p className="text-muted-foreground">
                          {item.project ? `${item.project}. ` : ""}
                          {when(item.at)}. {item.reason}
                        </p>
                      </div>
                      {started.includes(item.id) ? (
                        <p role="status">Started again.</p>
                      ) : item.canRetry ? (
                        <Btn
                          size="sm"
                          pending={again.isPending && again.variables === item}
                          disabled={again.isPending}
                          onClick={() => again.mutate(item)}
                        >
                          {item.paid ? "Try again (uses credits)" : "Try again"}
                        </Btn>
                      ) : null}
                    </Panel>
                  </li>
                ))}
              </ul>
            )}
          </div>

          {server ? (
            <details>
              <summary className="cursor-pointer font-semibold">
                Scheduled tasks
                {server.schedules.some((s) => s.failed) ? " (one failed)" : ""}
              </summary>
              <ul className="mt-2 grid gap-2">
                {server.schedules.map((task) => (
                  <li key={task.name} className="break-words">
                    <span className="font-medium">{task.name}</span>
                    <span className="text-muted-foreground">
                      {": last run "}
                      {when(task.lastRunAt)}
                      {task.failed ? " (failed)" : ""}. Next {when(task.nextRunAt)}
                      .
                    </span>
                  </li>
                ))}
              </ul>
            </details>
          ) : null}
        </div>
      ) : query.isError ? (
        <LoadError
          error={query.error}
          fallback="Couldn't load the system health."
          onRetry={() => void query.refetch()}
          retrying={query.isFetching}
        />
      ) : (
        <GhostRows />
      )}
    </Section>
  );
}
