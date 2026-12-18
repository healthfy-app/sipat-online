import { describe, expect, it } from 'vitest';
import { fitSignSpeed, learnSecondsPerSign, parseSignCues, signCueAt, signWindow, signWork } from '../../src/core/signs';

const vtt = 'WEBVTT\n\n00:00:01.000 --> 00:00:03.500\nUSAR CAPACETE\n\n1:00:04,000 --> 1:00:06,000\nENTRAR\nOBRA\n';

describe('the signs of a video', () => {
  it('reads each sentence with its time', () => {
    expect(parseSignCues(vtt)).toEqual([
      { start: 1, end: 3.5, text: 'USAR CAPACETE' },
      { start: 3604, end: 3606, text: 'ENTRAR OBRA' },
    ]);
  });

  it('finds the sentence being spoken, and none between two', () => {
    const cues = parseSignCues(vtt);
    expect(signCueAt(cues, 0.5)).toBe(-1);
    expect(signCueAt(cues, 1)).toBe(0);
    expect(signCueAt(cues, 3.5)).toBe(-1);
    expect(signCueAt(cues, 3605)).toBe(1);
  });

  it('signs each sentence at the speed that fits it in its time', () => {
    expect(fitSignSpeed(2, 4, 0.9)).toBe(1);
    expect(fitSignSpeed(6, 3, 0.9)).toBe(2);
    expect(fitSignSpeed(20, 2, 0.9)).toBe(2.5);
    expect(fitSignSpeed(3, 0, 0.9)).toBe(2.5);
  });

  it('counts a word with no sign as the time the avatar takes to spell it', () => {
    const has = (name: string) => name !== 'EPI' && name !== 'NR';
    expect(signWork('USAR CAPACETE')).toBe(2);
    expect(signWork('USAR CAPACETE', has)).toBe(2);
    expect(signWork('USAR NR TRINTAECINCO', name => name === 'USAR')).toBe(1 + 1 + 12 / 3);
  });

  it('learns the pace of the avatar a little at a time', () => {
    expect(learnSecondsPerSign(0.9, 4, 3, 1.5)).toBeCloseTo(0.9 * 0.7 + 1.125 * 0.3);
    expect(learnSecondsPerSign(0.9, 1, 3, 1.5)).toBe(0.9);
    expect(learnSecondsPerSign(0.9, 4, 60, 2)).toBe(0.9);
  });

  it('gives a sentence the time until the next one, and at most a second past its end', () => {
    const cues = parseSignCues(vtt);
    expect(signWindow(cues, 0, 1)).toBe(3.5);
    expect(signWindow(cues, 1, 3604)).toBe(3);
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
