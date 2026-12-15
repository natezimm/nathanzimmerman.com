/// <reference types="vite/client" />
/// <reference types="vitest/globals" />

/** The year the site was built, set by `define` in vite.config.ts. */
declare const __BUILD_YEAR__: number;

declare module '*.avif' {
  const src: string;
  export default src;
}
