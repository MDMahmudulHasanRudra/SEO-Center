import { Btn } from "@/client/components/optic";
import { AuthPageCard, AuthPageShell } from "@/client/features/auth/AuthPage";
import { signOutAndRedirect, useSession } from "@/lib/auth-client";

/** For someone who is signed in but belongs to no team: removed, left, or invited and not accepted yet. */
export function NoTeamPage() {
  const { data: session } = useSession();
  return (
    <AuthPageShell>
      <AuthPageCard
        title="You are not in a team"
        helperText={`You are signed in as ${session?.user?.email ?? "this account"}, but this account has no team on SEO Center.`}
      >
        <p className="o-auth-text">
          If you got an invitation, open the link in it to join. If not, ask an
          administrator to invite this email address.
        </p>
        <Btn
          variant="secondary"
          size="lg"
          className="w-full"
          onClick={() => void signOutAndRedirect()}
        >
          Sign out
        </Btn>
      </AuthPageCard>
    </AuthPageShell>
  );
}
