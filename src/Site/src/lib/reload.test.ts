import { describe, expect, it } from 'vitest';
import { mayReload, reloadPause } from './reload';

describe('a piece of the site that does not arrive', () => {
  it('reloads once, and not again right after', () => {
    const now = 1_700_000_000_000;
    expect(mayReload(null, now)).toBe(true);
    expect(mayReload(String(now - 5_000), now)).toBe(false);
    expect(mayReload(String(now - reloadPause), now)).toBe(true);
  });
});
