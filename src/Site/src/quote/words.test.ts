import { describe, expect, it } from 'vitest';
import { inWords } from './words';

describe('the total in words', () => {
  // the same cases the server's MoneyInWords is tested with
  it.each([
    [1186, 'mil cento e oitenta e seis reais'],
    [6060, 'seis mil e sessenta reais'],
    [2500, 'dois mil e quinhentos reais'],
    [100, 'cem reais'],
    [1, 'um real'],
  ])('writes %i', (value, words) => expect(inWords(value)).toBe(words));

  it('writes nothing outside what it knows', () => expect([0, 1.5, 1_000_000].map(inWords)).toEqual(['', '', '']));
});
