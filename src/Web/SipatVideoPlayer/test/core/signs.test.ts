import { describe, expect, it } from 'vitest';
import { latestStart, longestWait, nextSentence, parseSignCues, signPace, signStartDelay, withoutFullStop, type SignCue } from '../../src/core/signs';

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
