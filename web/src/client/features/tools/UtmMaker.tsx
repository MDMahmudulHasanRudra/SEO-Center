import { useState } from "react";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { codeClass, Field } from "@/client/features/tools/fields";
import { makeUtm } from "@/client/features/tools/makers";

const boxes = [
  ["source", "Where the link will be (source)", "facebook"],
  ["medium", "What kind of link it is (medium)", "social"],
  ["campaign", "Campaign name", "eid_sale"],
  ["term", "Search word (optional, for ads)", ""],
  ["content", "Which version (optional)", ""],
] as const;

export function UtmMaker({ url, setUrl }: { url: string; setUrl: (url: string) => void }) {
  const [fields, setFields] = useState<Record<string, string>>({});
  const ready = fields.source?.trim() && fields.campaign?.trim();
  const link = ready ? makeUtm(url, fields) : null;
  return (
    <>
      <Section title="Your link" description="Lets your visitor statistics show which post, email or advert people came from.">
        <div className="flex flex-col gap-3">
          <Field label="Page address" value={url} onChange={setUrl} />
          {boxes.map(([name, label, example]) => (
            <Field
              key={name}
              label={label}
              placeholder={example}
              value={fields[name] ?? ""}
              onChange={(value) => setFields((f) => ({ ...f, [name]: value }))}
            />
          ))}
        </div>
      </Section>
      <Section
        title="Link to share"
        description="Written in small letters, with _ for spaces, so the same name is always counted together."
        actions={link ? <CopyButton value={link} label="Copy link" /> : null}
      >
        {link ? (
          <p className={codeClass}>{link}</p>
        ) : (
          <p className="text-sm text-muted-foreground">
            {ready ? "Type a full page address, such as example.com/page." : "Fill in the address, source and campaign name."}
          </p>
        )}
      </Section>
    </>
  );
}
