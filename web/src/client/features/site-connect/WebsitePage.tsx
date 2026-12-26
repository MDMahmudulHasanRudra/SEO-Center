import { PageFrame, Panel, SectionMessage } from "@/client/components/optic";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

export function WebsitePage({ projectId }: { projectId: string }) {
  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.Growth}
          description="How SEO Center reaches your website to improve it."
        />
      }
    >
      <Panel>
        <SectionMessage title={projectId ? "Coming soon" : ""} />
      </Panel>
    </PageFrame>
  );
}
