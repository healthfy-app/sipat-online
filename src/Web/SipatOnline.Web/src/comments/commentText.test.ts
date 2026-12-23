import { describe, expect, it } from 'vitest';
import { commentTime } from './commentText';

describe('commentTime', () => {
  it('turns the day at the midnight of Brasília', () => {
    const now = new Date('2026-12-08T12:00:00-03:00');
    expect(commentTime('2026-12-07T23:30:00-03:00', now)).toBe('ontem às 23:30');
    expect(commentTime('2026-12-08T00:30:00-03:00', now)).toBe('hoje às 00:30');
  });
});
