/**
 * Runs `work` once the page has nothing more urgent to do, `atMost` this many milliseconds from now; where the browser
 * does not say when it is idle, after `otherwise`. Gives back how to call it off.
 */
export function whenIdle(work: () => void, atMost = 4_000, otherwise = 2_000): () => void {
  if (typeof window.requestIdleCallback === 'function') {
    const id = window.requestIdleCallback(work, { timeout: atMost });
    return () => window.cancelIdleCallback(id);
  }
  const timer = window.setTimeout(work, otherwise);
  return () => window.clearTimeout(timer);
}
