/**
 * One sentence of the video as the signs of Libras (the gloss the avatar plays), with the time it is spoken at and,
 * once the dictionary is known, how much signing it is (see signWork).
 */
export interface SignCue { start: number; end: number; text: string; work?: number }

/** The slowest and the fastest the avatar signs, and the step the speed moves by. */
export const signSpeed = { slowest: 1, fastest: 2.5, step: 0.25, first: 1.5 } as const;

/** How long one sign takes the avatar at speed 1 before its own pace has been measured (s). */
export const firstSecondsPerSign = 0.9;

/**
 * How much signing a sentence is: one for each sign, and more for a word with no sign, which the avatar spells
 * letter by letter (about three letters take as long as one sign). Without the dictionary every word counts one.
 */
export function signWork(text: string, has?: (name: string) => boolean): number {
  let work = 0;
  for (const name of text.split(' ')) {
    if (!name) continue;
    work += has && !has(name) ? Math.max(1, name.length / 3) : 1;
  }
  return work;
}

/**
 * The speed that makes `work` fit in the `seconds` the video gives it: the slowest when there is time to spare, the
 * fastest when there is not, and in between in steps.
 */
export function fitSignSpeed(work: number, seconds: number, secondsPerSign: number): number {
  if (seconds <= 0) return signSpeed.fastest;
  const needed = Math.ceil(work * secondsPerSign / seconds / signSpeed.step) * signSpeed.step;
  return Math.min(signSpeed.fastest, Math.max(signSpeed.slowest, needed));
}

/**
 * What one sentence the avatar finished says of its pace: how long a sign took it at speed 1. Blended into what was
 * known, so one odd sentence (a sign that came late) does not swing it; a short or impossible one teaches nothing.
 */
export function learnSecondsPerSign(current: number, work: number, seconds: number, speed: number): number {
  if (work < 2 || seconds <= 0) return current;
  const measured = seconds * speed / work;
  if (measured < 0.2 || measured > 3) return current;
  return current * 0.7 + measured * 0.3;
}

/**
 * The time the video gives the sentences from `first` to `last` from `time` on (s of the video): until the next one
 * starts, but no more than
 * a second past the end of `last`, so a long silence does not make the avatar drag.
 */
export function signWindow(cues: SignCue[], last: number, time: number): number {
  const next = cues[last + 1]?.start ?? Number.POSITIVE_INFINITY;
  return Math.min(next, cues[last].end + 1) - time;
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

/** The sentence being spoken at `time`, or -1 between sentences. */
export function signCueAt(cues: SignCue[], time: number): number {
  let low = 0;
  let high = cues.length - 1;
  while (low <= high) {
    const middle = (low + high) >> 1;
    if (time < cues[middle].start) high = middle - 1;
    else if (time >= cues[middle].end) low = middle + 1;
    else return middle;
  }
  return -1;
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
