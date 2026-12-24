import { useState, type ReactNode } from "react";
import { useMutation } from "@tanstack/react-query";
import { previewPage, type PagePreview } from "@/api/tools-page";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import type { ToolProps } from "@/client/features/tools";
import { Mark, ToolStatus, UrlForm } from "@/client/features/tools/UrlForm";

export function Preview({ projectId, url, setUrl }: ToolProps) {
  const read = useMutation({
    mutationFn: (address: string) =>
      previewPage({ projectId, url: address }),
  });
  return (
    <>
      <UrlForm
        url={url}
        setUrl={setUrl}
        onCheck={read.mutate}
        pending={read.isPending}
        button="Show preview"
      />
      <ToolStatus
        pending={read.isPending}
        error={read.error}
        answer={read.data}
        working="Reading the page…"
      />
      {/* Keyed so a new page starts with its own words in the boxes. */}
      {read.data?.ok && !read.isPending ? (
        <Editor key={read.submittedAt} page={read.data} />
      ) : null}
    </>
  );
}

let canvas: CanvasRenderingContext2D | null = null;

/** How wide Google would draw the text, about. Null where the browser can't measure. */
export function pixels(text: string, size: number) {
  canvas ??= document.createElement("canvas").getContext("2d");
  if (!canvas) return null;
  canvas.font = `${size}px Arial, sans-serif`;
  return Math.round(canvas.measureText(text).width);
}

/** Cuts text where it stops fitting, the way Google does. The widths are the trade's rule of thumb. */
export function cut(text: string, size: number, max: number) {
  canvas ??= document.createElement("canvas").getContext("2d");
  if (!canvas) return { text, cut: false };
  canvas.font = `${size}px Arial, sans-serif`;
  if (canvas.measureText(text).width <= max) return { text, cut: false };
  let end = text.length;
  while (end > 0 && canvas.measureText(`${text.slice(0, end)} …`).width > max)
    end -= 1;
  const short = text.slice(0, end).replace(/\s+\S*$/, "");
  return { text: `${short || text.slice(0, end)} …`, cut: true };
}

const escape = (text: string) =>
  text.replace(
    /[&<>"]/g,
    (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c] ?? c,
  );

function tags(title: string, description: string, url: string, image: string) {
  const meta = (kind: string, name: string, value: string) =>
    `<meta ${kind}="${name}" content="${escape(value)}">`;
  return [
    `<title>${escape(title)}</title>`,
    meta("name", "description", description),
    meta("property", "og:type", "website"),
    meta("property", "og:title", title),
    meta("property", "og:description", description),
    meta("property", "og:url", url),
    ...(image ? [meta("property", "og:image", image)] : []),
    meta("name", "twitter:card", image ? "summary_large_image" : "summary"),
  ].join("\n");
}

function Editor({ page }: { page: PagePreview }) {
  const [title, setTitle] = useState(page.title);
  const [description, setDescription] = useState(page.description);
  const [image, setImage] = useState(page.image);
  // Until edited, sharing shows the page's own sharing tags where it has them.
  const shareTitle =
    title === page.title ? page.ogTitle || title : title;
  const shareDescription =
    description === page.description
      ? page.ogDescription || description
      : description;
  const host = new URL(page.url).hostname;
  const code = tags(title, description, page.url, image);

  return (
    <>
      <Section
        title="Edit and see"
        description="Nothing on your site changes here. Copy the tags when you are happy."
      >
        <div className="flex flex-col gap-3 text-sm">
          <Field
            label="Title"
            value={title}
            onChange={setTitle}
            note={
              cut(title, 20, 580).cut
                ? "Google may cut this off."
                : `${title.length} characters`
            }
          />
          <Field
            label="Description"
            value={description}
            onChange={setDescription}
            rows={3}
            note={
              cut(description, 14, 920).cut
                ? "Google may cut this off."
                : cut(description, 14, 680).cut
                  ? "May be cut off on phones."
                  : `${description.length} characters`
            }
          />
          <Field label="Picture address" value={image} onChange={setImage} />
        </div>
        <PictureNotes page={page} image={image} />
      </Section>
      <Section
        title="Google"
        description="An estimate. Google sometimes writes its own title or description."
      >
        <div className="grid gap-4 lg:grid-cols-2">
          <Google
            name="On a computer"
            url={page.url}
            title={cut(title || "(no title)", 20, 580).text}
            description={cut(description, 14, 920).text}
            width="max-w-[600px]"
          />
          <Google
            name="On a phone"
            url={page.url}
            title={cut(title || "(no title)", 20, 580).text}
            description={cut(description, 14, 680).text}
            width="max-w-[360px]"
          />
        </div>
      </Section>
      <Section title="When someone shares the link">
        <div className="grid gap-4 lg:grid-cols-3">
          <Shared name="Facebook and WhatsApp" image={image}>
            <p className="text-xs uppercase text-neutral-500">{host}</p>
            <p className="line-clamp-2 font-semibold">{shareTitle}</p>
            <p className="line-clamp-2 text-neutral-600">{shareDescription}</p>
          </Shared>
          <Shared name="X" image={image}>
            <p className="line-clamp-1 font-semibold">{shareTitle}</p>
            <p className="line-clamp-2 text-neutral-600">{shareDescription}</p>
            <p className="text-xs text-neutral-500">{host}</p>
          </Shared>
          <Shared name="LinkedIn" image={image}>
            <p className="line-clamp-2 font-semibold">{shareTitle}</p>
            <p className="text-xs text-neutral-500">{host}</p>
          </Shared>
        </div>
      </Section>
      <Section
        title="Tags to paste"
        description="Put these in the page's head, replacing any it already has. In WordPress, an SEO plugin has boxes for the same things."
        actions={<CopyButton value={code} label="Copy tags" />}
      >
        <pre className="text-xs break-all whitespace-pre-wrap">{code}</pre>
      </Section>
    </>
  );
}

function Field({
  label,
  value,
  onChange,
  note,
  rows,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  note?: string;
  rows?: number;
}) {
  return (
    <label className="flex flex-col gap-1">
      {label}
      {rows ? (
        <textarea
          className="o-input w-full"
          style={{ height: "auto" }}
          rows={rows}
          value={value}
          onChange={(event) => onChange(event.target.value)}
        />
      ) : (
        <input
          className="o-input w-full"
          value={value}
          onChange={(event) => onChange(event.target.value)}
        />
      )}
      {note ? <span className="text-muted-foreground">{note}</span> : null}
    </label>
  );
}

function PictureNotes({ page, image }: { page: PagePreview; image: string }) {
  const notes: string[] = [];
  const picture = image === page.image ? page.picture : null;
  if (!image)
    notes.push(
      "No sharing picture is set. Use one about 1200 × 630 pixels so shared links stand out.",
    );
  if (picture && !picture.works)
    notes.push("The picture address doesn't load.");
  if (picture?.width && picture.height) {
    if (picture.width < 600 || picture.height < 315)
      notes.push(
        `The picture is small (${picture.width} × ${picture.height}). Use about 1200 × 630.`,
      );
  }
  if (picture?.bytes && picture.bytes > 8_000_000)
    notes.push("The picture is over 8 MB, too big for Facebook.");
  return notes.map((note) => (
    <p key={note} className="mt-3 flex gap-2 text-sm">
      <Mark kind="warning" />
      {note}
    </p>
  ));
}

// The mock-ups keep the colours of the sites they copy, in light and dark.
export function Google({
  name,
  url,
  title,
  description,
  width,
}: {
  name: string;
  url: string;
  title: string;
  description: string;
  width: string;
}) {
  const { hostname, pathname } = new URL(url);
  return (
    <figure className="min-w-0">
      <figcaption className="mb-1 text-sm font-medium">{name}</figcaption>
      <div
        className={`rounded-lg bg-white p-3 font-[Arial,sans-serif] break-words ${width}`}
      >
        <p className="truncate text-xs text-[#4d5156]">
          {hostname}
          {pathname === "/" ? "" : pathname.replaceAll("/", " › ")}
        </p>
        <p className="text-xl text-[#1a0dab]">{title}</p>
        <p className="text-sm text-[#4d5156]">{description}</p>
      </div>
    </figure>
  );
}

function Shared({
  name,
  image,
  children,
}: {
  name: string;
  image: string;
  children: ReactNode;
}) {
  const [broken, setBroken] = useState("");
  return (
    <figure className="min-w-0">
      <figcaption className="mb-1 text-sm font-medium">{name}</figcaption>
      <div className="overflow-hidden rounded-lg border bg-white text-sm break-words text-neutral-900">
        {image && broken !== image ? (
          <img
            src={image}
            alt=""
            referrerPolicy="no-referrer"
            className="aspect-[1.91/1] w-full object-cover"
            onError={() => setBroken(image)}
          />
        ) : (
          <div className="grid aspect-[1.91/1] place-items-center bg-neutral-200 text-neutral-500">
            No picture
          </div>
        )}
        <div className="p-3">{children}</div>
      </div>
    </figure>
  );
}
