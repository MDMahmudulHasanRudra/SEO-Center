import { ConnectCard } from "@/client/features/connect/ConnectCard";

export function GoogleOAuthSetupWarning({
  integrationName,
}: {
  integrationName: string;
  docsUrl?: string;
}) {
  return (
    <ConnectCard id="google-signin" title="Google isn't set up yet">
      Set it up once, then connect {integrationName} here.
    </ConnectCard>
  );
}
