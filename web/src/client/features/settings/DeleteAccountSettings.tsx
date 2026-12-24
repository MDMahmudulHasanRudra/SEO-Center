import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { toast } from "sonner";
import { z } from "zod";
import {
  type AccountDeletionStatus,
  deleteAccount,
  getDeletionStatus,
} from "@/api/account";
import { useAppForm } from "@/client/components/form/useAppForm";
import { Btn, GlassDialog } from "@/client/components/optic";
import { clearLastProjectId } from "@/client/lib/active-project";
import { Note, Row, Section } from "./optic/layout";

export function DeleteAccountSettings() {
  const [open, setOpen] = useState(false);
  const status = useQuery({
    queryKey: ["accountDeletionStatus"],
    queryFn: () => getDeletionStatus({}),
    // The fresh sign-in window runs out while the page sits open.
    staleTime: 0,
  }).data;

  return (
    <Section title="Delete account">
      <Row
        label="Delete your account"
        description="Removes your sign-in and personal data right away. Workspaces other people belong to stay."
      >
        <Btn
          variant="danger"
          size="sm"
          disabled={!status}
          onClick={() => setOpen(true)}
        >
          Delete account
        </Btn>
      </Row>
      {open && status ? (
        <DeleteDialog status={status} onClose={() => setOpen(false)} />
      ) : null}
    </Section>
  );
}

function DeleteDialog({
  status,
  onClose,
}: {
  status: AccountDeletionStatus;
  onClose: () => void;
}) {
  const queryClient = useQueryClient();
  const mutation = useMutation({
    mutationFn: (input: { confirmEmail: string; password: string }) =>
      deleteAccount(input),
    onSuccess: (result) => {
      if (!result.ok) {
        toast.error(result.message);
        void queryClient.invalidateQueries({
          queryKey: ["accountDeletionStatus"],
        });
        return;
      }
      clearLastProjectId();
      window.location.assign("/sign-in");
    },
    onError: () => toast.error("We couldn't delete the account. Try again."),
  });
  const form = useAppForm({
    defaultValues: { email: "", password: "" },
    validators: {
      onSubmit: z.object({
        email: z
          .string()
          .refine(
            (value) =>
              value.trim().toLowerCase() === status.email.toLowerCase(),
            "Type your email address exactly.",
          ),
        password: status.hasPassword
          ? z.string().min(1, "Enter your password.")
          : z.string(),
      }),
    },
    onSubmit: ({ value }) =>
      mutation.mutate({
        confirmEmail: value.email,
        password: value.password,
      }),
  });

  const blocked = status.blockers.length > 0;
  const stale = !status.hasPassword && !status.signedInRecently;
  return (
    <GlassDialog title="Delete your account?" onClose={onClose}>
      {blocked ? (
        <Note tone="warn">
          {status.blockers.map((blocker) => (
            <p key={blocker.organizationName}>
              You are the only owner of “{blocker.organizationName}”, which has
              other people. In Organization settings, make someone else the owner
              or remove them first.
            </p>
          ))}
        </Note>
      ) : stale ? (
        <Note tone="warn">
          For your security, sign out, sign in with Google again, then come back
          here.
        </Note>
      ) : (
        <form.AppForm>
          <form.Form className="space-y-3">
            <p>This can't be undone.</p>
            {status.workspacesDeleted.length > 0 ? (
              <Note tone="warn">
                Only you use {status.workspacesDeleted.join(", ")}. Its websites
                and data are deleted too.
              </Note>
            ) : null}
            <form.AppField name="email">
              {(field) => (
                <field.TextField
                  label={`Type ${status.email} to confirm`}
                  type="email"
                  autoComplete="off"
                />
              )}
            </form.AppField>
            {status.hasPassword ? (
              <form.AppField name="password">
                {(field) => (
                  <field.TextField
                    label="Your password"
                    type="password"
                    autoComplete="current-password"
                  />
                )}
              </form.AppField>
            ) : null}
            <Btn type="submit" variant="danger" pending={mutation.isPending}>
              Delete account
            </Btn>
          </form.Form>
        </form.AppForm>
      )}
      <div className="o-dialog-actions">
        <Btn onClick={onClose}>Close</Btn>
      </div>
    </GlassDialog>
  );
}
