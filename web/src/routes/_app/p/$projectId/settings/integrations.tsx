import { createFileRoute, redirect } from "@tanstack/react-router";

// Everything moved to the Integrations page. Old links keep their #section.
export const Route = createFileRoute(
  "/_app/p/$projectId/settings/integrations",
)({
  beforeLoad: ({ params, location }) => {
    throw redirect({
      to: "/p/$projectId/integrations",
      params,
      search: location.search,
      hash: location.hash,
      replace: true,
    });
  },
});
