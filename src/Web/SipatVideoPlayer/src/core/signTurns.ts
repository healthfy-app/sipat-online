// Which sentence the avatar has: what it was handed last, whether it is still signing it, and when it finished.

import { nextSentence, sentenceInOrder, type SignCue } from './signs';

/**
 * How long the avatar may go without finishing a sign before the next sentence goes anyway (ms). Its longest sign is
 * a name spelled letter by letter: eleven letters take it seven seconds, thirty take it this long.
 */
const stuckMs = 20_000;
/** A sentence cannot be finished this soon after it is handed (ms): the avatar takes over a second to begin. */
const settleMs = 500;
/** Back on a page that was out of view: a sentence the video left this far behind is dropped (s). */
const staleSeconds = 5;

export function createSignTurns() {
  // the last sentence handed, whether the avatar is still signing it, when it was handed and when the avatar last
  // finished one of its signs
  let last = -1;
  let busy = false;
  let handedAt = 0;
  let movedAt = 0;

  return {
    last: () => last,
    busy: () => busy,
    /** How long ago the sentence was handed (ms). */
    since: () => Date.now() - handedAt,
    /** The avatar is taken as moving from now: its time to finish a sign starts again. */
    moved() { movedAt = Date.now(); },
    free() { busy = false; },
    forget() { last = -1; busy = false; },
    /** The text of the sentence whose moment this is, when the avatar can take it, and null otherwise. */
    hand(sentences: SignCue[], { time, lead, inOrder }: { time: number; lead: number; inOrder: boolean }): string | null {
      // an avatar that never says it finished (a sign that did not come) does not hold the next sentences forever
      if (busy && Date.now() - movedAt >= stuckMs) busy = false;
      if (busy) return null;
      const next = inOrder ? sentenceInOrder(sentences, last, time, lead) : nextSentence(sentences, last, time, lead);
      if (!next || time < next.handAt) return null;
      last = next.index;
      busy = true;
      handedAt = movedAt = Date.now();
      return sentences[next.index].text;
    },
    /** What the avatar said of the sentence it has. True when that says it finished it. */
    finished(event: unknown, data: unknown[]): boolean {
      // a new sentence starts with the avatar saying it stopped the old one: that is not the end of the new one
      const settled = Date.now() - handedAt > settleMs;
      if (event === 'counter_gloss') {
        movedAt = Date.now();
        // how many signs it finished, and how many the sentence has
        return settled && Number(data[1]) > 0 && Number(data[0]) >= Number(data[1]);
      }
      return event === 'on_playing_state_change' && settled && data[0] !== 'True';
    },
    /** The video went far past the sentence the avatar still has: it is dropped. */
    leftBehind(sentences: SignCue[], time: number, rate: number): boolean {
      if (!busy || time <= sentences[last].end + staleSeconds * rate) return false;
      busy = false;
      return true;
    },
  };
}
