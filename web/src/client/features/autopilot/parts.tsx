import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { PauseIcon, PlayIcon } from "@phosphor-icons/react";
import { pauseAutopilot, resumeAutopilot, type Overview } from "@/api/autopilot";
import { Btn, Seg } from "@/client/components/optic";

export const overviewKey = (projectId: string) => ["autopilot", projectId];

export const input =
  "o-input h-9 w-full min-w-0 rounded-md border bg-background px-2";
export const area =
  "o-input w-full min-w-0 rounded-md border bg-background px-2 py-1.5";

export function stateLine(data: Overview) {
  if (data.state === "paused")
    return data.pauseReason && !data.pausedBy
      ? `Stopped: ${data.pauseReason}`
      : "Paused. Nothing is sent or changed.";
  if (data.state === "off") return "Not started yet.";
  if (data.customersOn && data.seoOn)
    return "Working: finding customers and improving your website.";
  return data.customersOn
    ? "Working: finding customers."
    : "Working: improving your website.";
}

export function PauseButton({
  projectId,
  paused,
}: {
  projectId: string;
  paused: boolean;
}) {
  const client = useQueryClient();
  const run = useMutation({
    mutationFn: () =>
      (paused ? resumeAutopilot : pauseAutopilot)({ projectId }),
    onSuccess: (result) => {
      toast.success(result.message);
      return client.invalidateQueries({ queryKey: overviewKey(projectId) });
    },
    onError: () => toast.error("That didn't work. Try again."),
  });
  return (
    <Btn
      variant={paused ? "primary" : "secondary"}
      icon={paused ? <PlayIcon aria-hidden /> : <PauseIcon aria-hidden />}
      pending={run.isPending}
      onClick={() => run.mutate()}
    >
      {paused ? "Start again" : "Pause"}
    </Btn>
  );
}

/** "By itself" or "ask me first", said the same way everywhere. */
export function AskChoice({
  title,
  ask,
  auto,
  onChange,
}: {
  title: string;
  ask: boolean;
  auto: string;
  onChange: (ask: boolean) => void;
}) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-2">
      <span>{title}</span>
      <Seg
        label={title}
        size="sm"
        value={ask ? "ask" : "auto"}
        onChange={(value) => onChange(value === "ask")}
        options={[
          { value: "ask", label: "Ask me each time" },
          { value: "auto", label: auto },
        ]}
      />
    </div>
  );
}
