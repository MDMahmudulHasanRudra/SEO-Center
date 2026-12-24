import { useEffect } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { speedSignIn, startOpenRouter } from "@/api/integrations";
import { Btn } from "@/client/components/optic";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { refreshAfterChange } from "./connect";

const failed = (error: unknown) => toast.error(getStandardErrorMessage(error));

/** Connects a service without copying a key, where the provider allows it. */
export function OneClick({ id }: { id: string }) {
  const client = useQueryClient();
  const openRouter = useMutation({
    mutationFn: () => startOpenRouter({ back: window.location.pathname }),
    onSuccess: (answer) => {
      if (answer.url) window.location.assign(answer.url);
      else toast.error(answer.message);
    },
    onError: failed,
  });
  const signIn = useMutation({
    mutationFn: () => speedSignIn({}),
    onSuccess: (answer) => {
      if (!answer.ok)
        return toast.error(`${answer.message} ${answer.fix ?? ""}`);
      toast.success(answer.message);
      void refreshAfterChange(client, answer.item);
    },
    onError: failed,
  });

  if (id === "ai")
    return (
      <div className="space-y-1">
        <Btn
          pending={openRouter.isPending}
          onClick={() => openRouter.mutate()}
        >
          Connect OpenRouter without a key
        </Btn>
        <p className="text-muted-foreground">
          Sign in at OpenRouter and approve. It becomes your AI helper, using
          free models.
        </p>
      </div>
    );
  if (id === "google-api")
    return (
      <div className="space-y-1">
        <Btn pending={signIn.isPending} onClick={() => signIn.mutate()}>
          Use my Google sign-in for speed tests
        </Btn>
        <p className="text-muted-foreground">
          No key to copy. Needs your Google account connected under This website,
          and PageSpeed Insights turned on. Real-visitor numbers still need a
          key.
        </p>
      </div>
    );
  return null;
}

const OUTCOME: Record<string, string> = {
  denied: "OpenRouter was not connected: you did not approve it.",
  expired: "That took too long or was opened twice. Press the button again.",
  failed: "OpenRouter did not give us a key. Try again, or paste a key.",
  forbidden: "Only an administrator can change integrations.",
};

/** Says how the trip to OpenRouter went, once, after coming back. */
export function useOpenRouterReturn() {
  useEffect(() => {
    const url = new URL(window.location.href);
    const outcome = url.searchParams.get("openrouter");
    if (!outcome) return;
    if (outcome === "ok")
      toast.success("OpenRouter is connected.", { id: "openrouter" });
    else toast.error(OUTCOME[outcome] ?? OUTCOME.failed, { id: "openrouter" });
    url.searchParams.delete("openrouter");
    window.history.replaceState(window.history.state, "", url);
  }, []);
}
