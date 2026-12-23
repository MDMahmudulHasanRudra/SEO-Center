import { useState } from "react";
import { DownloadSimpleIcon, FlaskIcon } from "@phosphor-icons/react";
import { useMutation } from "@tanstack/react-query";
import { Btn, CopyButton, Notice } from "@/client/components/optic";
import { downloadFile } from "@/client/lib/download";
import { draftLlms } from "@/api/tools-site";
import { areaClass, Card, Failure, SiteForm } from "@/client/features/tools/SiteForm";
import type { ToolProps } from "@/client/features/tools";

export function LlmsTxt({ projectId, url, setUrl }: ToolProps) {
  const [text, setText] = useState("");
  const make = useMutation({
    mutationFn: (address: string) => draftLlms({ projectId, url: address }),
    onSuccess: (data) => {
      if (data.ok) setText(data.text);
    },
  });
  const draft = make.data?.ok ? make.data : null;
  return (
    <>
      <Notice icon={FlaskIcon} title="Experimental.">
        llms.txt is a proposed file that describes your site to AI tools. Few of them say they read it, and it will
        not improve your Google ranking.
      </Notice>
      <SiteForm url={url} setUrl={setUrl} pending={make.isPending} onSubmit={make.mutate} button="Make draft" label="Website address" />
      <Failure data={make.data} error={make.error} />
      {draft ? (
        <Card title="Your llms.txt">
          <p>
            Made from your home page and {draft.pages} pages it links to. Read it and change anything that is wrong,
            then put it at the top of your site, as /llms.txt.
          </p>
          {draft.exists ? <p>Your site already has an llms.txt. Keep it unless this one is better.</p> : null}
          <textarea className={areaClass} rows={18} aria-label="llms.txt" value={text} onChange={(e) => setText(e.target.value)} />
          <div className="flex flex-wrap gap-2">
            <CopyButton value={text} />
            <Btn size="sm" icon={<DownloadSimpleIcon aria-hidden />} onClick={() => downloadFile(text, "llms.txt", "text/plain")}>
              Download
            </Btn>
          </div>
        </Card>
      ) : null}
    </>
  );
}
