/** One sentence of the video as the signs of Libras (the gloss the avatar plays), with the time it is spoken at. */
export interface SignCue { start: number; end: number; text: string }

/**
 * The speed the avatar signs at, the whole video through. Its own speed 1 is slow (a sign every two seconds), and it
 * used to be hurried to 2.5 in the middle of a sentence to catch up with the speech: hard to read, and still late.
 * One calm speed, never changed, is what a person reading signs can follow.
 */
export const signPace = 1.5;

/**
 * How long the avatar takes from being handed a sentence to its first movement (s), at a speed. Measured on the
 * avatar itself: about a second of its own, whatever the sentence, and the first move, which the speed shortens.
 * A sentence is handed this much before it is spoken, so its first sign comes with its first word.
 */
export function signStartDelay(pace: number = signPace): number {
  return 0.95 + 0.42 / pace;
}

/** How long after a sentence starts to be spoken its signs may begin and still be taken as beginning with it (s). */
export const latestStart = 1.5;

/** How long the avatar stands still for a sentence about to be spoken, while another one is being spoken (s). */
export const longestWait = 1.5;

/**
 * The sentence the avatar signs next, once it is free, and the moment of the video to hand it at; `last` is the last
 * one handed and `lead` what the avatar takes to begin (s of the video). The avatar signs slower than people speak,
 * so it cannot sign every sentence of a talk: the ones it has no time for are left out whole, and a sentence it began
 * is never cut. It takes the next sentence whose signs can begin with its speech, and waits for it if it is about to
 * be spoken. If that one is still far, it does not stand still while somebody speaks: it takes the sentence being
 * spoken, as an interpreter would, as long as its signs begin before the speech of it ends.
 */
export function nextSentence(cues: SignCue[], last: number, time: number, lead: number): { index: number; handAt: number } | null {
  let onTime = last + 1;
  while (onTime < cues.length && cues[onTime].start + latestStart < time + lead) onTime++;
  const handAt = onTime < cues.length ? cues[onTime].start - lead : Infinity;
  const spoken = onTime - 1;
  if (spoken > last && handAt - time > longestWait && cues[spoken].end >= time + lead) return { index: spoken, handAt: time };
  return onTime < cues.length ? { index: onTime, handAt } : null;
}

/**
 * How long before the end of a sentence the video stops for the avatar (s): inside the sentence still, so its
 * subtitle stays on the screen while the avatar finishes it.
 */
export const waitBeforeEnd = 0.1;

/**
 * The sentence the avatar signs next when the video waits for it: every sentence, in order. Only what the video has
 * already gone through is left out (after a jump, or a page that was out of view): a sentence being spoken whose
 * signs could no longer begin before its speech ends.
 */
export function sentenceInOrder(cues: SignCue[], last: number, time: number, lead: number): { index: number; handAt: number } | null {
  let index = last + 1;
  while (index < cues.length && time > cues[index].start && cues[index].end < time + lead) index++;
  return index < cues.length ? { index, handAt: cues[index].start - lead } : null;
}

/**
 * The moment of the video to stop at until the avatar can take sentence `index`. As late as it can be: what the
 * avatar takes to begin (`lead`) before the sentence. But never in the middle of the words of the sentence before
 * it: when the two are closer than that, the video stops as that one ends, the way a speaker stops for an interpreter.
 */
export function waitPoint(cues: SignCue[], index: number, lead: number): number {
  const before = index > 0 ? Math.min(cues[index - 1].end, cues[index].start) - waitBeforeEnd : 0;
  return Math.max(0, cues[index].start - lead, before);
}

/**
 * How long before its end the video stops for the avatar to finish the last sentence (s). What comes after a video
 * (a countdown over it, the next video) would cut the avatar in the middle of it.
 */
export const waitBeforeVideoEnd = 0.4;

/** A first sign that comes this much before its word is still with it (s): a video that goes is not stopped for less. */
export const earlyStart = 0.15;

/**
 * The moment of the video to stop at while the avatar is still signing sentence `index`: as its words end, the way a
 * speaker stops for an interpreter, with its subtitle still on the screen. Never after the next sentence began, nor
 * at the very end of the video (`duration`).
 */
export function finishPoint(cues: SignCue[], index: number, duration: number): number {
  const next = index + 1 < cues.length ? cues[index + 1].start : Infinity;
  const videoEnd = Number.isFinite(duration) ? duration - waitBeforeVideoEnd : Infinity;
  return Math.max(0, Math.min(Math.min(cues[index].end, next) - waitBeforeEnd, videoEnd));
}

/** What the signing is at, at a moment of the video. */
export interface SigningMoment {
  /** The moment of the video and the video's length (s). */
  time: number;
  duration: number;
  /** What the avatar takes to begin a sentence (s of the video). */
  lead: number;
  /** The next sentence, when the avatar could not be handed it yet. */
  pending: number | null;
  /** The last sentence handed (-1: none), whether the avatar is still signing it, and how long it still takes to begin it (s). */
  handed: number;
  busy: boolean;
  beginsIn: number;
  /** The video is already stopped for the avatar. */
  held: boolean;
}

/**
 * Whether the video stops for the avatar at this moment. It stops as the words of a sentence end, until the avatar
 * has finished signing it; before a sentence the avatar could not be handed yet (it is not up); and before the one
 * it has just been handed, for as long as the avatar still takes to begin it: the first sign comes with the first
 * word. A video already stopped goes on exactly then; one that goes is not stopped for a trifle. A sentence already
 * being spoken is not waited for: its words are out.
 */
export function videoWaits(cues: SignCue[], { time, duration, lead, pending, handed, busy, beginsIn, held }: SigningMoment): boolean {
  if (busy && handed >= 0 && time >= finishPoint(cues, handed, duration)) return true;
  if (pending !== null && time >= waitPoint(cues, pending, lead)) return true;
  return handed >= 0 && time < cues[handed].start && cues[handed].start - time < beginsIn - (held ? 0 : earlyStart);
}

const fullStop = '[PONTO]';

/**
 * A sentence as it is handed to the avatar: without the full stop at its end. The avatar plays a full stop as more
 * than a second of standing still, and it already stands still between two sentences; a question mark is a sign, and
 * stays.
 */
export function withoutFullStop(signs: string): string {
  const names = signs.split(' ').filter(Boolean);
  while (names[names.length - 1] === fullStop) names.pop();
  return names.join(' ');
}

function seconds(time: string): number {
  return time.replace(',', '.').split(':').reduce((total, part) => total * 60 + Number(part), 0);
}

/** The cues of the WebVTT the server keeps the signs in: each with its text in one line. */
export function parseSignCues(vtt: string): SignCue[] {
  const cues: SignCue[] = [];
  const lines = vtt.replace(/\r\n?/g, '\n').split('\n');
  const timing = /^\s*((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})\s+-->\s+((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})/;
  for (let index = 0; index < lines.length; index++) {
    const match = timing.exec(lines[index]);
    if (!match) continue;
    const text: string[] = [];
    while (index + 1 < lines.length && lines[index + 1].trim() !== '' && !timing.test(lines[index + 1])) text.push(lines[++index].trim());
    const start = seconds(match[1]);
    const end = seconds(match[2]);
    const words = text.join(' ').replace(/\s+/g, ' ').trim();
    if (words && end > start) cues.push({ start, end, text: words });
  }
  return cues;
}

/** How far ahead of the video the signs are fetched (s): the avatar then finds each one already in the browser. */
export const signLookahead = 45;

/**
 * The signs the avatar will need from `time` to `seconds` later, in the order they come, each once and none of
 * `known` (the ones already asked for): one name per sign, as the dictionary files are named.
 */
export function signsAhead(cues: SignCue[], time: number, known: ReadonlySet<string>, seconds: number = signLookahead): string[] {
  const names: string[] = [];
  const seen = new Set<string>();
  for (const cue of cues) {
    if (cue.end <= time) continue;
    if (cue.start > time + seconds) break;
    for (const name of cue.text.split(' ')) {
      if (!name || known.has(name) || seen.has(name)) continue;
      seen.add(name);
      names.push(name);
    }
  }
  return names;
}
