import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { getAutopilot } from "@/api/autopilot";
import { Panel, PanelHead } from "@/client/components/optic";
import { overviewKey, stateLine } from "./parts";

/** The autopilot in one glance, on the project's Home page. */
export function AutopilotCard({ projectId }: { projectId: string }) {
  const { data } = useQuery({
    queryKey: overviewKey(projectId),
    queryFn: () => getAutopilot({ projectId }),
    refetchInterval: 60_000,
  });
  // Home has enough to show without it: no skeleton, no error.
  if (!data) return null;
  const waiting = data.needs.length;
  return (
    <Panel>
      <PanelHead
        title="Autopilot"
        actions={
          <Link
            to={
              data.state === "off"
                ? "/p/$projectId/autopilot/setup"
                : "/p/$projectId/autopilot"
            }
            params={{ projectId }}
            className="o-btn o-btn-secondary o-sm"
          >
            {data.state === "off" ? "Set it up" : "Open"}
          </Link>
        }
      />
      <p className="px-4 pb-4">
        {data.state === "off"
          ? "It can find customers and improve your website by itself. Setting it up takes a few minutes."
          : stateLine(data)}
        {waiting > 0
          ? ` ${waiting} ${waiting === 1 ? "thing needs" : "things need"} you.`
          : ""}
      </p>
    </Panel>
  );
}
