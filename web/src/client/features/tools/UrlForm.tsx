import type { ReactNode } from "react";
import {
  CheckCircleIcon,
  InfoIcon,
  MagnifyingGlassIcon,
  WarningIcon,
  XCircleIcon,
} from "@phosphor-icons/react";
import { Btn, Panel, SectionMessage } from "@/client/components/optic";
import { getStandardErrorMessage } from "@/client/lib/error-messages";

/** The address bar every page tool starts with. Takes "example.com" as readily as a full address. */
export function UrlForm({
  url,
  setUrl,
  onCheck,
  pending,
  button = "Check",
  children,
}: {
  url: string;
  setUrl: (url: string) => void;
  onCheck: (url: string) => void;
  pending: boolean;
  button?: string;
  /** More fields, submitted by the same button and by Enter. */
  children?: ReactNode;
}) {
  return (
    <form
      className="flex flex-wrap items-end gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (url.trim() && !pending) onCheck(url.trim());
      }}
    >
      <label className="flex min-w-0 flex-[2_1_16rem] flex-col gap-1 text-sm">
        Page address
        {/* Not type="url": that would refuse an address without https://. */}
        <input
          className="o-input w-full"
          inputMode="url"
          autoCapitalize="none"
          spellCheck={false}
          placeholder="example.com/page"
          maxLength={2048}
          required
          value={url}
          onChange={(event) => setUrl(event.target.value)}
        />
      </label>
      {children}
      <Btn type="submit" variant="primary" pending={pending}>
        <MagnifyingGlassIcon aria-hidden />
        {button}
      </Btn>
    </form>
  );
}

/** What stands in the result's place while waiting, or when there is no result. */
export function ToolStatus({
  pending,
  error,
  answer,
  working,
}: {
  pending: boolean;
  error: unknown;
  answer: { ok: boolean; message?: string } | undefined;
  working: string;
}) {
  if (pending)
    return (
      <Panel>
        <div role="status">
          <SectionMessage title={working}>
            This can take up to a minute.
          </SectionMessage>
        </div>
      </Panel>
    );
  const message = error
    ? getStandardErrorMessage(error)
    : answer && !answer.ok
      ? answer.message
      : null;
  if (!message) return null;
  return (
    <Panel>
      <SectionMessage
        icon={WarningIcon}
        tone="bad"
        title="We couldn't check that"
      >
        {message}
      </SectionMessage>
    </Panel>
  );
}

const marks = {
  good: { Icon: CheckCircleIcon, color: "text-success", label: "Good" },
  critical: { Icon: XCircleIcon, color: "text-destructive", label: "Serious" },
  warning: { Icon: WarningIcon, color: "text-warning", label: "Fix" },
  info: { Icon: InfoIcon, color: "text-muted-foreground", label: "Tip" },
};

export function Mark({ kind }: { kind: keyof typeof marks }) {
  const { Icon, color, label } = marks[kind];
  return (
    <Icon
      role="img"
      aria-label={label}
      weight="fill"
      className={`mt-0.5 size-4 shrink-0 ${color}`}
    />
  );
}
