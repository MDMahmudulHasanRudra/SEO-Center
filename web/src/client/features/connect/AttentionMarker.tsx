import { useQuery } from "@tanstack/react-query";
import { integrationsQuery } from "./connect";

/** The sidebar's count of connections that stopped working. */
export function AttentionMarker() {
  const query = useQuery(integrationsQuery);
  const broken =
    query.data?.items.filter((item) => item.status === "problem").length ?? 0;
  if (!broken) return null;
  return (
    <span className="ml-auto inline-flex h-4 min-w-4 items-center justify-center rounded-full bg-destructive px-1 text-[0.625rem] font-semibold text-white">
      {broken}
      <span className="sr-only">
        {broken === 1 ? " needs attention" : " need attention"}
      </span>
    </span>
  );
}
