import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { z } from "zod";
import { getSecurity, type Security } from "@/api/account";
import { useAppForm } from "@/client/components/form/useAppForm";
import { Btn } from "@/client/components/optic";
import { passwordSchema } from "@/client/features/auth/passwordSchema";
import { useSocialAuth } from "@/client/features/auth/useSocialAuth";
import { authClient } from "@/lib/auth-client";
import { LoadError, Row, Section } from "./optic/layout";

/** "Chrome on Windows" from a browser's long self-description. */
function deviceName(userAgent: string | null) {
  if (!userAgent) return "Unknown device";
  const browser = [
    ["Edg/", "Edge"],
    ["Firefox/", "Firefox"],
    ["Chrome/", "Chrome"],
    ["Safari/", "Safari"],
  ].find(([mark]) => userAgent.includes(mark))?.[1];
  const system = ["Android", "iPhone", "iPad", "Windows", "Mac OS", "Linux"].find(
    (name) => userAgent.includes(name),
  );
  return [browser ?? "A program", system].filter(Boolean).join(" on ");
}

export function SecuritySettings() {
  const query = useQuery({ queryKey: ["security"], queryFn: getSecurity });
  const data = query.data;
  return (
    <Section title="Sign-in and security">
      {query.isError ? (
        <LoadError
          fallback="We couldn't load your sign-in settings."
          onRetry={() => void query.refetch()}
        />
      ) : !data ? (
        <p className="o-ws-muted">Loading...</p>
      ) : (
        <>
          <EmailRow data={data} />
          {data.googleReady ? <GoogleRow data={data} /> : null}
          <PasswordForm data={data} />
          <Devices data={data} />
        </>
      )}
    </Section>
  );
}

function EmailRow({ data }: { data: Security }) {
  const send = useMutation({
    mutationFn: async () => {
      const result = await authClient.sendVerificationEmail({
        email: data.email,
      });
      if (result.error) throw new Error(result.error.message);
    },
    onSuccess: () => toast.success("Check your email for the link."),
    onError: (error) => toast.error(error.message || "We couldn't send it."),
  });
  return (
    <Row
      label="Email"
      description={
        data.emailVerified
          ? `${data.email} is confirmed.`
          : data.emailReady
            ? `${data.email} is not confirmed yet.`
            : `${data.email} can't be confirmed until an administrator connects email on the Integrations page.`
      }
    >
      {!data.emailVerified && data.emailReady ? (
        <Btn size="sm" pending={send.isPending} onClick={() => send.mutate()}>
          Send confirmation email
        </Btn>
      ) : null}
    </Row>
  );
}

function GoogleRow({ data }: { data: Security }) {
  const google = useSocialAuth("google", { redirectTo: "/settings" });
  return (
    <Row
      label="Sign in with Google"
      description={
        google.error ??
        (data.googleLinked
          ? "Connected."
          : `Use the Google account for ${data.email} to sign in.`)
      }
    >
      {data.googleLinked && data.hasPassword ? null : (
        <Btn
          size="sm"
          pending={google.isStarting}
          onClick={() => void google.start()}
        >
          {data.googleLinked ? "Sign in with Google again" : "Connect Google"}
        </Btn>
      )}
    </Row>
  );
}

function PasswordForm({ data }: { data: Security }) {
  const queryClient = useQueryClient();
  const form = useAppForm({
    defaultValues: { current: "", password: "" },
    validators: {
      onSubmit: z.object({
        current: data.hasPassword
          ? z.string().min(1, "Enter your current password.")
          : z.string(),
        password: passwordSchema,
      }),
    },
    onSubmit: async ({ value, formApi }) => {
      const result = await authClient.changePassword({
        currentPassword: value.current,
        newPassword: value.password,
        revokeOtherSessions: true,
      });
      if (result.error) {
        toast.error(result.error.message || "We couldn't change the password.");
        return;
      }
      toast.success("Password saved. Other devices were signed out.");
      formApi.reset();
      void queryClient.invalidateQueries({ queryKey: ["security"] });
    },
  });
  return (
    <form.AppForm>
      <form.Form className="space-y-3 py-3">
        {data.hasPassword ? (
          <form.AppField name="current">
            {(field) => (
              <field.TextField
                label="Current password"
                type="password"
                autoComplete="current-password"
              />
            )}
          </form.AppField>
        ) : (
          <p className="o-ws-muted">
            You sign in with Google. You can also set a password.
          </p>
        )}
        <form.AppField name="password">
          {(field) => (
            <field.TextField
              label="New password"
              type="password"
              autoComplete="new-password"
            />
          )}
        </form.AppField>
        <form.Subscribe selector={(state) => state.isSubmitting}>
          {(saving) => (
            <Btn type="submit" size="sm" pending={saving}>
              {data.hasPassword ? "Change password" : "Set password"}
            </Btn>
          )}
        </form.Subscribe>
      </form.Form>
    </form.AppForm>
  );
}

function Devices({ data }: { data: Security }) {
  const queryClient = useQueryClient();
  const revoke = useMutation({
    mutationFn: async () => {
      const result = await authClient.revokeOtherSessions();
      if (result.error) throw new Error(result.error.message);
    },
    onSuccess: () => {
      toast.success("Other devices were signed out.");
      void queryClient.invalidateQueries({ queryKey: ["security"] });
    },
    onError: () => toast.error("We couldn't sign them out. Try again."),
  });
  return (
    <>
      <Row
        label="Signed-in devices"
        description="Don't recognise one? Sign the others out, then change your password."
      >
        <Btn
          size="sm"
          disabled={data.sessions.length < 2}
          pending={revoke.isPending}
          onClick={() => revoke.mutate()}
        >
          Sign out others
        </Btn>
      </Row>
      <ul className="space-y-1">
        {data.sessions.map((session) => (
          <li key={session.id} className="flex flex-wrap justify-between gap-2">
            <span>
              {deviceName(session.userAgent)}
              {session.current ? " (this device)" : ""}
            </span>
            <span className="o-ws-muted">
              {new Date(session.createdAt).toLocaleDateString()}
              {session.ipAddress ? ` · ${session.ipAddress}` : ""}
            </span>
          </li>
        ))}
      </ul>
    </>
  );
}
