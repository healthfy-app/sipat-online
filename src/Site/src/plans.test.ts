import { afterEach, describe, expect, it } from 'vitest';
import { atResale, bracketOf, bracketText, brackets, peopleFrom, planNames, priceOf, priceText, prices, sellAt, type PriceValues } from './plans';
import { limits } from './lib/limits';

afterEach(() => sellAt('cliente'));

describe('a number of people', () => {
  it('pays the first bracket at or above it', () => {
    expect([1, 50, 51, 500, 501, 1001, 2000].map(bracketOf)).toEqual([50, 50, 100, 500, 600, 1500, 2000]);
    expect(bracketOf(2001)).toBeNull();
  });

  it('is read from the digits typed, with or without the thousands dot', () => {
    expect(['1500', '1.500', '1 500', '1,500', ''].map(peopleFrom)).toEqual([1500, 1500, 1500, 1500, 1]);
    expect(peopleFrom('0')).toBe(1);
    expect(peopleFrom('99999999')).toBe(limits.quotePeople);
  });

  it('is said with its bracket', () => {
    expect(bracketText(1500)).toBe('até 1.500 pessoas');
    expect(bracketText(2001)).toBe('mais de 2.000 pessoas');
  });
});

describe('the price', () => {
  it('rises with the bracket and with the plan', () => {
    for (const plan of planNames) {
      const values = brackets.map(top => prices[plan][top]);
      expect(values).toEqual([...values].sort((a, b) => a - b));
    }
    for (const top of brackets) {
      const values = planNames.map(plan => prices[plan][top]);
      expect(values).toEqual([...values].sort((a, b) => a - b));
    }
  });

  it('is a proposal above the largest bracket', () => {
    expect(priceOf('Ouro', 2001)).toEqual({ kind: 'proposal' });
    expect(priceText(priceOf('Ouro', 2001))).toBe('Sob proposta');
    expect(priceText(priceOf('Ouro', 200)).replace(/\s/g, ' ')).toBe('R$ 1.780');
  });

  it('is the table of the partner only while that purchase is on screen', () => {
    const partner = Object.fromEntries(planNames.map(plan => [plan, Object.fromEntries(brackets.map(top => [top, 10]))])) as PriceValues;
    sellAt('revenda', partner);
    expect(atResale()).toBe(true);
    expect(priceOf('Ouro', 200)).toEqual({ kind: 'value', value: 10 });
    // the landing page names its table, so it never shows the partner's
    expect(priceOf('Ouro', 200, 'cliente')).toEqual({ kind: 'value', value: 1780 });
    sellAt('cliente');
    expect(atResale()).toBe(false);
    expect(priceOf('Ouro', 200)).toEqual({ kind: 'value', value: 1780 });
  });
});
