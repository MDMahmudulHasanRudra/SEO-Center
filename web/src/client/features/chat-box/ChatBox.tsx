import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { useLocation } from "@tanstack/react-router";
import { ChatCircleDotsIcon, XIcon } from "@phosphor-icons/react";
import { Btn, Spinner } from "@/client/components/optic";
import agentCss from "@/client/features/agent/agent.css?url";

const AgentPanel = lazy(() =>
  import("@/client/features/agent/AgentPage").then((m) => ({ default: m.AgentPanel })),
);

/** The assistant beside every page: the same conversation as /agent. */
export function ChatBox({ projectId }: { projectId: string }) {
  const { pathname } = useLocation();
  const [open, setOpen] = useState(false);
  const panel = useRef<HTMLElement>(null);
  const button = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    if (open) panel.current?.focus();
  }, [open]);
  if (pathname === "/agent") return null;
  const close = () => {
    setOpen(false);
    requestAnimationFrame(() => button.current?.focus());
  };
  if (!open)
    return (
      <button
        ref={button}
        type="button"
        className="fixed right-4 bottom-4 z-40 grid size-12 place-items-center rounded-full bg-primary text-primary-foreground shadow-lg focus-visible:outline-2 focus-visible:outline-offset-2"
        aria-label="Open the assistant"
        title="Ask the assistant"
        onClick={() => setOpen(true)}
      >
        <ChatCircleDotsIcon size={24} weight="fill" aria-hidden />
      </button>
    );
  return (
    <aside
      ref={panel}
      tabIndex={-1}
      aria-label="Assistant"
      className="fixed inset-0 z-40 flex h-[100dvh] flex-col border-l bg-(--o-ground) shadow-2xl sm:left-auto sm:w-[440px]"
      onKeyDown={(event) => {
        // Dialogs opened from a card close themselves first.
        if (event.key === "Escape" && !event.defaultPrevented && panel.current?.contains(event.target as Node))
          close();
      }}
    >
      <header className="flex items-center justify-between gap-2 border-b py-3 pr-3 pl-5">
        <h2 className="font-semibold">Assistant</h2>
        <div className="flex items-center gap-3">
          <a className="underline underline-offset-4" href={`/agent?project=${projectId}`}>
            Open full page
          </a>
          <Btn variant="quiet" className="o-icon-btn" aria-label="Close the assistant" onClick={close}>
            <XIcon />
          </Btn>
        </div>
      </header>
      <div className="min-h-0 flex-1">
        <Suspense fallback={<Spinner />}>
          {/* The chat's own page loads this by its route; here nothing else would. */}
          <link rel="stylesheet" href={agentCss} precedence="default" />
          <AgentPanel key={projectId} projectId={projectId} />
        </Suspense>
      </div>
    </aside>
  );
}
