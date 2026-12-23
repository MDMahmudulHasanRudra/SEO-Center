import { type ReactNode } from "react";
import { GlobeIcon, WarningIcon } from "@phosphor-icons/react";
import { Btn, Notice, Panel, PanelHead } from "@/client/components/optic";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import type { Answer, Problem } from "@/api/tools-site";

/** The address box every site tool starts with. "example.com" is enough. */
export function SiteForm({
  url,
  setUrl,
  onSubmit,
  pending,
  button = "Check",
  label = "Website or page address",
}: {
  url: string;
  setUrl: (url: string) => void;
  onSubmit: (url: string) => void;
  pending: boolean;
  button?: string;
  label?: string;
}) {
  return (
    <form
      className="flex flex-wrap items-center gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        if (url.trim() && !pending) onSubmit(url.trim());
      }}
    >
      <label className="o-field min-w-0 flex-1 basis-60">
        <GlobeIcon aria-hidden />
        <input
          type="text"
          inputMode="url"
          autoCapitalize="none"
          spellCheck={false}
          aria-label={label}
          placeholder="example.com"
          value={url}
          onChange={(event) => setUrl(event.target.value)}
        />
      </label>
      <Btn type="submit" variant="primary" pending={pending}>
        {button}
      </Btn>
    </form>
  );
}

/** Says why there is no result: our own words from the server, or a failed request. */
export function Failure<T>({
  data,
  error,
}: {
  data: Answer<T> | undefined;
  error: unknown;
}) {
  const message = error
    ? getStandardErrorMessage(error)
    : data && !data.ok
      ? data.message
      : null;
  return message ? (
    <Notice tone="bad" icon={WarningIcon} title="That didn't work.">
      {message}
    </Notice>
  ) : null;
}

/** A panel with a title and padded content. */
export function Card({
  title,
  actions,
  children,
}: {
  title: string;
  actions?: ReactNode;
  children: ReactNode;
}) {
  return (
    <Panel>
      <PanelHead title={title} actions={actions} />
      <div className="space-y-3 px-5 pt-1 pb-5 text-sm">{children}</div>
    </Panel>
  );
}

const tones = {
  error: ["Problem", "text-red-600 dark:text-red-400"],
  warning: ["Check", "text-amber-700 dark:text-amber-400"],
  tip: ["Tip", "text-muted-foreground"],
} as const;

export function Problems({ list }: { list: Problem[] }) {
  return (
    <ul className="space-y-1">
      {list.map((problem) => (
        <li key={problem.text}>
          <b className={tones[problem.level][1]}>
            {tones[problem.level][0]}:
          </b>{" "}
          {problem.text}
        </li>
      ))}
    </ul>
  );
}

export const areaClass =
  "w-full rounded-lg border border-border bg-background p-3 font-mono text-xs";
