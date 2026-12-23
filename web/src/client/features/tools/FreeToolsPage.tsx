import { useState } from "react";
import { CaretRightIcon } from "@phosphor-icons/react";
import { useQuery } from "@tanstack/react-query";
import { getRouteApi, Link } from "@tanstack/react-router";
import { Section, WorkspacePage } from "@/client/features/settings/optic/layout";
import { getProjects } from "@/serverFunctions/projects";
import { toolGroups } from "@/client/features/tools";

const route = getRouteApi("/_app/p/$projectId/free-tools");

/** A list of tools; choosing one opens it on the same page, so the address stays typed in. */
export function FreeToolsPage({ projectId }: { projectId: string }) {
  const { tool: openId } = route.useSearch();
  const projects = useQuery({
    queryKey: ["projects"],
    queryFn: () => getProjects(),
  });
  const domain = projects.data?.find((p) => p.id === projectId)?.domain;
  const [typed, setUrl] = useState<string | null>(null);
  const url = typed ?? (domain ? `https://${domain}` : "");
  const open = toolGroups
    .flatMap((group) => group.tools)
    .find((tool) => tool.id === openId);

  if (open) {
    return (
      <WorkspacePage
        parent={
          <Link
            to="/p/$projectId/free-tools"
            params={{ projectId }}
            className="o-crumb-link"
          >
            Free tools
          </Link>
        }
        title={open.name}
        description={open.summary}
        wide
      >
        <div className="o-tools">
          <open.Component projectId={projectId} url={url} setUrl={setUrl} />
        </div>
      </WorkspacePage>
    );
  }
  return (
    <WorkspacePage
      title="Free tools"
      description="Quick checks for any page. Nothing to connect, nothing to pay."
      wide
    >
      {toolGroups.map((group) => (
        <Section key={group.label} title={group.label}>
          {group.tools.map((tool) => (
            <Link
              key={tool.id}
              to="/p/$projectId/free-tools"
              params={{ projectId }}
              search={{ tool: tool.id }}
              className="flex items-center justify-between gap-4 rounded-lg px-4 py-3 hover:bg-foreground/5"
            >
              <span>
                <span className="block font-medium">{tool.name}</span>
                <span className="block text-sm text-muted-foreground">
                  {tool.summary}
                </span>
              </span>
              <CaretRightIcon aria-hidden className="size-4 shrink-0" />
            </Link>
          ))}
        </Section>
      ))}
    </WorkspacePage>
  );
}
