import { PageFrame, Panel, SectionMessage } from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function LeadsPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="People and businesses that may want what you sell."
        />
      }
    >
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
