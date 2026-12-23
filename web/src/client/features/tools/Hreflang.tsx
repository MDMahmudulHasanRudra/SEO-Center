import { useMutation } from "@tanstack/react-query";
import { checkHreflang } from "@/api/tools-site";
import { Card, Failure, Problems, SiteForm } from "@/client/features/tools/SiteForm";
import type { ToolProps } from "@/client/features/tools";

export function Hreflang({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) => checkHreflang({ projectId, url: address }),
  });
  const report = check.data?.ok ? check.data : null;
  return (
    <>
      <SiteForm url={url} setUrl={setUrl} pending={check.isPending} onSubmit={check.mutate} label="Page address" />
      <p className="text-sm text-muted-foreground">
        Only needed if your site is in more than one language or for more than one country. We read the tags in the
        page and its headers (not those in a sitemap), then open up to 20 of the other versions.
      </p>
      <Failure data={check.data} error={check.error} />
      {report ? (
        <>
          <Card title={report.problems.some((p) => p.level !== "tip") ? "Needs fixing" : "Looks fine"}>
            <Problems list={report.problems} />
            {report.problems.length === 0 ? <p>The tags are right and every version links back.</p> : null}
            {report.partial ? <p>There are more than 20 versions; we opened the first 20.</p> : null}
          </Card>
          {report.tags.length > 0 ? (
            <Card title="Language versions">
              <ul className="space-y-3">
                {report.tags.map((tag) => (
                  <li key={`${tag.lang} ${tag.url}`}>
                    <p className="break-all">
                      <b>{tag.lang}</b> {tag.url}
                    </p>
                    {tag.problems.length === 0 ? (
                      <p className="text-muted-foreground">Fine</p>
                    ) : (
                      tag.problems.map((problem) => (
                        <p key={problem} className="text-red-600 dark:text-red-400">
                          {problem}
                        </p>
                      ))
                    )}
                  </li>
                ))}
              </ul>
            </Card>
          ) : null}
        </>
      ) : null}
    </>
  );
}
