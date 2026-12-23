import { ClaudeIcon, OpenAIIcon } from "./AgentIcons";

// href opens the chat app's connector settings, where this server's /mcp address goes. Both
// apps connect from their own servers, so that address must be public and https.
// newChatUrl opens a new chat with the prompt filled in. Neither link is
// documented by its chat app.
export const ONE_CLICK_INSTALLS = [
  {
    agent: "chatgpt",
    name: "ChatGPT",
    href: "https://chatgpt.com/#settings/Connectors",
    newChatUrl: (prompt: string) =>
      `https://chatgpt.com/?q=${encodeURIComponent(prompt)}`,
    Icon: OpenAIIcon,
  },
  {
    agent: "claude",
    name: "Claude",
    href: "https://claude.ai/settings/connectors",
    newChatUrl: (prompt: string) =>
      `https://claude.ai/new?q=${encodeURIComponent(prompt)}`,
    Icon: ClaudeIcon,
  },
];
