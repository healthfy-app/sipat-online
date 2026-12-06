import { describe, expect, it } from 'vitest';
import { nextSignSpeed, parseSignCues, signCueAt } from '../../src/core/signs';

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

  it('signs faster when cut short and slower after two sentences with time to spare', () => {
    expect(nextSignSpeed(1.5, true, 0)).toBe(2);
    expect(nextSignSpeed(2.5, true, 0)).toBe(2.5);
    expect(nextSignSpeed(2, false, 1)).toBe(2);
    expect(nextSignSpeed(2, false, 2)).toBe(1.5);
    expect(nextSignSpeed(1, false, 5)).toBe(1);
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
