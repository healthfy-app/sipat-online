import { afterEach, describe, expect, it, vi } from 'vitest';
import { mayReload, reloadIfMissing, reloadPause } from './reload';

afterEach(() => vi.unstubAllGlobals());

function browser() {
  const notes = new Map<string, string>();
  const reload = vi.fn();
  vi.stubGlobal('window', { location: { reload } });
  vi.stubGlobal('sessionStorage', { getItem: (name: string) => notes.get(name) ?? null, setItem: (name: string, value: string) => notes.set(name, value) });
  return reload;
}

describe('a piece of the site that does not arrive', () => {
  it('reloads once, and not again right after', () => {
    const now = 1_700_000_000_000;
    expect(mayReload(null, now)).toBe(true);
    expect(mayReload(String(now - 5_000), now)).toBe(false);
    expect(mayReload(String(now - reloadPause), now)).toBe(true);
  });

  it('of a page: reloads with no error on screen, and shows the error the second time', async () => {
    const reload = browser();
    const page = reloadIfMissing(() => Promise.reject(new TypeError('missing')));
    const settled = vi.fn();

    void page().then(settled, settled);
    await new Promise(done => setTimeout(done, 0));
    expect(reload).toHaveBeenCalledTimes(1);
    expect(settled).not.toHaveBeenCalled();

    await expect(page()).rejects.toThrow('missing');
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('of anything else is left to whoever asked for it', async () => {
    const reload = browser();
    await expect(reloadIfMissing(() => Promise.resolve('here'))()).resolves.toBe('here');
    expect(reload).not.toHaveBeenCalled();
  });
});
