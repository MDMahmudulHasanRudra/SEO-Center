import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { addFreeRanks, getFreeRankSuggestions } from "@/api/freeRanks";
import {
  Btn,
  Checkbox,
  fmtInt,
  GlassDialog,
  Seg,
  SkeletonRows,
} from "@/client/components/optic";
import { getStandardErrorMessage } from "@/client/lib/error-messages";

export function AddKeywordsDialog({
  projectId,
  connected,
  onClose,
}: {
  projectId: string;
  connected: boolean;
  onClose: () => void;
}) {
  const queryClient = useQueryClient();
  const [from, setFrom] = useState<"type" | "google">("type");
  const [text, setText] = useState("");
  const [picked, setPicked] = useState(new Set<string>());
  const [search, setSearch] = useState("");
  const suggestions = useQuery({
    queryKey: ["freeRankSuggestions", projectId],
    queryFn: () => getFreeRankSuggestions({ projectId }),
    enabled: from === "google",
  });
  const typed = text
    .split(/[\n,]+/)
    .map((line) => line.trim())
    .filter(Boolean);
  const keywords = [...new Set([...typed, ...picked])];
  const add = useMutation({
    mutationFn: () => addFreeRanks({ projectId, keywords }),
    onSuccess: ({ added, overLimit }) => {
      void queryClient.invalidateQueries({ queryKey: ["freeRanks", projectId] });
      void queryClient.invalidateQueries({
        queryKey: ["freeRankSuggestions", projectId],
      });
      if (overLimit > 0)
        toast.warning(
          `Added ${added}. ${overLimit} did not fit: the limit is 500 keywords.`,
        );
      else
        toast.success(
          added ? `Added ${added}.` : "Those are already on the list.",
        );
      onClose();
    },
    onError: (error) => toast.error(getStandardErrorMessage(error)),
  });
  const shown = (suggestions.data?.items ?? []).filter((item) =>
    item.keyword.includes(search.trim().toLowerCase()),
  );

  return (
    <GlassDialog
      title="Add keywords"
      description="The searches you want to follow on Google."
      onClose={onClose}
      busy={add.isPending}
      size="lg"
      actions={
        <>
          <Btn variant="secondary" onClick={onClose} disabled={add.isPending}>
            Cancel
          </Btn>
          <Btn
            variant="primary"
            pending={add.isPending}
            disabled={keywords.length === 0 || keywords.length > 500}
            onClick={() => add.mutate()}
          >
            {keywords.length > 500
              ? "500 at most"
              : `Add ${keywords.length || ""}`}
          </Btn>
        </>
      }
    >
      <div className="flex flex-col gap-3">
        <Seg
          label="Where the keywords come from"
          block
          value={from}
          onChange={setFrom}
          options={[
            { value: "type", label: "Type or paste" },
            { value: "google", label: "From Search Console" },
          ]}
        />
        {from === "type" ? (
          <label className="flex flex-col gap-2">
            One keyword per line, or separated by commas
            <textarea
              className="o-input min-h-40 w-full py-2"
              value={text}
              onChange={(event) => setText(event.target.value)}
              placeholder={"red running shoes\nshoe shop near me"}
            />
          </label>
        ) : !connected ? (
          <p>Connect Search Console first, then pick from your real searches.</p>
        ) : suggestions.isPending ? (
          <SkeletonRows label="Reading your searches" />
        ) : suggestions.isError ? (
          <p role="alert">
            {getStandardErrorMessage(suggestions.error)}{" "}
            <button
              type="button"
              className="o-link"
              onClick={() => void suggestions.refetch()}
            >
              Try again
            </button>
          </p>
        ) : suggestions.data.message ? (
          <p>{suggestions.data.message}</p>
        ) : (
          <>
            <input
              className="o-input"
              aria-label="Find a search"
              placeholder="Find a search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <ul className="max-h-72 overflow-auto">
              {shown.map((item) => (
                <li key={item.keyword} className="flex items-center gap-3 py-1">
                  <Checkbox
                    label={item.keyword}
                    checked={picked.has(item.keyword)}
                    onChange={() => {
                      const next = new Set(picked);
                      if (!next.delete(item.keyword)) next.add(item.keyword);
                      setPicked(next);
                    }}
                  />
                  <span className="min-w-0 flex-1 truncate">
                    {item.keyword}
                  </span>
                  <span className="whitespace-nowrap text-[var(--o-ink-3)]">
                    {fmtInt(item.impressions)} impressions
                  </span>
                </li>
              ))}
            </ul>
          </>
        )}
      </div>
    </GlassDialog>
  );
}
