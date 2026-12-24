import { describe, expect, it } from 'vitest';
import { ago } from './signupText';

describe('ago', () => {
  it('says "ontem" only for the day before, in Brasília', () => {
    const now = Date.parse('2026-12-10T12:00:00Z');
    expect(ago('2026-12-09T03:30:00Z', now)).toBe('ontem');
    // less than 48 hours, but two days back on the calendar
    expect(ago('2026-12-08T13:00:00Z', now)).not.toBe('ontem');
  });
});
