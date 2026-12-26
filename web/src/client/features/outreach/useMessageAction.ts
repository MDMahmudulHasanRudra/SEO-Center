import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import type { Result } from "@/api/messages";

/** A button on a message: says what the server said, then reads everything again. */
export function useMessageAction<T>(
  projectId: string,
  action: (input: T) => Promise<Result>,
  onDone?: () => void,
) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: action,
    onSuccess: (result) => {
      if (result.ok) {
        toast.success(result.message);
        onDone?.();
      } else toast.error(result.message);
      void client.invalidateQueries({ queryKey: ["messages", projectId] });
    },
    onError: (error) =>
      toast.error(
        error.message.includes("FORBIDDEN")
          ? "Only an owner or admin may send messages."
          : "That didn't work. Try again.",
      ),
  });
}
