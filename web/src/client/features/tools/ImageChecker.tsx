import { useMutation } from "@tanstack/react-query";
import { checkImages, type ImageRow } from "@/api/tools-make";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

const size = (bytes: number | null) =>
  bytes === null ? "size unknown" : `${Math.max(1, Math.round(bytes / 1000))} KB`;

const problems = (image: ImageRow) =>
  [
    image.alt === null && "No description (alt text)",
    image.big && "Large file: make it smaller",
    image.oldFormat && "Old format: WebP or AVIF is usually smaller",
  ].filter((p): p is string => !!p);

export function ImageChecker({ projectId, url, setUrl }: ToolProps) {
  const check = useMutation({
    mutationFn: (address: string) => checkImages({ projectId, url: address }),
  });
  const data = check.data?.ok && !check.isPending ? check.data : null;
  // Pictures that need work come first.
  const images = data ? [...data.images].sort((a, b) => problems(b).length - problems(a).length) : [];
  const text = images
    .map((i) => [i.url, i.format ?? "unknown type", size(i.bytes), problems(i).join("; ") || "fine"].join("\t"))
    .join("\n");
  return (
    <>
      <UrlForm url={url} setUrl={setUrl} onCheck={check.mutate} pending={check.isPending} button="Check images" />
      <ToolStatus pending={check.isPending} error={check.error} answer={check.data} working="Looking at the pictures…" />
      {data ? (
        <Section
          title={`${data.total} ${data.total === 1 ? "picture" : "pictures"}, ${images.filter((i) => problems(i).length).length} to fix`}
          description={`${data.total > images.length ? `The first ${images.length} were checked. ` : ""}Pictures added by scripts or set as backgrounds are not seen.`}
          actions={images.length ? <CopyButton value={text} label="Copy list" /> : null}
        >
          {images.length === 0 ? (
            <p className="text-sm">No pictures found in this page's code.</p>
          ) : (
            <ul className="space-y-3 text-sm">
              {images.map((image) => (
                <li key={image.url} className="min-w-0">
                  <a className="break-all underline" href={image.url} target="_blank" rel="noreferrer noopener">
                    {image.url}
                  </a>
                  <p className="text-muted-foreground">
                    {image.format ?? "unknown type"}, {size(image.bytes)}
                    {image.alt ? `, described as “${image.alt}”` : image.alt === "" ? ", marked as decoration" : ""}
                  </p>
                  <p className={problems(image).length ? "text-destructive" : "text-success"}>
                    {problems(image).join(". ") || "Fine"}
                  </p>
                </li>
              ))}
            </ul>
          )}
        </Section>
      ) : null}
    </>
  );
}
