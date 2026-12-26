import { PageFrame, Panel, SectionMessage } from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function FormsPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Customers}
          description="Let visitors of your website become customers."
        />
      }
    >
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
