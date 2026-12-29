/**
 * The One Euro filter: steady when what is followed is still, quick when it moves. A plain average would either shake or
 * lag. https://gery.casiez.net/1euro/
 */
export function createSmoother(steady = 1.4, quick = 2) {
  let value: number | null = null;
  let speed = 0;
  let last = 0;
  const share = (cutoff: number, seconds: number) => 1 / (1 + 1 / (2 * Math.PI * cutoff * seconds));
  return (next: number, now: number) => {
    if (value === null) { value = next; last = now; return next; }
    const seconds = Math.max(1, now - last) / 1000;
    last = now;
    speed += share(1, seconds) * ((next - value) / seconds - speed);
    value += share(steady + quick * Math.abs(speed), seconds) * (next - value);
    return value;
  };
}

/**
 * Choosing by holding: the same choice, kept for `hold` milliseconds. A blink of the camera shorter than `grace` does
 * not spoil it, and after a choice the person has to let go before the next, so one gesture never answers twice.
 */
export function createHold<Choice>(hold: number, grace = 180) {
  let candidate: Choice | null = null;
  let start = 0;
  let seen = 0;
  let spent = false;
  return {
    push(choice: Choice | null, now: number): { choice: Choice | null; fill: number; done: boolean } {
      if (choice !== null && choice === candidate) seen = now;
      else if (candidate === null || now - seen > grace) { candidate = choice; start = now; seen = now; spent = false; }
      if (candidate === null || spent) return { choice: null, fill: 0, done: false };
      const fill = Math.min(1, (now - start) / hold);
      spent = fill === 1;
      return { choice: candidate, fill, done: spent };
    },
    /** What is being held now no longer counts: the person has to let go first. */
    spend() { spent = candidate !== null; },
  };
}
