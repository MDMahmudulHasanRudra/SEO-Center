import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { PlugsConnectedIcon } from "@phosphor-icons/react";
import { Btn, Panel, SectionMessage } from "@/client/components/optic";
import { ConnectDialog } from "./ConnectDialog";
import { integrationsQuery } from "./connect";

export { integrationsQuery };

/** Whether a service is connected. `on` is null while that isn't known yet. */
export function useConnection(id: string): { on: boolean | null } {
  const query = useQuery(integrationsQuery);
  if (!query.data) {
    // If the list can't be read, pages show their free side, not a spinner for ever.
    return { on: query.isError ? false : null };
  }
  const item = query.data.items.find((entry) => entry.id === id);
  return { on: item?.status === "on" || item?.status === "problem" };
}

/**
 * Stands where a feature needs a service that isn't connected: says what
 * connecting brings and opens the connect dialog right here.
 */
export function ConnectCard({
  id,
  title,
  compact = false,
  children,
}: {
  id: string;
  title?: string;
  /** One plain row, for a list of services to choose from. */
  compact?: boolean;
  children?: React.ReactNode;
}) {
  const query = useQuery(integrationsQuery);
  const [open, setOpen] = useState(false);
  const item = query.data?.items.find((entry) => entry.id === id);
  const broken = item?.status === "problem";
  const dialog = open ? (
    <ConnectDialog id={id} onClose={() => setOpen(false)} />
  ) : null;

  if (compact)
    return (
      <div className="flex items-center justify-between gap-4">
        <p className="min-w-0">
          <span className="block font-medium">{title ?? item?.name}</span>
          <span className="block text-muted-foreground">
            {children ?? item?.summary}
          </span>
        </p>
        {item?.canManage ? (
          <Btn
            aria-label={`${broken ? "Fix" : "Connect"} ${item.name}`}
            onClick={() => setOpen(true)}
          >
            {broken ? "Fix" : "Connect"}
          </Btn>
        ) : null}
        {dialog}
      </div>
    );

  return (
    <Panel className="w-full self-stretch">
      <SectionMessage
        icon={PlugsConnectedIcon}
        tone={broken ? "bad" : "neutral"}
        title={
          title ??
          (item
            ? `${broken ? "Fix" : "Connect"} ${item.name}`
            : "Connect a service")
        }
        actions={
          item ? (
            item.canManage ? (
              <Btn variant="primary" onClick={() => setOpen(true)}>
                {broken ? "Fix" : "Connect"}
              </Btn>
            ) : (
              <span>
                {item.shared
                  ? "The team that runs this server has to connect this."
                  : "Ask an administrator to connect this."}
              </span>
            )
          ) : query.isError ? (
            <Btn onClick={() => void query.refetch()}>Try again</Btn>
          ) : null
        }
      >
        {children ??
          (broken ? item.message : item?.summary) ??
          (query.isError ? "Couldn't check the connection." : "Checking…")}
      </SectionMessage>
      {dialog}
    </Panel>
  );
}
