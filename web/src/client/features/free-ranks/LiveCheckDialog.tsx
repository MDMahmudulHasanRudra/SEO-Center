import { useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import {
  checkFreeRankLive,
  type FreeRankKeyword,
  type FreeRanks,
} from "@/api/freeRanks";
import { Btn, GlassDialog, Seg } from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { getStandardErrorMessage } from "@/client/lib/error-messages";

export function LiveCheckDialog({
  projectId,
  keywords,
  live,
  country,
  onClose,
}: {
  projectId: string;
  keywords: FreeRankKeyword[];
  live: FreeRanks["live"];
  country: string;
  onClose: () => void;
}) {
  const queryClient = useQueryClient();
  const [device, setDevice] = useState<"desktop" | "mobile">("mobile");
  const [place, setPlace] = useState("");
  const [pages, setPages] = useState(1);
  const [running, setRunning] = useState(false);
  const [done, setDone] = useState<string[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const stop = useRef(false);
  const most = keywords.length * pages;

  const run = async () => {
    setRunning(true);
    setDone([]);
    setProblem(null);
    stop.current = false;
    // One at a time: progress shows, and the first refusal ends it.
    for (const word of keywords) {
      if (stop.current) break;
      try {
        const result = await checkFreeRankLive({
          projectId,
          id: word.id,
          device,
          place: place.trim() || undefined,
          pages,
        });
        void queryClient.invalidateQueries({
          queryKey: ["freeRanks", projectId],
        });
        if (!result.ok) {
          setProblem(result.message);
          break;
        }
        setDone((lines) => [
          ...lines,
          result.position === null
            ? `${word.keyword}: not in the first ${pages * 10} results`
            : `${word.keyword}: number ${result.position}`,
        ]);
      } catch (error) {
        setProblem(getStandardErrorMessage(error));
        break;
      }
    }
    setRunning(false);
  };

  return (
    <GlassDialog
      title="Check live now"
      description={`Looks at Google as it is right now, for ${country}.`}
      onClose={() => {
        stop.current = true;
        onClose();
      }}
      actions={
        <>
          <Btn
            variant="secondary"
            onClick={() => {
              stop.current = true;
              if (!running) onClose();
            }}
          >
            {running ? "Stop" : "Close"}
          </Btn>
          {live.connected ? (
            <Btn
              variant="primary"
              pending={running}
              disabled={live.left === 0 || keywords.length === 0}
              onClick={() => void run()}
            >
              Check {keywords.length}{" "}
              {keywords.length === 1 ? "keyword" : "keywords"}
            </Btn>
          ) : null}
        </>
      }
    >
      {live.connected ? (
        <div className="flex flex-col gap-3">
          <Seg
            label="Device"
            value={device}
            onChange={setDevice}
            options={[
              { value: "mobile", label: "Phone" },
              { value: "desktop", label: "Computer" },
            ]}
          />
          <label className="flex flex-col gap-1">
            City (optional)
            <input
              className="o-input"
              value={place}
              maxLength={200}
              placeholder="Dhaka, Bangladesh"
              onChange={(event) => setPlace(event.target.value)}
            />
          </label>
          <label className="flex flex-col gap-1">
            How far to look
            <select
              className="o-input"
              value={pages}
              onChange={(event) => setPages(Number(event.target.value))}
            >
              <option value={1}>First 10 results (1 check each)</option>
              <option value={2}>First 20 results (up to 2 checks each)</option>
              <option value={5}>First 50 results (up to 5 checks each)</option>
            </select>
          </label>
          <p>
            This uses {pages > 1 ? "up to " : ""}
            <b>{most}</b> {most === 1 ? "check" : "checks"}. <b>{live.left}</b>{" "}
            of {live.budget} remain this month.
            {most > live.left ? " It stops when they run out." : ""}
          </p>
          <ul aria-live="polite">
            {done.map((line) => (
              <li key={line}>{line}</li>
            ))}
          </ul>
          {problem ? <p role="alert">{problem}</p> : null}
        </div>
      ) : (
        <ConnectCard id="serpapi" title="Connect SerpApi for live checks">
          Free for 250 checks a month. The daily Search Console numbers work
          without it.
        </ConnectCard>
      )}
    </GlassDialog>
  );
}
