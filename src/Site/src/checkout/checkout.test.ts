import { describe, expect, it } from 'vitest';
import { missing } from './checks';
import { checkAdmin, checkCompany } from './checks';
import { OrderError } from './payment';
import { isExpiredPartnerLink } from './PartnerPurchase';
import { linkTicket } from './ticket';
import { inWords, waysOf } from './ways';

describe('the ways to pay', () => {
  const all = { on: true, pix: true, boleto: true, card: true, test: false };

  it('are the ones turned on, Pix and card before the boleto', () => {
    expect(waysOf(all)).toEqual(['pix', 'card', 'boleto']);
    expect(waysOf({ ...all, card: false })).toEqual(['pix', 'boleto']);
    expect(waysOf({ ...all, on: false })).toEqual([]);
    expect(waysOf(null)).toEqual([]);
  });

  it('are said in a sentence', () => {
    expect(inWords(waysOf(all))).toBe('Pix, cartão de crédito ou boleto');
    expect(inWords(['pix'])).toBe('Pix');
    expect(inWords([])).toBe('');
  });
});

describe('the links of the checkout', () => {
  it('carry the ticket after the #, or in the query as the old ones did', () => {
    expect(linkTicket('', '#renovar=a%2Bb%3D', 'renovar')).toBe('a+b=');
    expect(linkTicket('?plano=Diamante', '#parceiro=xyz', 'parceiro')).toBe('xyz');
    expect(linkTicket('?renovar=old', '', 'renovar')).toBe('old');
    expect(linkTicket('?plano=Ouro', '', 'renovar')).toBeNull();
  });

  it('are ended only when the server says so', () => {
    expect(isExpiredPartnerLink(new OrderError('order.partner.invalid', ''))).toBe(true);
    expect(['offline', '429', '503'].map(code => isExpiredPartnerLink(new OrderError(code, '')))).toEqual([false, false, false]);
  });
});

describe('the steps of the checkout', () => {
  it('ask for what is missing', () => {
    expect(Object.keys(checkCompany({ cnpj: '', company: ' ', address: 'www' }, false))).toEqual(['cnpj', 'company', 'key']);
    expect(checkCompany({ cnpj: '11.222.333/0001-81', company: '', address: '' }, true)).toEqual({});
    expect(Object.keys(checkAdmin({ name: 'A', email: 'a', phone: '1', terms: false }))).toEqual(['name', 'email', 'phone', 'terms']);
  });
});

describe('a step reached with something missing before it', () => {
  const company = { cnpj: '11.222.333/0001-81', company: 'Boa Safra', address: 'boa-safra' };
  const admin = { name: 'Ana', email: 'ana@empresa.test', phone: '(31) 99999-0000', terms: true };

  it('leads back to the step that is missing', () => {
    expect(missing(3, company, false, admin)).toBeNull();
    expect(missing(3, company, false, { ...admin, terms: false })?.step).toBe(2);
    expect(missing(3, { ...company, company: '' }, false, admin)?.step).toBe(1);
    expect(missing(2, { ...company, cnpj: '' }, false, admin)?.step).toBe(1);
    expect(missing(1, { ...company, cnpj: '' }, false, admin)).toBeNull();
  });
});
