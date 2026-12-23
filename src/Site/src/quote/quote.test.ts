import { afterEach, describe, expect, it } from 'vitest';
import { brackets, planNames, sellAt, type PriceValues } from '../plans';
import { conditions, included, makeQuote, money, noClient, validDays } from './quote';
import { reopened } from './reopened';

afterEach(() => sellAt('cliente'));

const issued = new Date(2026, 11, 23, 12);

describe('the quote', () => {
  it('takes the price of the bracket and holds it for its days', () => {
    const quote = makeQuote('Ouro', 180, noClient, false, issued)!;
    expect([quote.top, quote.value]).toEqual([200, 1780]);
    expect(quote.number).toMatch(/^20261223-OURO-200-[A-Z2-9]{3}$/);
    expect((quote.validUntil.getTime() - issued.getTime()) / 86_400_000).toBe(validDays);
    expect(conditions(quote)[0]).toEqual(['Pagamento', 'À vista, com Pix ou cartão de crédito.']);
    expect(money(quote.value)).toBe('R$ 1.780,00');
  });

  it('lists everything the plan and those before it include', () =>
    expect(included('Diamante').length).toBeGreaterThan(included('Bronze').length));

  it('is not made above the largest bracket, nor at the table of a partner', () => {
    expect(makeQuote('Ouro', 2001, noClient, false, issued)).toBeNull();
    sellAt('revenda', Object.fromEntries(planNames.map(plan => [plan, Object.fromEntries(brackets.map(top => [top, 10]))])) as PriceValues);
    expect(makeQuote('Ouro', 200, noClient, false, issued)).toBeNull();
  });

  it('keeps what was written in the dialog when it opens again, unless whoever opens it knows better', () => {
    const kept = { company: 'Empresa antiga', cnpj: '11.222.333/0001-81', name: 'Ana', email: 'ana@empresa.test' };
    expect(reopened(kept, noClient)).toEqual(kept);
    expect(reopened(kept, { company: 'Boa Safra', cnpj: '44.555.666/0001-81', name: 'Bia', email: '' }))
      .toEqual({ company: 'Boa Safra', cnpj: '44.555.666/0001-81', name: 'Bia', email: 'ana@empresa.test' });
    // another CNPJ and no name yet: the name of the company before does not stay beside it
    expect(reopened(kept, { company: '', cnpj: '44.555.666/0001-81', name: '', email: '' }).company).toBe('');
  });
});
