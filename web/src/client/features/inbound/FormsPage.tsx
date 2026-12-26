import { useState, type ReactNode } from "react";
import { Link } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  getForms,
  saveForms,
  testForms,
  type Forms,
  type FormSettings,
} from "@/api/forms";
import {
  Btn,
  CopyButton,
  PageFrame,
  Panel,
  PanelHead,
  SectionMessage,
  Seg,
  SkeletonRows,
  Switch,
} from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";
import { formatTime } from "@/client/lib/relative-time";

export function FormsPage({ projectId }: { projectId: string }) {
  const query = useQuery({
    queryKey: ["forms", projectId],
    queryFn: () => getForms({ projectId }),
  });
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="Let visitors of your website become customers."
        />
      }
    >
      {query.data ? (
        <Editor projectId={projectId} data={query.data} />
      ) : (
        <Panel>
          {query.isError ? (
            <SectionMessage
              tone="bad"
              title="Your forms didn't load"
              actions={
                <Btn onClick={() => void query.refetch()}>Try again</Btn>
              }
            />
          ) : (
            <SkeletonRows label="Loading your forms" />
          )}
        </Panel>
      )}
    </PageFrame>
  );
}

const Body = ({ children }: { children: ReactNode }) => (
  <div className="flex flex-col gap-3 p-5">{children}</div>
);

function Text({
  label,
  value,
  placeholder,
  disabled,
  onChange,
}: {
  label: string;
  value: string;
  placeholder?: string;
  disabled: boolean;
  onChange: (value: string) => void;
}) {
  return (
    <label className="flex flex-col gap-1">
      {label}
      <input
        className="o-input w-full"
        value={value}
        placeholder={placeholder}
        disabled={disabled}
        onChange={(e) => onChange(e.target.value)}
      />
    </label>
  );
}

function Editor({ projectId, data }: { projectId: string; data: Forms }) {
  const client = useQueryClient();
  const [s, setSettings] = useState<FormSettings>(data.settings);
  const [domains, setDomains] = useState(data.settings.domains.join("\n"));
  const set = (change: Partial<FormSettings>) =>
    setSettings((old) => ({ ...old, ...change }));
  const locked = !data.canEdit;
  const words = data.defaults[s.language];
  const refresh = () =>
    client.invalidateQueries({ queryKey: ["forms", projectId] });
  const save = useMutation({
    mutationFn: (enabled: boolean) =>
      saveForms({
        projectId,
        enabled,
        settings: { ...s, domains: domains.split(/[\s,]+/).filter(Boolean) },
      }),
    onSuccess: async (result) => {
      if (!result.ok) return void toast.error(result.message);
      toast.success(result.message);
      await refresh();
    },
    onError: () => toast.error("That couldn't be saved. Try again."),
  });
  const test = useMutation({
    mutationFn: () => testForms({ projectId }),
    onSuccess: async (result) => {
      (result.ok ? toast.success : toast.message)(result.message);
      await refresh();
    },
    onError: () => toast.error("The test couldn't be sent."),
  });

  const base = data.address ?? window.location.origin;
  const page = data.key ? `${base}/f/${data.key}` : "";
  const button = `<script src="${page}/widget.js" async></script>`;
  const inline = `<script src="${page}/widget.js" data-inline async></script>`;

  return (
    <>
      <Panel>
        <PanelHead
          title={data.enabled ? "Your form is on" : "Your form is off"}
          actions={
            <Btn
              variant={data.enabled ? "secondary" : "primary"}
              disabled={locked}
              pending={save.isPending}
              onClick={() => save.mutate(!data.enabled)}
            >
              {data.enabled ? "Switch off" : "Switch on"}
            </Btn>
          }
        />
        <Body>
          <p>
            {locked
              ? "Only an owner or admin of your team can change this."
              : "Everybody who sends it appears under Customers, and you are told."}
          </p>
        </Body>
      </Panel>

      <div className="grid gap-4 lg:grid-cols-2">
        <Panel>
          <PanelHead title="What it says" />
          <Body>
            <Seg
              label="Language of the form"
              value={s.language}
              onChange={(language) => set({ language })}
              options={[
                { value: "en", label: "English" },
                { value: "bn", label: "বাংলা" },
              ]}
            />
            <p>Leave a box empty to use the text shown in grey.</p>
            {(
              [
                ["title", "Heading"],
                ["intro", "Sentence under the heading"],
                ["button", "Button"],
                ["consent", "Agreement next to the tick box"],
                ["thanks", "Thank you message"],
              ] as const
            ).map(([key, label]) => (
              <Text
                key={key}
                label={label}
                value={s[key]}
                placeholder={words[key]}
                disabled={locked}
                onChange={(value) => set({ [key]: value })}
              />
            ))}
            <label className="flex items-center gap-2">
              Colour
              <input
                type="color"
                value={s.color}
                disabled={locked}
                onChange={(e) => set({ color: e.target.value })}
              />
            </label>
            {(
              [
                ["contact", "Contact form"],
                ["check", "Free website check"],
              ] as const
            ).map(([key, label]) => (
              <label key={key} className="flex items-center gap-2">
                <Switch
                  aria-label={label}
                  checked={s[key]}
                  disabled={locked}
                  onCheckedChange={(on) => set({ [key]: on })}
                />
                {label}
              </label>
            ))}
            <Text
              label="WhatsApp button: your number (optional)"
              value={s.whatsapp}
              placeholder="+8801712345678"
              disabled={locked}
              onChange={(whatsapp) => set({ whatsapp })}
            />
            <Text
              label="Call button: your number (optional)"
              value={s.phone}
              placeholder="+8801712345678"
              disabled={locked}
              onChange={(phone) => set({ phone })}
            />
            <label className="flex flex-col gap-1">
              Other websites that may show the form, one per line
              {data.domain ? ` (${data.domain} already may)` : ""}
              <textarea
                className="o-input w-full"
                rows={2}
                value={domains}
                disabled={locked}
                onChange={(e) => setDomains(e.target.value)}
              />
            </label>
            <div>
              <Btn
                variant={data.enabled ? "primary" : "secondary"}
                disabled={locked}
                pending={save.isPending}
                onClick={() => save.mutate(data.enabled)}
              >
                Save
              </Btn>
            </div>
          </Body>
        </Panel>
        <Preview s={s} words={words} />
      </div>

      {data.enabled && data.key && (
        <Panel>
          <PanelHead title="Put it on your website" />
          <Body>
            {!base.startsWith("https://") && (
              <p role="alert">
                This SEO Center address does not start with https, so other
                websites cannot load the form. Set the public address first.
              </p>
            )}
            <Code label="A contact button in the corner" text={button} />
            <Code label="The form inside a page" text={inline} />
            <Code label="Or link straight to the form" text={page} />
            <p>
              <b>WordPress:</b> edit the page, add a “Custom HTML” block, paste,
              and update. For the button on every page, paste it into the footer
              with a header and footer code plugin.
            </p>
            <p>
              <b>Shopify:</b> Online Store, Themes, Edit code, theme.liquid.
              Paste just before {"</body>"} and save.
            </p>
            <p>
              <b>Any other website:</b> paste just before {"</body>"}.
            </p>
            <div className="flex flex-wrap gap-2">
              <a
                className="o-btn o-btn-secondary"
                href={page}
                target="_blank"
                rel="noreferrer"
              >
                Open the form
              </a>
              <Btn pending={test.isPending} onClick={() => test.mutate()}>
                Send me a test
              </Btn>
            </div>
          </Body>
        </Panel>
      )}

      <Panel>
        <PanelHead title="Last enquiries" />
        {data.entries.length === 0 ? (
          <SectionMessage title="Nobody has written yet">
            When somebody sends your form, it shows here.
          </SectionMessage>
        ) : (
          <ul className="flex flex-col gap-3 p-5">
            {data.entries.map((e) => (
              <li key={e.id} className="break-words">
                <b>{e.name || e.website}</b> · {e.contact} ·{" "}
                {formatTime(e.at)}
                {e.kind === "check" && " · asked for a website check"}
                {e.kind === "test" && " · test"}
                {e.website && e.name && <div>{e.website}</div>}
                {e.message && (
                  <div className="whitespace-pre-wrap">{e.message}</div>
                )}
                {e.leadId && (
                  <Link
                    to="/p/$projectId/customers"
                    params={{ projectId }}
                    search={{ lead: e.leadId } as never}
                    className="underline"
                  >
                    See this customer
                  </Link>
                )}
              </li>
            ))}
          </ul>
        )}
      </Panel>
    </>
  );
}

function Code({ label, text }: { label: string; text: string }) {
  return (
    <div className="flex flex-col gap-1">
      <span>{label}</span>
      <code className="break-all">{text}</code>
      <div>
        <CopyButton value={text} label="Copy" />
      </div>
    </div>
  );
}

/** How the form will look, from the choices on screen, before they are saved. */
function Preview({
  s,
  words,
}: {
  s: FormSettings;
  words: Record<string, string>;
}) {
  const text = (key: "title" | "intro" | "button" | "consent") =>
    s[key].trim() || words[key];
  const box = (label: string) => (
    <div key={label}>
      {label}
      <div className="mt-1 h-9 rounded-lg border border-[#bbb]" />
    </div>
  );
  const pill = "rounded-full px-4 py-2 text-white";
  return (
    <Panel>
      <PanelHead title="Preview" />
      <Body>
        <div
          aria-label="Preview of the form"
          lang={s.language}
          className="flex max-w-[420px] flex-col gap-2 rounded-[14px] border border-[#ddd] bg-white p-4 text-[#111]"
        >
          <b className="text-lg">
            {s.contact ? text("title") : words.tabCheck}
          </b>
          <span>{text("intro")}</span>
          {(s.contact
            ? [words.name, words.contact, words.message, words.website]
            : [words.site, words.email]
          ).map(box)}
          <span className="text-xs">☐ {text("consent")}</span>
          <span className={`${pill} self-start`} style={{ background: s.color }}>
            {s.contact ? text("button") : words.checkButton}
          </span>
        </div>
        <div className="flex flex-wrap gap-2">
          {[s.whatsapp && "WhatsApp", s.phone && words.call, words.open]
            .filter(Boolean)
            .map((label) => (
              <span
                key={label as string}
                className={pill}
                style={{ background: s.color }}
              >
                {label}
              </span>
            ))}
        </div>
      </Body>
    </Panel>
  );
}
