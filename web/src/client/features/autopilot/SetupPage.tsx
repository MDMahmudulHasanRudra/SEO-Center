import {
  PageFrame,
  PageHead,
  Panel,
  SectionMessage,
} from "@/client/components/optic";

export function SetupPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame head={<PageHead title="Set up the autopilot" />}>
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
