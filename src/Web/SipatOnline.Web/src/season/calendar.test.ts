import { describe, expect, it } from 'vitest';
import { nextChange, seasonAsked, seasonAt, yearWished } from './calendar';

/** A moment of the clock of Brasília. */
const brasilia = (moment: string) => new Date(`${moment}-03:00`);

describe('the season of the year', () => {
  it.each([
    ['2026-11-30T23:59:59', null],
    ['2026-12-01T00:00:00', 'natal'],
    ['2026-12-31T23:59:59', 'natal'],
    ['2027-01-01T00:00:00', 'ano-novo'],
    ['2027-01-02T23:59:59', 'ano-novo'],
    ['2027-01-03T00:00:00', null],
    ['2027-06-24T12:00:00', null],
    ['2027-12-01T00:00:00', 'natal'],
  ])('at %s in Brasília it is %s', (moment, season) => {
    expect(seasonAt(brasilia(moment))).toBe(season);
  });

  it.each([
    ['2026-12-25T12:00:00', '2027-01-01T00:00:00'],
    ['2027-01-01T00:00:00', '2027-01-03T00:00:00'],
    ['2027-01-03T00:00:00', '2027-12-01T00:00:00'],
    ['2027-12-01T00:00:00', '2028-01-01T00:00:00'],
  ])('from %s it changes at %s', (moment, change) => {
    expect(nextChange(brasilia(moment))).toEqual(brasilia(change));
  });
});

describe('the year that is wished', () => {
  it.each([
    ['2026-12-25T12:00:00', 2027],
    ['2026-12-31T23:59:59', 2027],
    ['2027-01-01T00:00:00', 2027],
    ['2027-01-02T23:59:59', 2027],
  ])('at %s in Brasília it is %s', (moment, year) => {
    expect(yearWished(brasilia(moment))).toBe(year);
  });
});

describe('the season asked for in the address', () => {
  it.each([
    ['?tema=natal', 'natal'],
    ['?tema=ano-novo', 'ano-novo'],
    ['?tema=nenhum', null],
    ['?tema=carnaval', undefined],
    ['', undefined],
  ])('%s', (search, season) => {
    expect(seasonAsked(search)).toBe(season);
  });
});
