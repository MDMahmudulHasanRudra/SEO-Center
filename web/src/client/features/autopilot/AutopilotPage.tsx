import {
  PageFrame,
  PageHead,
  Panel,
  SectionMessage,
} from "@/client/components/optic";

export function AutopilotPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame head={<PageHead title="Autopilot" />}>
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
