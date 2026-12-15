import { afterEach, describe, expect, it, vi } from 'vitest';
import { readStorage, writeStorage } from './storage';

const securityError = () => {
  throw new DOMException('The operation is insecure.', 'SecurityError');
};

const blockStorage = () => {
  vi.spyOn(localStorage, 'getItem').mockImplementation(securityError);
  vi.spyOn(localStorage, 'setItem').mockImplementation(securityError);
};

describe('storage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('reads and writes localStorage', () => {
    writeStorage('theme', 'light');
    expect(readStorage('theme')).toBe('light');
  });

  it('reads nothing and skips writes when storage is blocked', () => {
    blockStorage();
    expect(readStorage('theme')).toBeNull();
    expect(() => writeStorage('theme', 'light')).not.toThrow();
  });
});
