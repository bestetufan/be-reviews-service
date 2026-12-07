/**
 * The shortest term the item picker searches for. The API refuses a shorter
 * one too; keeping the bound here stops an obviously useless round trip.
 */
export const ITEM_PICKER_MIN_TERM = 2;

/** How long the picker waits after the last keystroke before searching. */
export const ITEM_PICKER_DEBOUNCE_MS = 300;

/** The row count the picker asks for; the API caps it at 50. */
export const ITEM_PICKER_LIMIT = 20;
