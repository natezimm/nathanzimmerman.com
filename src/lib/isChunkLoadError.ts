/** A lazy page or section whose file is gone, usually because a deploy replaced it while this tab was open. */
export const isChunkLoadError = (error: unknown) =>
  error instanceof Error &&
  /dynamically imported module|Importing a module script failed|error loading dynamically imported module|Failed to fetch module/i.test(
    error.message
  );
