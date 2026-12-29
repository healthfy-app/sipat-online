/** The pace of the stage: how often it is drawn, and whether the device keeps up with it. In milliseconds. */

/** a fast screen asks for more drawings than anybody sees: some sixty a second are enough */
const enough = 10.5;
/** drawings further apart than this are late (a phone saving its battery takes 33 between them), and so much of late ones is too much */
const slow = 38;
const tooLate = 2_000;
/** a drawing that took longer than this was held by something else, and counts as this */
const longest = 200;

interface PaceOptions {
  /** something else is keeping the page busy now: a drawing that waits for it says nothing of the device */
  busy(): boolean;
  /** the device does not keep up */
  onBehind(): void;
}

export function createPace({ busy, onBehind }: PaceOptions) {
  let last = performance.now();
  let late = 0;
  return {
    /** How long it has been since the last drawing, when it is time for another; 0 when it is not. */
    due(now: number): number {
      const gap = now - last;
      if (gap < enough) return 0;
      last = now;
      return gap;
    },
    /** One more drawing, this long after the one before. */
    count(gap: number) {
      if (busy()) return;
      late = gap > slow ? late + Math.min(gap, longest) : Math.max(0, late - gap * 2);
      if (late < tooLate) return;
      late = 0;
      onBehind();
    },
  };
}
