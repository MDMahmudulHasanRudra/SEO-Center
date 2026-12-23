import { useId } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { importPlannerFile } from "@/api/keywordIdeas";
import { Panel, PanelHead, Spinner } from "@/client/components/optic";

const MAX_BYTES = 2_800_000;

// The file goes up as bytes: the server tells UTF-16 from UTF-8.
async function toBase64(file: File) {
  const bytes = new Uint8Array(await file.arrayBuffer());
  let text = "";
  for (let i = 0; i < bytes.length; i += 0x8000)
    text += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
  return btoa(text);
}

export function PlannerImport({
  projectId,
  locationCode,
  languageCode,
}: {
  projectId: string;
  locationCode: number;
  languageCode: string;
}) {
  const queryClient = useQueryClient();
  const id = useId();
  const upload = useMutation({
    mutationFn: async (file: File) => {
      if (file.size > MAX_BYTES)
        return { ok: false, message: "That file is over 2.8 MB. Split it up." };
      return importPlannerFile({
        projectId,
        file: await toBase64(file),
        locationCode,
        languageCode,
      });
    },
    onSuccess: (result) => {
      if (!result.ok) return;
      toast.success("Keywords imported");
      void queryClient.invalidateQueries({
        queryKey: ["savedKeywords", projectId],
      });
    },
  });

  return (
    <Panel labelledBy={`${id}-title`}>
      <PanelHead id={`${id}-title`} title="Have Keyword Planner numbers?" />
      <div className="grid gap-3 px-5 pt-1 pb-5 text-[13px]">
        <p className="text-[var(--o-ink-2)]">
          Google Ads shows monthly search numbers for free. In Google Ads open
          Tools, then Keyword Planner, download the keyword ideas as a .csv file
          (with Google Ads in English) and choose it here. The keywords and their
          numbers go to Saved keywords, for the country and language above.
        </p>
        <label className="grid gap-1.5" htmlFor={id}>
          Keyword Planner CSV file
          <input
            id={id}
            type="file"
            className="o-file"
            accept=".csv,.tsv,.txt,text/csv"
            disabled={upload.isPending}
            onChange={(event) => {
              const file = event.target.files?.[0];
              event.target.value = "";
              if (file) upload.mutate(file);
            }}
          />
        </label>
        <p role="status">
          {upload.isPending ? (
            <>
              <Spinner size="xs" /> Importing
            </>
          ) : upload.isError ? (
            "The import didn't finish. Try again."
          ) : (
            upload.data?.message
          )}
        </p>
      </div>
    </Panel>
  );
}
