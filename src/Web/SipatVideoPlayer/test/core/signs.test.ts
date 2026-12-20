import { describe, expect, it } from 'vitest';
import { finishPoint, waitBeforeVideoEnd, type SigningMoment,
  latestStart, longestWait, nextSentence, parseSignCues, sentenceInOrder, signPace, signStartDelay, videoWaits, waitBeforeEnd, waitPoint, withoutFullStop,
  type SignCue,
} from '../../src/core/signs';

const vtt = 'WEBVTT\n\n00:00:01.000 --> 00:00:03.500\nUSAR CAPACETE\n\n1:00:04,000 --> 1:00:06,000\nENTRAR\nOBRA\n';

describe('the signs of a video', () => {
  it('reads each sentence with its time', () => {
    expect(parseSignCues(vtt)).toEqual([
      { start: 1, end: 3.5, text: 'USAR CAPACETE' },
      { start: 3604, end: 3606, text: 'ENTRAR OBRA' },
    ]);
  });
});

describe('the pace of the avatar', () => {
  const cues: SignCue[] = [
    { start: 10, end: 13, text: 'A' }, { start: 13.5, end: 16, text: 'B' }, { start: 16.5, end: 20, text: 'C' }, { start: 40, end: 42, text: 'D' },
  ];
  const lead = 1.25;

  it('signs at one speed, the whole video through', () => {
    expect(signPace).toBe(1.5);
  });

  it('knows how long the avatar takes to begin a sentence, which is how early it is handed one', () => {
    expect(signStartDelay(1.5)).toBeCloseTo(1.23, 2);
    expect(signStartDelay(1)).toBeCloseTo(1.37, 2);
    expect(signStartDelay()).toBe(signStartDelay(signPace));
  });

  it('hands the next sentence early enough for its first sign to come with its first word', () => {
    expect(nextSentence(cues, -1, 0, lead)).toEqual({ index: 0, handAt: 8.75 });
    expect(nextSentence(cues, 0, 12, lead)).toEqual({ index: 1, handAt: 12.25 });
  });

  it('leaves out, whole, a sentence it has no time for, when the next one is about to be spoken', () => {
    // free at 15: the second sentence began at 13.5 and its signs would begin at 16.25; the third is handed in a moment
    expect(nextSentence(cues, 0, 15, lead)).toEqual({ index: 2, handAt: 15.25 });
    // a sentence that began a moment ago is still taken: its signs begin within the tolerance
    expect(nextSentence(cues, 0, 13.5 + latestStart - lead, lead)).toEqual({ index: 1, handAt: 12.25 });
    // past the tolerance it waits for the third, which is handed less than the longest wait from now
    const free = 15.25 - longestWait + 0.05;
    expect(nextSentence(cues, 0, free, lead)).toEqual({ index: 2, handAt: 15.25 });
  });

  it('does not stand still while somebody speaks: with the next sentence far, it takes the one being spoken', () => {
    // free at 17.5: the third sentence is spoken until 20 and the fourth only comes at 40
    expect(nextSentence(cues, 1, 17.5, lead)).toEqual({ index: 2, handAt: 17.5 });
    // free at 19: the signs of the third would begin at 20.25, after its speech ended; it waits for the fourth
    expect(nextSentence(cues, 1, 19, lead)).toEqual({ index: 3, handAt: 38.75 });
    // Libras turned on two seconds into a long sentence, the next one far: the long one is signed from here
    const talk: SignCue[] = [{ start: 0, end: 6, text: 'LONGA' }, { start: 9, end: 10, text: 'CURTA' }];
    expect(nextSentence(talk, -1, 2, lead)).toEqual({ index: 0, handAt: 2 });
    // never a sentence it already signed
    expect(nextSentence(cues, 2, 17.5, lead)).toEqual({ index: 3, handAt: 38.75 });
  });

  it('has nothing to hand after the last sentence, and starts over when the video goes back', () => {
    expect(nextSentence(cues, 3, 41, lead)).toBeNull();
    expect(nextSentence(cues, -1, 100, lead)).toBeNull();
    expect(nextSentence(cues, -1, 9, lead)?.index).toBe(0);
  });

  it('hands a sentence without the full stop at its end, and keeps every other mark', () => {
    expect(withoutFullStop('USAR CAPACETE [PONTO]')).toBe('USAR CAPACETE');
    expect(withoutFullStop('ENTENDER [INTERROGAÇÃO]')).toBe('ENTENDER [INTERROGAÇÃO]');
    expect(withoutFullStop('PARAR [PONTO] PENSAR [PONTO]')).toBe('PARAR [PONTO] PENSAR');
    expect(withoutFullStop('[PONTO]')).toBe('');
  });
});

describe('the signs fetched ahead of the video', () => {
  const cues = parseSignCues('WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nUSAR CAPACETE\n\n00:00:10.000 --> 00:00:12.000\nUSAR LUVA\n\n00:02:00.000 --> 00:02:02.000\nFIM\n');

  it('names each sign of the next seconds once, in order, and leaves out the ones already asked for', async () => {
    const { signsAhead } = await import('../../src/core/signs');
    expect(signsAhead(cues, 0, new Set())).toEqual(['USAR', 'CAPACETE', 'LUVA']);
    expect(signsAhead(cues, 0, new Set(['USAR']))).toEqual(['CAPACETE', 'LUVA']);
    expect(signsAhead(cues, 5, new Set())).toEqual(['USAR', 'LUVA']);
    expect(signsAhead(cues, 100, new Set())).toEqual(['FIM']);
    expect(signsAhead(cues, 0, new Set(), 5)).toEqual(['USAR', 'CAPACETE']);
  });
});

describe('the video waiting for the avatar', () => {
  const cues: SignCue[] = [
    { start: 10, end: 13, text: 'A' }, { start: 13.5, end: 16, text: 'B' }, { start: 16.5, end: 20, text: 'C' }, { start: 40, end: 42, text: 'D' },
  ];
  const lead = 1.25;

  it('signs every sentence, in order', () => {
    expect(sentenceInOrder(cues, -1, 0, lead)).toEqual({ index: 0, handAt: 8.75 });
    // the avatar took long with the first: the second is still the next, however late
    expect(sentenceInOrder(cues, 0, 13.4, lead)).toEqual({ index: 1, handAt: 12.25 });
    expect(sentenceInOrder(cues, 3, 50, lead)).toBeNull();
  });

  it('leaves out only what the video has already gone through', () => {
    // a jump to the end of the third: its signs would begin after its words
    expect(sentenceInOrder(cues, -1, 19.5, lead)).toEqual({ index: 3, handAt: 38.75 });
    // a jump to its middle: it is being spoken, and is signed
    expect(sentenceInOrder(cues, -1, 17, lead)).toEqual({ index: 2, handAt: 15.25 });
  });

  it('stops the video as a sentence ends when the next one comes right after', () => {
    // B starts half a second after A ends: the video stops inside A, not 1.25 s before B, in the middle of A's words
    expect(waitPoint(cues, 1, lead)).toBeCloseTo(13 - waitBeforeEnd);
    // D comes after a long silence: the video goes on through it, up to what the avatar takes to begin
    expect(waitPoint(cues, 3, lead)).toBeCloseTo(38.75);
    // nothing comes before the first
    expect(waitPoint(cues, 0, lead)).toBeCloseTo(8.75);
    expect(waitPoint([{ start: 0.5, end: 2, text: 'A' }], 0, lead)).toBe(0);
  });

  const at = (time: number, now: Partial<SigningMoment>): SigningMoment => ({ time, duration: 60, lead, pending: null, handed: -1, busy: false, beginsIn: 0, held: false, ...now });

  it('waits for the avatar to be free, and then for it to begin', () => {
    // the avatar is still on A when the video comes to the end of A
    expect(videoWaits(cues, at(12.8, { pending: 1, handed: 0, busy: true }))).toBe(false);
    expect(videoWaits(cues, at(12.95, { pending: 1, handed: 0, busy: true }))).toBe(true);
    // B was handed there: the avatar begins in 1.25 s, and B would be spoken in half a second
    expect(videoWaits(cues, at(12.95, { pending: 2, handed: 1, busy: true, beginsIn: 1.25, held: true }))).toBe(true);
    expect(videoWaits(cues, at(12.95, { pending: 2, handed: 1, busy: true, beginsIn: 0.5, held: true }))).toBe(false);
    // handed in time, the video never stops
    expect(videoWaits(cues, at(38.75, { handed: 3, busy: true, beginsIn: 1.25 }))).toBe(false);
  });

  it('stops as the words of a sentence end, however far the next one is', () => {
    // C ends at 20 and D only comes at 40: the video does not go on into the silence with the avatar still on C
    expect(finishPoint(cues, 2, 60)).toBeCloseTo(20 - waitBeforeEnd);
    expect(videoWaits(cues, at(19.95, { pending: 3, handed: 2, busy: true }))).toBe(true);
    // the avatar finished C: the video goes through the silence
    expect(videoWaits(cues, at(19.95, { pending: 3, handed: 2 }))).toBe(false);
  });

  it('does not end with the avatar in the middle of the last sentence', () => {
    expect(finishPoint(cues, 3, 60)).toBeCloseTo(42 - waitBeforeEnd);
    // a last sentence spoken up to the end of the video: the stop comes before the video ends
    expect(finishPoint(cues, 3, 42)).toBeCloseTo(42 - waitBeforeVideoEnd);
    // a video whose length is not known yet
    expect(finishPoint(cues, 3, NaN)).toBeCloseTo(42 - waitBeforeEnd);
    expect(videoWaits(cues, at(41.95, { handed: 3, busy: true }))).toBe(true);
    expect(videoWaits(cues, at(41.95, { handed: 3 }))).toBe(false);
  });

  it('is not stopped for a trifle, but once stopped waits the whole time', () => {
    // D was handed a tenth of a second late
    expect(videoWaits(cues, at(38.85, { handed: 3, busy: true, beginsIn: 1.25 }))).toBe(false);
    expect(videoWaits(cues, at(38.85, { handed: 3, busy: true, beginsIn: 1.25, held: true }))).toBe(true);
    // and half a second late
    expect(videoWaits(cues, at(39.25, { handed: 3, busy: true, beginsIn: 1.25 }))).toBe(true);
  });

  it('does not stop for a sentence already being spoken', () => {
    expect(videoWaits(cues, at(17, { pending: 3, handed: 2, busy: true, beginsIn: 1.25, held: true }))).toBe(false);
  });
});
