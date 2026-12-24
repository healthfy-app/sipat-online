/**
 * What a page last showed to each person, kept on this device: the next visit opens on it at once, and the server's
 * answer takes its place a moment later. `read` gives null where nothing (or nothing `valid`) is kept, and the page
 * waits for the answer. A copy that should leave with the person is named in `personalCopies` (api/session.ts).
 */
export function deviceCopy<T>(name: string, valid: (kept: T) => boolean) {
  return {
    read(who?: string): T | null {
      if (!who) return null;
      try {
        const kept = JSON.parse(localStorage.getItem(name + who) ?? 'null') as T | null;
        return kept !== null && valid(kept) ? kept : null;
      } catch { return null; }
    },
    /** Null: there is nothing to show any more. */
    write(who: string | undefined, shown: T | null) {
      if (!who) return;
      try {
        if (shown === null) localStorage.removeItem(name + who);
        else localStorage.setItem(name + who, JSON.stringify(shown));
      } catch { /* no room or private mode: the page waits for the answer next time */ }
    },
  };
}
