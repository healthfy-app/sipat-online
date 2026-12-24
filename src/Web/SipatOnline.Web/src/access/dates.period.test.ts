import { describe, expect, it } from 'vitest';
import { trainingEnded, trainingStarted } from './dates';

describe('the period of a training', () => {
  // the last day is 24/12; at 21h of Brasília it is already 25/12 in UTC
  it('is open until the Brasília midnight after its last day, and not before the one that starts it', () => {
    const at21 = new Date('2026-12-25T00:00:00Z');
    expect(trainingEnded('2026-12-25T00:00:00Z', at21)).toBe(false);
    expect(trainingEnded('2026-12-25T00:00:00Z', new Date('2026-12-25T03:00:00Z'))).toBe(true);
    expect(trainingStarted('2026-12-25T00:00:00Z', at21)).toBe(false);
    expect(trainingStarted('2026-12-25T00:00:00Z', new Date('2026-12-25T03:00:00Z'))).toBe(true);
  });
});
