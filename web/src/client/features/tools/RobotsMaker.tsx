import { useState } from "react";
import { CopyButton } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { codeClass, Field, Warnings } from "@/client/features/tools/fields";
import { makeRobots } from "@/client/features/tools/makers";

export function RobotsMaker() {
  const [block, setBlock] = useState("");
  const [allow, setAllow] = useState("");
  const [blockAi, setBlockAi] = useState(false);
  const [sitemap, setSitemap] = useState("");
  const { text, warnings } = makeRobots({ block, allow, blockAi, sitemap });
  return (
    <>
      <Section title="What should be left alone?" description="Leave everything empty to let search engines read the whole site.">
        <div className="flex flex-col gap-3">
          <Field
            label="Folders or pages to block, one per line"
            rows={4}
            value={block}
            onChange={setBlock}
            placeholder={"/admin\n/cart"}
          />
          <Field
            label="Allow these even inside a blocked folder (optional)"
            rows={2}
            value={allow}
            onChange={setAllow}
          />
          <label className="flex items-start gap-2 text-sm">
            <input type="checkbox" className="mt-1" checked={blockAi} onChange={(e) => setBlockAi(e.target.checked)} />
            Ask AI companies not to train on my pages
          </label>
          <Field
            label="Sitemap address (optional)"
            value={sitemap}
            onChange={setSitemap}
            placeholder="https://example.com/sitemap.xml"
          />
        </div>
      </Section>
      <Section
        title="Your robots.txt"
        description="Save it as robots.txt in your website's top folder. It is a request: it does not lock anything."
        actions={<CopyButton value={text} label="Copy file" />}
      >
        <pre className={codeClass}>{text}</pre>
        <Warnings list={warnings} />
      </Section>
    </>
  );
}
