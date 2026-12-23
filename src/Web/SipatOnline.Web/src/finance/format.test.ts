import { describe, expect, it } from 'vitest';
import type { FinanceReport, PriceBracket } from '@/api';
import { salesSheet } from './exportSheet';
import { salesHistory } from './salesHistory';
import { monthText, parseMoney, perPerson, saleStatus, sitePriceOf } from './format';
import { dayLabel } from '@/access/dates';

const prices: PriceBracket[] = [
  { top: 50, values: { Bronze: 100, Prata: 200, Ouro: 300, Diamante: 400 } },
  { top: 150, values: { Bronze: 500, Prata: 600, Ouro: 700, Diamante: 800 } },
];

describe('the money someone types', () => {
  it.each([
    ['3.000,00', 3000], ['3000,5', 3000.5], ['R$ 1.250', 1250], ['3000.50', 3000.5], ['1.234.567,89', 1234567.89], ['7', 7], ['1.5', 1.5],
  ])('reads %s as %d', (text, value) => expect(parseMoney(text)).toBe(value));

  it.each(['', 'abc', '0', '0,00', '12,345', '1.2.3', '-5', '1,2,3'])('refuses "%s"', text => expect(parseMoney(text)).toBeNull());
});

describe('the words of the finance', () => {
  it('writes a day and a month without doing the calendar', () => {
    expect(dayLabel('2026-12-05')).toBe('05/12/2026');
    expect(monthText(2027, 12)).toBe('dez/27');
  });

  it('has a value per person only where there are people', () => {
    expect(perPerson(3000, 150)).toBe(20);
    expect(perPerson(3000, 0)).toBeNull();
  });

  it("finds the site's price by the plan and the people, and none above the table", () => {
    expect(sitePriceOf(prices, 'Prata', 50)).toEqual({ top: 50, value: 200 });
    expect(sitePriceOf(prices, 'Ouro', 51)).toEqual({ top: 150, value: 700 });
    expect(sitePriceOf(prices, 'Ouro', 151)).toBeNull();
    expect(sitePriceOf(prices, null, 50)).toBeNull();
  });

  it('calls late what was due before today and did not come in', () => {
    expect(saleStatus({ received: true, day: '2026-01-10' }, '2026-12-12')).toBe('received');
    expect(saleStatus({ received: false, day: '2026-12-11' }, '2026-12-12')).toBe('late');
    expect(saleStatus({ received: false, day: '2026-12-12' }, '2026-12-12')).toBe('due');
  });
});

describe('the sheet of the year', () => {
  it('has a line per sale, and a name that would be a formula stays text', () => {
    const report = {
      year: 2026, today: '2026-12-12',
      companies: [{
        id: 'a', name: '=SOMA(A1)', plan: 'Prata', isActive: true, people: 150, received: 3000, toReceive: 0, sitePrice: 600,
        sales: [{ id: 's1', origin: 'Direct', day: '2026-03-02', value: 3000, people: 150, received: true, note: 'Fechada "por telefone"', number: null }],
      }],
    } as unknown as FinanceReport;
    const [head, line] = salesSheet(salesHistory(report, [])).replace('﻿', '').split('\r\n');
    expect(head).toBe('"Empresa";"Origem";"Data";"Valor (R$)";"Pessoas";"Valor por pessoa (R$)";"Situação";"Pedido do site";"Observação";"CNPJ";"Comprador";"E-mail";"Telefone"');
    expect(line).toBe('"\'=SOMA(A1)";"Por fora";"02/03/2026";"3000,00";"150";"20,00";"Recebido";"";"Fechada ""por telefone""";"";"";"";""');
  });
});
