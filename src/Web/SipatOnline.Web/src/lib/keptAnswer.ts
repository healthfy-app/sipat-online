/**
 * One answer of the server per person, kept in memory for a short while: the pages that show it share it as the person
 * moves between them, instead of each asking again (as useMyDraws does). A failed one is not kept.
 */
export function keptAnswer<T>(ask: () => Promise<T>, freshMs = 60_000) {
  let kept: { who: string; at: number; answer: Promise<T> } | null = null;
  return {
    ask(who = ''): Promise<T> {
      if (kept && kept.who === who && Date.now() - kept.at < freshMs) return kept.answer;
      const asked = { who, at: Date.now(), answer: ask() };
      kept = asked;
      asked.answer.catch(() => { if (kept === asked) kept = null; });
      return asked.answer;
    },
    /** Something changed it: the next page that shows it asks the server again. */
    forget() { kept = null; },
  };
}
