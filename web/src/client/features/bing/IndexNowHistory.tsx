import { useQuery } from "@tanstack/react-query";
import { getIndexNowHistory } from "@/api/bing";

/** What was sent to IndexNow, newest first. */
export function IndexNowHistory({ projectId }: { projectId: string }) {
  const query = useQuery({
    queryKey: ["indexnow-history", projectId],
    queryFn: () => getIndexNowHistory({ projectId }),
    staleTime: 0,
  });
  if (query.isError)
    return <p className="o-ws-hint o-ws-error">Couldn't load what was sent.</p>;
  if (!query.data) return <p className="o-ws-faint">Loading what was sent…</p>;
  if (query.data.sends.length === 0)
    return <p className="o-ws-faint">Nothing has been sent yet.</p>;
  return (
    <details>
      <summary className="cursor-pointer">
        What was sent ({query.data.sends.length} latest)
      </summary>
      <ul className="mt-2 flex flex-col gap-2">
        {query.data.sends.map((send) => (
          <li key={`${send.at} ${send.host}`} className="break-all">
            <div>
              {new Date(send.at).toLocaleString()} · {send.host} ·{" "}
              {send.ok ? "Sent" : "Not sent"}
            </div>
            <div className="o-ws-faint">{send.message}</div>
            <details>
              <summary className="o-ws-faint cursor-pointer">
                {send.urlCount === 1 ? "1 address" : `${send.urlCount} addresses`}
              </summary>
              <ul className="o-ws-faint">
                {send.urls.split("\n").map((url) => (
                  <li key={url}>{url}</li>
                ))}
                {send.urlCount > 50 ? <li>and more</li> : null}
              </ul>
            </details>
          </li>
        ))}
      </ul>
    </details>
  );
}
