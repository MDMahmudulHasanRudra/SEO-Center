import { useState } from "react";
import { CopyButton, Seg } from "@/client/components/optic";
import { Section } from "@/client/features/settings/optic/layout";
import { codeClass, Field, Warnings } from "@/client/features/tools/fields";
import { makeRedirects, type Server } from "@/client/features/tools/makers";

const where = {
  apache: "Paste at the top of the .htaccess file in your website's main folder. Back it up first.",
  nginx: "Paste inside the server { } block of your site's settings, then reload nginx.",
  cloudflare: "Save as a .csv file, then in Cloudflare open Bulk redirects, import it and add a rule that uses the list.",
};

export function RedirectMaker() {
  const [list, setList] = useState("");
  const [server, setServer] = useState<Server>("apache");
  const [site, setSite] = useState("");
  const { text, warnings } = makeRedirects(list, server, site);
  return (
    <>
      <Section title="Old and new addresses" description="Permanent (301) redirects, for pages that have moved for good.">
        <div className="flex flex-col gap-3">
          <Field
            label="One per line: old address, a space, new address"
            rows={6}
            value={list}
            onChange={setList}
            placeholder={"/old-page /new-page\n/shop.php?id=3 /shop/red-shoes"}
          />
          <Seg
            label="Where is your website?"
            value={server}
            onChange={setServer}
            block
            options={[
              { value: "apache", label: "Apache" },
              { value: "nginx", label: "Nginx" },
              { value: "cloudflare", label: "Cloudflare" },
            ]}
          />
          {server === "cloudflare" ? (
            <Field label="Your website name" value={site} onChange={setSite} placeholder="example.com" />
          ) : null}
        </div>
      </Section>
      <Section
        title="Rules to paste"
        description={where[server]}
        actions={text ? <CopyButton value={text} label="Copy rules" /> : null}
      >
        {text ? (
          <pre className={codeClass}>{text}</pre>
        ) : (
          <p className="text-sm text-muted-foreground">Type the addresses above and the rules appear here.</p>
        )}
        <Warnings list={warnings} />
      </Section>
    </>
  );
}
