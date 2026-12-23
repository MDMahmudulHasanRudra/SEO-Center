import { DownloadSimpleIcon } from "@phosphor-icons/react";
import { useMutation } from "@tanstack/react-query";
import { Btn, CopyButton } from "@/client/components/optic";
import { downloadFile } from "@/client/lib/download";
import { checkSitemap, makeSitemap } from "@/api/tools-site";
import { Card, Failure, Problems, SiteForm } from "@/client/features/tools/SiteForm";
import type { ToolProps } from "@/client/features/tools";

export function Sitemap({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) => checkSitemap({ projectId, url: address }),
  });
  const make = useMutation({
    mutationFn: (address: string) => makeSitemap({ projectId, url: address }),
  });
  const report = check.data?.ok ? check.data : null;
  const made = make.data?.ok ? make.data : null;
  const bad = report?.sample.filter((s) => s.problem) ?? [];
  return (
    <>
      <SiteForm url={url} setUrl={setUrl} pending={check.isPending} onSubmit={check.mutate} />
      <p className="text-sm text-muted-foreground">
        A sitemap is the list of pages you give to search engines. Checking can take up to a minute.
      </p>
      <Failure data={check.data} error={check.error} />
      {report ? (
        <>
          <Card title={report.found ? `Sitemap found: ${report.totalUrls} pages` : "No sitemap"}>
            <Problems list={report.problems} />
            {report.found && report.problems.length === 0 ? <p>No problems in what we checked.</p> : null}
            {report.partial ? (
              <p className="text-muted-foreground">Your sitemap is large, so we read only part of it.</p>
            ) : null}
          </Card>
          {report.files.length > 0 ? (
            <Card title="Files">
              <ul className="space-y-3">
                {report.files.map((file) => (
                  <li key={file.url}>
                    <p className="break-all font-medium">{file.url}</p>
                    <p className="text-muted-foreground">
                      {file.kind === "urlset"
                        ? `${file.count} pages`
                        : file.kind === "sitemapindex"
                          ? `An index of ${file.count} sitemaps`
                          : "Could not be read"}
                    </p>
                    <Problems list={file.problems} />
                  </li>
                ))}
              </ul>
            </Card>
          ) : null}
          {report.sample.length > 0 ? (
            <Card title={`We opened ${report.sample.length} of the pages`}>
              {bad.length === 0 ? <p>All of them open and can be shown in Google.</p> : null}
              <ul className="space-y-2">
                {bad.map((item) => (
                  <li key={item.url}>
                    <p className="break-all font-medium">{item.url}</p>
                    <p>{item.problem}</p>
                  </li>
                ))}
              </ul>
            </Card>
          ) : null}
        </>
      ) : null}
      <Card title="Make a sitemap">
        <p className="text-muted-foreground">
          We use your last website check of this address, or visit up to 100 pages now. Put the file at the top of
          your site, as /sitemap.xml.
        </p>
        <Btn pending={make.isPending} disabled={!url.trim()} onClick={() => make.mutate(url.trim())}>
          Make sitemap.xml
        </Btn>
        <Failure data={make.data} error={make.error} />
        {made ? (
          <>
            <p role="status">
              {made.count} pages. {made.note}
            </p>
            <div className="flex flex-wrap gap-2">
              <Btn
                size="sm"
                variant="primary"
                icon={<DownloadSimpleIcon aria-hidden />}
                onClick={() => downloadFile(made.xml, "sitemap.xml", "application/xml")}
              >
                Download sitemap.xml
              </Btn>
              <CopyButton value={made.xml} />
            </div>
          </>
        ) : null}
      </Card>
    </>
  );
}
