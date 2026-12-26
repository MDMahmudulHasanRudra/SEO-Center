import { PageFrame, Panel, SectionMessage } from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function ArticlesPage({ projectId }: { projectId: string }) {
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Growth}
          description="Articles written for what people search."
        />
      }
    >
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
