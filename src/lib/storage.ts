/**
 * localStorage that never throws. Reading `window.localStorage` throws a SecurityError when the visitor
 * blocks site data (Chrome's "Block all cookies", some privacy setups), and it can be null. The site must
 * still start then, so a blocked read is "nothing saved" and a blocked write is skipped.
 */
export const readStorage = (key: string): string | null => {
  try {
    return window.localStorage.getItem(key);
  } catch {
    return null;
  }
};

export const writeStorage = (key: string, value: string) => {
  try {
    window.localStorage.setItem(key, value);
  } catch {
    // Blocked or full: the choice lasts for this page only.
  }
};
