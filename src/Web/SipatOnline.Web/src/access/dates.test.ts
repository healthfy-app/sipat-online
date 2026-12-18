import { describe, expect, it } from 'vitest';
import { lastDayOf, trainingEnded } from './dates';

// the panel saves a training whose last day is 11/01 as ending at 12/01 00:00 UTC, 21:00 of the 11th in Brasília
const endsAt = '2027-01-12T00:00:00.000Z';

describe('the end of a training, in Brasília', () => {
  it('its last day is the Brasília day before it ends', () => {
    expect(lastDayOf(endsAt)).toBe('2027-01-11');
    expect(lastDayOf('2027-01-12T03:00:00.000Z')).toBe('2027-01-11');
  });

  it.each([
    ['20:59', '2027-01-11T23:59:00Z'],
    ['21:00', '2027-01-12T00:00:00Z'],
    ['23:59', '2027-01-12T02:59:00Z'],
  ])('is still running at %s of its last day', (_, now) => expect(trainingEnded(endsAt, new Date(now))).toBe(false));

  it('is over from the Brasília midnight after its last day', () =>
    expect(trainingEnded(endsAt, new Date('2027-01-12T03:00:00Z'))).toBe(true));
});
