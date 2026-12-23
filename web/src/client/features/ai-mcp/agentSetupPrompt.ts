import installerSkill from "./setup-skill.md?raw";
import updatePrompt from "./agentUpdatePrompt.md?raw";

const forServer = (text: string, origin: string) =>
  text
    .replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, "")
    .trim()
    .replaceAll("{{ORIGIN}}", origin);

export const getAgentSetupPrompt = (origin: string) =>
  forServer(installerSkill, origin);
export const getAgentUpdatePrompt = (origin: string) =>
  forServer(updatePrompt, origin);
