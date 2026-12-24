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
  const tools = toolGroups.flatMap((group) => group.tools);
  const open = tools.find((tool) => tool.id === openId);
  // A tool stays on the page, hidden, once opened: what was typed in it is still there on the way back.
  const [visited, setVisited] = useState<string[]>([]);
  if (open && !visited.includes(open.id)) setVisited([...visited, open.id]);

  return (
    <WorkspacePage
      parent={
        open ? (
          <Link
            to="/p/$projectId/free-tools"
            params={{ projectId }}
            className="o-crumb-link"
          >
            Free tools
          </Link>
        ) : undefined
      }
      title={open?.name ?? "Free tools"}
      description={
        open?.summary ??
        "Quick checks and makers for any page. Nothing to connect, nothing to pay."
      }
      wide
    >
      {tools
        .filter((tool) => visited.includes(tool.id))
        .map((tool) => (
          // "contents" keeps the usual spacing between a tool's panels.
          <div key={tool.id} style={{ display: tool.id === open?.id ? "contents" : "none" }}>
            <div className="o-tools">
              <tool.Component projectId={projectId} url={url} setUrl={setUrl} />
            </div>
          </div>
        ))}
      {open
        ? null
        : toolGroups.map((group) => (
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
