import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  removeIntegration,
  saveIntegration,
  testIntegration,
  type Integration,
  type IntegrationField,
} from "@/api/integrations";
import {
  Btn,
  ConfirmAction,
  CopyButton,
  GlassDialog,
  Notice,
} from "@/client/components/optic";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/client/components/ui/field";
import { Input } from "@/client/components/ui/input";
import { SafeExternalLink } from "@/client/components/SafeExternalLink";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { formatRelativeTime } from "@/client/lib/relative-time";
import { CheckCircleIcon, WarningIcon } from "@phosphor-icons/react";
import {
  cleanValue,
  integrationsQuery,
  isConnected,
  patternError,
  refreshAfterChange,
} from "./connect";
import { REDIRECTS } from "./googleFile";
import { OneClick } from "./OneClick";
import { CheckHistory, CostBadge, StatusLine } from "./parts";

/** The one dialog for connecting, fixing and removing any service. */
export function ConnectDialog({
  id,
  onClose,
}: {
  id: string;
  onClose: () => void;
}) {
  const query = useQuery(integrationsQuery);
  const item = query.data?.items.find((entry) => entry.id === id);
  if (!item) return null;
  return (
    <Body
      item={item}
      canManage={query.data?.canManage ?? false}
      onClose={onClose}
    />
  );
}

type Result = {
  ok: boolean;
  message: string;
  fix: string | null;
  canSaveAnyway?: boolean;
};

function Body({
  item,
  canManage,
  onClose,
}: {
  item: Integration;
  canManage: boolean;
  onClose: () => void;
}) {
  const client = useQueryClient();
  const [replacing, setReplacing] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [result, setResult] = useState<Result | null>(null);
  const connected = isConnected(item);
  const editing = canManage && (replacing || !connected);
  const failed = (error: unknown) => toast.error(getStandardErrorMessage(error));

  const test = useMutation({
    mutationFn: () => testIntegration({ id: item.id }),
    onSuccess: (answer) => {
      setResult(answer);
      void refreshAfterChange(client, answer.item);
    },
    onError: failed,
  });
  const remove = useMutation({
    mutationFn: () => removeIntegration({ id: item.id }),
    onSuccess: (left) => {
      setConfirming(false);
      setResult(null);
      toast.success(`${item.name} removed.`);
      void refreshAfterChange(client, left);
    },
    onError: failed,
  });
  const save = useMutation({
    mutationFn: (input: Parameters<typeof saveIntegration>[0]) =>
      saveIntegration(input),
    onSuccess: (answer) => {
      setResult(answer);
      // An item comes back only when the values were kept.
      if (!answer.item) return;
      setReplacing(false);
      toast.success(
        answer.ok ? `${item.name} is connected.` : `${item.name} saved.`,
      );
      void refreshAfterChange(client, answer.item);
    },
    onError: failed,
  });
  const busy = test.isPending || remove.isPending || save.isPending;

  return (
    <>
      <GlassDialog
        title={item.name}
        description={item.summary}
        onClose={onClose}
        busy={busy}
        size="wide"
        closeButton
        className="max-h-[90dvh] overflow-y-auto"
      >
        <div className="grid gap-6 md:grid-cols-2">
          <div className="min-w-0 space-y-4">
            <div className="flex flex-wrap items-center gap-2">
              <CostBadge cost={item.cost} />
              <span className="text-muted-foreground">{item.costNote}</span>
            </div>
            <ol className="list-decimal space-y-3 pl-6">
              {item.steps.map((step) => (
                <li key={step.text}>
                  {step.text}
                  {step.url ? (
                    <div>
                      <SafeExternalLink
                        url={step.url}
                        label={step.urlLabel ?? "Open"}
                        className="o-ws-ext"
                      />
                    </div>
                  ) : null}
                </li>
              ))}
            </ol>
            {item.id === "google-signin" ? <RedirectAddresses /> : null}
          </div>

          <div className="min-w-0 space-y-4">
            <StatusLine item={item} />
            {canManage &&
            !(item.id === "google-api" && item.fields.some((f) => f.isSet)) ? (
              <OneClick id={item.id} />
            ) : null}
            <LastProblem item={item} />
            {result ? (
              <Outcome result={result} />
            ) : item.status === "problem" ? (
              <Notice tone="bad" icon={WarningIcon} title="It stopped working">
                {item.message}
              </Notice>
            ) : null}
            {!canManage ? (
              <p>Ask an administrator to connect or change this.</p>
            ) : editing ? (
              <ConnectForm
                key={String(replacing)}
                item={item}
                pending={save.isPending}
                canSaveAnyway={result?.canSaveAnyway ?? false}
                onEdit={() => setResult(null)}
                onCancel={
                  replacing
                    ? () => {
                        setReplacing(false);
                        setResult(null);
                      }
                    : undefined
                }
                onSave={(values, anyway) =>
                  save.mutate({ id: item.id, values, anyway })
                }
              />
            ) : (
              <>
                <SavedValues item={item} />
                <div className="flex flex-wrap gap-2">
                  <Btn
                    variant="primary"
                    onClick={onClose}
                    disabled={busy}
                    autoFocus
                  >
                    Done
                  </Btn>
                  <Btn
                    pending={test.isPending}
                    disabled={busy}
                    onClick={() => test.mutate()}
                  >
                    Test now
                  </Btn>
                  <Btn
                    disabled={busy}
                    onClick={() => {
                      setResult(null);
                      setReplacing(true);
                    }}
                  >
                    Replace
                  </Btn>
                  <Btn
                    variant="quiet"
                    disabled={busy}
                    onClick={() => setConfirming(true)}
                  >
                    Remove
                  </Btn>
                </div>
              </>
            )}
            <CheckHistory checks={item.checks} />
          </div>
        </div>
      </GlassDialog>
      {confirming ? (
        <ConfirmAction
          title={`Remove ${item.name}?`}
          confirmLabel="Remove"
          pending={remove.isPending}
          onConfirm={() => remove.mutate()}
          onClose={() => setConfirming(false)}
        >
          These will stop working: {item.unlocks.join("; ")}.
          {item.fromFile
            ? " The value in the server's .env file is switched off too."
            : ""}
        </ConfirmAction>
      ) : null}
    </>
  );
}

/** A past failure that has since cleared; a current one is shown above. */
function LastProblem({ item }: { item: Integration }) {
  const problem = item.checks.find((check) => !check.ok);
  if (!problem || item.status !== "on") return null;
  return (
    <p className="text-muted-foreground">
      Last problem, {formatRelativeTime(problem.at)}: {problem.message} It works
      now.
    </p>
  );
}

function Outcome({ result }: { result: Result }) {
  return (
    <Notice
      tone={result.ok ? "info" : "bad"}
      icon={result.ok ? CheckCircleIcon : WarningIcon}
      title={result.message}
    >
      {result.fix}
    </Notice>
  );
}

function SavedValues({ item }: { item: Integration }) {
  return (
    <div className="space-y-2">
      <dl className="space-y-2">
        {item.fields
          .filter((field) => field.isSet)
          .map((field) => (
            <div key={field.key}>
              <dt className="text-muted-foreground">{field.label}</dt>
              <dd className="break-all font-mono">
                {field.kind === "select"
                  ? (field.choices?.find((c) => c.value === field.hint)
                      ?.label ?? field.hint)
                  : field.hint}
              </dd>
            </div>
          ))}
      </dl>
      {item.fromFile ? (
        <p className="text-muted-foreground">
          This comes from the server&apos;s own settings. Replace it to manage it
          here.
        </p>
      ) : null}
    </div>
  );
}

// The places Google sends people back to (GoogleProduct.CallbackPath and sign-in).
function RedirectAddresses() {
  return (
    <div className="space-y-2">
      <p className="font-medium">Authorized redirect URIs (add all three)</p>
      {REDIRECTS.map(([path, name]) => {
        const address = window.location.origin + path;
        return (
          <div key={path} className="flex items-center gap-2">
            <code className="min-w-0 flex-1 break-all">{address}</code>
            <CopyButton value={address} ariaLabel={`Copy ${name} address`} />
          </div>
        );
      })}
    </div>
  );
}

function ConnectForm({
  item,
  pending,
  canSaveAnyway,
  onSave,
  onEdit,
  onCancel,
}: {
  item: Integration;
  pending: boolean;
  canSaveAnyway: boolean;
  onSave: (values: Record<string, string>, anyway: boolean) => void;
  onEdit: () => void;
  onCancel?: () => void;
}) {
  const [typed, setTyped] = useState<Record<string, string>>({});

  // What a box shows before anyone types. A secret is never filled in.
  const initial = (field: IntegrationField) =>
    field.kind === "secret" || field.kind === "file"
      ? ""
      : ((field.isSet ? field.hint : field.default) ?? "");
  const current = (field: IntegrationField) => typed[field.key] ?? initial(field);

  // Untouched boxes are left out, which keeps what is saved.
  const values = Object.fromEntries(
    item.fields.flatMap((field) => {
      const text = typed[field.key];
      if (text === undefined) {
        // A default the box already shows is saved as shown.
        return !field.isSet && field.default
          ? [[field.key, field.default] as const]
          : [];
      }
      const value = field.kind === "file" ? text : cleanValue(text);
      const secret = field.kind === "secret" || field.kind === "file";
      return secret && !value ? [] : [[field.key, value] as const];
    }),
  );
  const errors = new Map(
    item.fields.map((field) => [
      field.key,
      field.kind === "file"
        ? null
        : patternError(field, values[field.key] ?? ""),
    ]),
  );
  const complete = item.fields.every(
    (field) =>
      !field.required ||
      field.default !== null ||
      (values[field.key] ?? (field.isSet ? "saved" : initial(field))),
  );
  const ready = complete && [...errors.values()].every((error) => !error);
  const change = (key: string, value: string) => {
    setTyped((old) => ({ ...old, [key]: value }));
    onEdit();
  };

  return (
    <form
      className="space-y-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (ready && !pending) onSave(values, false);
      }}
    >
      {item.fields.map((field) => {
        const inputId = `connect-${item.id}-${field.key}`;
        const error = errors.get(field.key);
        const shared = {
          id: inputId,
          disabled: pending,
          "aria-invalid": error ? true : undefined,
          "aria-describedby": `${inputId}-note`,
        };
        return (
          <Field key={field.key}>
            <FieldLabel htmlFor={inputId}>
              {field.label}
              {field.required ? "" : " (optional)"}
            </FieldLabel>
            {field.kind === "select" ? (
              <select
                {...shared}
                className="o-input h-9 w-full rounded-md border bg-background px-2"
                value={current(field)}
                onChange={(e) => change(field.key, e.target.value)}
              >
                {current(field) ? null : <option value="">Choose…</option>}
                {field.choices?.map((choice) => (
                  <option key={choice.value} value={choice.value}>
                    {choice.label}
                  </option>
                ))}
              </select>
            ) : field.kind === "file" ? (
              <Input
                {...shared}
                type="file"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file)
                    void file.text().then((text) => change(field.key, text));
                }}
              />
            ) : (
              <Input
                {...shared}
                type={field.kind === "secret" ? "password" : "text"}
                autoComplete={
                  field.kind === "secret" ? "new-password" : "off"
                }
                spellCheck={false}
                placeholder={
                  field.isSet
                    ? `Saved ${field.hint ?? ""}. Leave empty to keep it.`
                    : (field.placeholder ?? undefined)
                }
                value={current(field)}
                onChange={(e) => change(field.key, e.target.value)}
              />
            )}
            <div id={`${inputId}-note`}>
              {error ? <FieldError>{error}</FieldError> : null}
              {field.help ? (
                <FieldDescription>{field.help}</FieldDescription>
              ) : null}
            </div>
          </Field>
        );
      })}
      <div className="flex flex-wrap gap-2">
        <Btn
          type="submit"
          variant="primary"
          pending={pending}
          disabled={!ready || pending}
        >
          {pending ? "Testing…" : "Connect"}
        </Btn>
        {canSaveAnyway ? (
          <Btn disabled={pending} onClick={() => onSave(values, true)}>
            Save anyway
          </Btn>
        ) : null}
        {onCancel ? (
          <Btn variant="quiet" disabled={pending} onClick={onCancel}>
            Cancel
          </Btn>
        ) : null}
      </div>
    </form>
  );
}
