import { useState } from "react";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { Field } from "@/client/features/tools/fields";
import { suggestTitles } from "@/client/features/tools/makers";
import { cut, Google, pixels } from "@/client/features/tools/Preview";

export function TitleMaker({ url }: { url: string }) {
  const [topic, setTopic] = useState("");
  const [brand, setBrand] = useState("");
  const [special, setSpecial] = useState("");
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const ideas = suggestTitles(topic, brand, special);
  let address = "https://example.com";
  try {
    if (url.trim())
      address = new URL(/^https?:\/\//i.test(url) ? url : `https://${url}`).href;
  } catch {
    /* half typed: keep the example */
  }
  const note = (text: string, size: number, max: number) => {
    const wide = pixels(text, size);
    if (!text) return undefined;
    if (wide === null) return `${text.length} characters`;
    return `About ${wide} of ${max} pixels${wide > max ? ": Google may cut it off." : "."}`;
  };
  return (
    <>
      <Section title="What is the page about?">
        <div className="flex flex-col gap-3">
          <Field
            label="Words people would search for"
            value={topic}
            onChange={setTopic}
            placeholder="handmade leather bags"
          />
          <Field label="Business name (optional)" value={brand} onChange={setBrand} />
          <Field
            label="What makes you a good choice (optional)"
            value={special}
            onChange={setSpecial}
            placeholder="Free delivery"
          />
          {ideas.titles.length > 0 ? (
            <Ideas name="Title ideas" list={ideas.titles} use={setTitle} />
          ) : null}
          {ideas.descriptions.length > 0 ? (
            <Ideas name="Description ideas" list={ideas.descriptions} use={setDescription} />
          ) : null}
        </div>
      </Section>
      <Section title="Your title and description" description="Pick an idea above or write your own.">
        <div className="flex flex-col gap-3">
          <Field label="Title" value={title} onChange={setTitle} note={note(title, 20, 580)} />
          <Field
            label="Description"
            rows={3}
            value={description}
            onChange={setDescription}
            note={note(description, 14, 920)}
          />
          <div className="flex flex-wrap gap-2">
            <CopyButton value={title} label="Copy title" />
            <CopyButton value={description} label="Copy description" />
          </div>
        </div>
      </Section>
      {title || description ? (
        <Section title="How it may look in Google" description="An estimate. Google sometimes writes its own.">
          <div className="grid gap-4 lg:grid-cols-2">
            <Google
              name="On a computer"
              url={address}
              title={cut(title || "(no title)", 20, 580).text}
              description={cut(description, 14, 920).text}
              width="max-w-[600px]"
            />
            <Google
              name="On a phone"
              url={address}
              title={cut(title || "(no title)", 20, 580).text}
              description={cut(description, 14, 680).text}
              width="max-w-[360px]"
            />
          </div>
        </Section>
      ) : null}
    </>
  );
}

function Ideas({ name, list, use }: { name: string; list: string[]; use: (text: string) => void }) {
  return (
    <div className="text-sm">
      <p className="font-medium">{name}</p>
      <ul>
        {list.map((idea) => (
          <li key={idea}>
            <button
              type="button"
              className="w-full rounded-lg px-3 py-2 text-left hover:bg-foreground/5"
              onClick={() => use(idea)}
            >
              {idea} <span className="underline">Use this</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
