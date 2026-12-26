import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { CheckCircleIcon, WarningIcon } from "@phosphor-icons/react";
import {
  quickConnect,
  saveIntegration,
  type Integration,
} from "@/api/integrations";
import { Btn, CopyButton, Notice, Panel } from "@/client/components/optic";
import { SafeExternalLink } from "@/client/components/SafeExternalLink";
import { Input } from "@/client/components/ui/input";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { refreshAfterChange } from "./connect";
import { readGoogleFile } from "./googleFile";

type Result = {
  ok: boolean;
  message: string;
  fix?: string | null;
  choices?: { id: string; label: string; replaces: boolean }[];
  item?: Integration;
  missing?: string[];
};

const bad = (message: string): Result => ({ ok: false, message });

/** One box for any key, or Google's JSON file where this team may set that up. */
export function QuickConnect({ googleFile }: { googleFile: boolean }) {
  const client = useQueryClient();
  const [text, setText] = useState("");
  const [result, setResult] = useState<Result | null>(null);
  const send = useMutation({
    mutationFn: async (input: {
      text: string;
      choice?: string;
    }): Promise<Result> => {
      const google = readGoogleFile(input.text, window.location.origin);
      if (!google) return quickConnect(input);
      if ("error" in google) return bad(google.error ?? "");
      const saved = await saveIntegration({
        id: "google-signin",
        values: google.values,
      });
      return { ...saved, missing: saved.item ? google.missing : [] };
    },
    onSuccess: (answer) => {
      setResult(answer);
      if (!answer.item) return;
      setText("");
      void refreshAfterChange(client, answer.item);
    },
    onError: (error) => setResult(bad(getStandardErrorMessage(error))),
  });
  const submit = (value: string, choice?: string) => {
    if (value.trim() && !send.isPending) send.mutate({ text: value, choice });
  };
  const readFile = (file: File | undefined) => {
    if (!file || !googleFile) return;
    if (file.size > 20_000) return setResult(bad("That file is too big."));
    void file.text().then((content) => {
      setText("");
      if (!content.trim().startsWith("{"))
        return setResult(
          bad("Only Google's client_secret JSON file can be dropped here."),
        );
      submit(content);
    });
  };

  return (
    <div
      onDragOver={(event) => event.preventDefault()}
      onDrop={(event) => {
        event.preventDefault();
        readFile(event.dataTransfer.files[0]);
      }}
    >
      <Panel className="space-y-3 p-4">
        <div>
          <h2 className="text-base font-semibold">Quick connect</h2>
          <p className="text-muted-foreground">
            Paste any key or webhook address
            {googleFile
              ? ", or drop Google's client_secret file here"
              : ""}
            . We work out what it is, test it and save it. You can also paste it into the assistant, or ask it “what is left to connect”.
          </p>
        </div>
        <form
          className="flex flex-wrap gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            submit(text);
          }}
        >
          <Input
            type="password"
            autoComplete="new-password"
            spellCheck={false}
            aria-label="Key to connect"
            placeholder="Paste your key"
            className="min-w-0 flex-1 basis-56"
            value={text}
            onChange={(event) => {
              setText(event.target.value);
              setResult(null);
            }}
          />
          <Btn
            type="submit"
            variant="primary"
            pending={send.isPending}
            disabled={!text.trim() || send.isPending}
          >
            {send.isPending ? "Testing…" : "Connect"}
          </Btn>
        </form>
        {googleFile ? (
          <label className="block">
            <span className="text-muted-foreground">
              Or choose Google&apos;s JSON file:{" "}
            </span>
            <input
              type="file"
              accept=".json,application/json"
              className="o-file max-w-full"
              disabled={send.isPending}
              onChange={(event) => {
                readFile(event.target.files?.[0]);
                event.target.value = "";
              }}
            />
          </label>
        ) : null}
        <div aria-live="polite" className="space-y-2">
          {result?.choices ? (
            <>
              <p className="font-medium">
                What is this key for? It is only sent to the one you pick.
              </p>
              <div className="flex flex-wrap gap-2">
                {result.choices.map((choice) => (
                  <Btn
                    key={choice.id}
                    disabled={send.isPending}
                    onClick={() => submit(text, choice.id)}
                  >
                    {choice.label}
                    {choice.replaces ? " (replace the current one)" : ""}
                  </Btn>
                ))}
              </div>
            </>
          ) : result ? (
            <Notice
              tone={result.ok ? "info" : "bad"}
              icon={result.ok ? CheckCircleIcon : WarningIcon}
              title={
                result.item
                  ? `${result.item.name}: ${result.message}`
                  : result.message
              }
            >
              {result.fix}
            </Notice>
          ) : null}
          {result?.missing?.length ? (
            <div className="space-y-2">
              <p className="font-medium">
                One more step: add{" "}
                {result.missing.length > 1 ? "these addresses" : "this address"} to
                the client&apos;s Authorized redirect URIs in Google Cloud.
              </p>
              {result.missing.map((address) => (
                <div key={address} className="flex items-center gap-2">
                  <code className="min-w-0 flex-1 break-all">{address}</code>
                  <CopyButton value={address} ariaLabel={`Copy ${address}`} />
                </div>
              ))}
              <SafeExternalLink
                url="https://console.cloud.google.com/auth/clients"
                label="Open your Google clients"
                className="o-ws-ext"
              />
            </div>
          ) : null}
        </div>
      </Panel>
    </div>
  );
}
