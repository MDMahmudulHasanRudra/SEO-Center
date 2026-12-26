import { PageFrame, Panel, SectionMessage } from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function MessagesPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="What was sent, what came back, and what waits for your yes."
        />
      }
    >
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
