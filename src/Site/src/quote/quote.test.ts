import { afterEach, describe, expect, it } from 'vitest';
import { brackets, planNames, sellAt, type PriceValues } from '../plans';
import { conditions, included, makeQuote, money, noClient, validDays } from './quote';
import { reopened } from './reopened';

afterEach(() => sellAt('cliente'));

const issued = new Date(2026, 11, 23, 12);

/** Nothing written in the dialog by hand. */
const untouched = new Set<never>();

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

  it('keeps what was written in the dialog when it opens again', () => {
    const kept = { company: 'Outra', cnpj: '', name: 'Carlos, Compras', email: 'compras@empresa.test' };
    const known = { company: 'Boa Safra', cnpj: '', name: 'Ana', email: 'ana@empresa.test' };
    // whoever opens it knows what it knew the time before: the dialog stays as it was left
    expect(reopened(kept, known, known, untouched)).toEqual(kept);
    expect(reopened(kept, noClient, noClient, untouched)).toEqual(kept);
  });

  it('takes what changed where it was opened from since the time before', () => {
    const kept = { company: 'Empresa antiga', cnpj: '11.222.333/0001-81', name: 'Carlos', email: 'compras@empresa.test' };
    const before = { company: '', cnpj: '11.222.333/0001-81', name: 'Ana', email: 'ana@empresa.test' };
    expect(reopened(kept, { ...before, name: 'Bia' }, before, untouched)).toEqual({ ...kept, name: 'Bia' });
    // another CNPJ and no name yet: the name of the company before does not stay beside it
    expect(reopened(kept, { ...before, cnpj: '44.555.666/0001-81' }, before, untouched)).toEqual({ ...kept, cnpj: '44.555.666/0001-81', company: '' });
    // what was emptied there does not empty the dialog
    expect(reopened(kept, noClient, before, untouched)).toEqual(kept);
  });
});
