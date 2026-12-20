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
