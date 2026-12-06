/** One sentence of the video as the signs of Libras (the gloss the avatar plays), with the time it is spoken at. */
export interface SignCue { start: number; end: number; text: string }

/** The slowest and the fastest the avatar signs, and the step between them (the ones its own controls offer). */
export const signSpeed = { slowest: 1, fastest: 2.5, step: 0.5, first: 1.5 } as const;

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

/**
 * The avatar has its own pace. A sentence cut short by the next one makes it sign a step faster; two in a row that
 * ended with time to spare bring it a step back.
 */
export function nextSignSpeed(speed: number, cut: boolean, calm: number): number {
  if (cut) return Math.min(signSpeed.fastest, speed + signSpeed.step);
  return calm >= 2 ? Math.max(signSpeed.slowest, speed - signSpeed.step) : speed;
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
