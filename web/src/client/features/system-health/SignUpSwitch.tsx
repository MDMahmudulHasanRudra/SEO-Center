import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import { Switch } from "@/client/components/optic";
import {
  GhostRows,
  LoadError,
  Section,
} from "@/client/features/settings/optic/layout";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { rpc } from "@/client/lib/rpc";

type ServerSettings = { openSignUp: boolean; otherTeams: number };

const read = rpc("server/getSettings");
const write = rpc("server/setOpenSignUp");
const key = ["server-settings"];

/** Whether customers may start a team of their own. Only the team that runs the server sees this. */
export function SignUpSwitch() {
  const client = useQueryClient();
  const query = useQuery({
    queryKey: key,
    queryFn: (): Promise<ServerSettings> => read(),
  });
  const save = useMutation({
    mutationFn: (open: boolean): Promise<ServerSettings> =>
      write({ data: { open } }),
    onSuccess: (saved) => {
      client.setQueryData(key, saved);
      toast.success(saved.openSignUp ? "Sign-up is open." : "Sign-up is closed.");
    },
    onError: (error) => toast.error(getStandardErrorMessage(error)),
  });
  const data = query.data;
  const teams = data?.otherTeams ?? 0;

  return (
    <Section
      id="customers"
      title="Customers"
      description="Each customer gets a team of their own, with their own websites, people and keys. Nobody sees another team's data."
    >
      {data ? (
        <div className="grid gap-2 py-4">
          <div className="flex items-center gap-3">
            <Switch
              id="open-sign-up"
              checked={data.openSignUp}
              disabled={save.isPending}
              onCheckedChange={(open) => save.mutate(open)}
              aria-describedby="open-sign-up-note"
            />
            <label htmlFor="open-sign-up" className="font-medium">
              Let anyone create an account
            </label>
          </div>
          <p id="open-sign-up-note" className="text-muted-foreground">
            {data.openSignUp
              ? `Customers can sign up at ${window.location.origin}/sign-up.`
              : "Only people you invite can join."}{" "}
            {teams === 1
              ? "1 customer team so far."
              : `${teams} customer teams so far.`}
          </p>
        </div>
      ) : query.isError ? (
        <LoadError
          error={query.error}
          fallback="Couldn't load this setting."
          onRetry={() => void query.refetch()}
          retrying={query.isFetching}
        />
      ) : (
        <GhostRows />
      )}
    </Section>
  );
}
