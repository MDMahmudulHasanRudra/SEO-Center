import { queryClient as appQueryClient } from "@/client/tanstack-db/queryClient";
import { localTrackersQueryOptions } from "@/client/features/local-seo/queries";
import { useState } from "react";
import { useConnection } from "@/client/features/connect/ConnectCard";
import { NearbyBusinesses } from "@/client/features/local-seo/NearbyBusinesses";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { LocalTrackerList } from "@/client/features/local-seo/LocalTrackerList";
import { LocalTrackerDialog } from "@/client/features/local-seo/LocalTrackerDialog";

export const Route = createFileRoute("/_app/p/$projectId/local-seo/")({
  remountDeps: ({ params }) => params.projectId,
  loader: ({ params }) => {
    void appQueryClient.prefetchQuery(
      localTrackersQueryOptions(params.projectId),
    );
  },
  component: LocalSeoIndex,
});
function LocalSeoIndex() {
  const { projectId } = Route.useParams();
  const navigate = useNavigate();
  const [adding, setAdding] = useState(false);
  // Without DataForSEO there is no ranking grid: show the free helper instead.
  const paid = useConnection("dataforseo").on;
  if (paid === false) return <NearbyBusinesses projectId={projectId} />;
  return (
    <>
      <LocalTrackerList projectId={projectId} onAdd={() => setAdding(true)} />
      {adding && (
        <LocalTrackerDialog
          projectId={projectId}
          onClose={() => setAdding(false)}
          onCreated={(trackerId) => {
            setAdding(false);
            void navigate({
              to: "/p/$projectId/local-seo/$trackerId",
              params: { projectId, trackerId },
              search: {},
            });
          }}
        />
      )}
    </>
  );
}
