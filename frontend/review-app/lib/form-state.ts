export type FormState = {
  status: "idle" | "error" | "success";
  message?: string;
  /**
   * Whole seconds the API asked the form to wait before the next attempt
   * (HTTP 429 Retry-After). The client counts this down and keeps the submit
   * button disabled until it reaches zero.
   */
  retryAfterSeconds?: number;
};

export const idleFormState: FormState = { status: "idle" };

export function errorState(
  message: string,
  retryAfterSeconds?: number
): FormState {
  return { status: "error", message, retryAfterSeconds };
}

export function successState(message: string): FormState {
  return { status: "success", message };
}

export function messageOf(error: unknown, fallback: string): string {
  return error instanceof Error && error.message ? error.message : fallback;
}
