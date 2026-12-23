import { describe, expect, it } from 'vitest';
import { entryRow as row } from '@/test/entryRow';
import { byPlace, entryHint, noteOf, numbersOf, paymentChoices, paymentHint, paymentLook, placeOf, since } from './entryStatus';

const paid = { payment: 'Paid', paidAt: '2026-12-14T12:00:00Z' } as const;
const ids = (rows: { id: string }[]) => rows.map(item => item.id);

describe('where a company is on the screen', () => {
  it('keeps who was let in among the pending ones until it pays', () => {
    expect(placeOf(row())).toBe('deciding');
    expect(placeOf(row({ entry: 'Allowed' }))).toBe('owing');
    expect(placeOf(row({ entry: 'Allowed', ...paid }))).toBe('settled');
  });

  it('closes the ones kept out or given back, and brings back who paid after being kept out', () => {
    expect(placeOf(row({ entry: 'Blocked' }))).toBe('closed');
    expect(placeOf(row({ entry: 'Blocked', ...paid }))).toBe('closed');
    expect(placeOf(row({ entry: 'Blocked', ...paid, paidAfterBlocked: true }))).toBe('deciding');
    expect(placeOf(row({ entry: 'Waiting', payment: 'Refunded' }))).toBe('closed');
  });

  it('puts who is at the door first, and the late ones before the ones on time', () => {
    const places = byPlace([
      row({ id: 'no password', companyId: null, entryAt: null, createdAt: '2026-12-01T00:00:00Z' }), row({ id: 'second', entryAt: '2026-12-14T11:05:00Z' }), row({ id: 'first', entryAt: '2026-12-13T09:00:00Z' }),
      row({ id: 'on time', entry: 'Allowed' }), row({ id: 'late', entry: 'Allowed', overdue: true, boleto: { text: '', dueOn: '2026-12-10', lastDay: null, over: false } }), row({ id: 'by Pix now', entry: 'Allowed', boleto: null, method: 'Pix' }),
    ]);
    expect(ids(places.deciding)).toEqual(['first', 'second', 'no password']);
    expect(ids(places.owing)).toEqual(['late', 'on time', 'by Pix now']);
  });
});

describe('the numbers at the top', () => {
  it('counts as owed only what is of a company already inside', () => {
    const numbers = numbersOf(byPlace([
      row({ id: 'a' }), row({ id: 'b', companyId: null }), row({ id: 'c', entry: 'Allowed', value: 600 }), row({ id: 'd', entry: 'Allowed', value: 900, overdue: true }),
      row({ id: 'e', entry: 'Allowed', companyId: null, value: 5000 }), row({ id: 'f', entry: 'Allowed', ...paid }),
    ]));
    expect(numbers).toEqual({ ready: 1, unready: 1, settled: 1, due: { count: 1, value: 600 }, late: { count: 1, value: 900 } });
  });
});

describe('what is said beside each status', () => {
  it('tells by whose word it is paid, and calls late what is past its day', () => {
    expect(paymentHint(row())).toBe('vence em 21/12/2026');
    expect(paymentHint(row({ overdue: true }))).toBe('venceu em 21/12/2026');
    expect(paymentLook(row({ overdue: true })).name).toBe('Vencido');
    expect(paymentHint(row({ method: 'Pix', boleto: null }))).toBe('trocou para Pix');
    expect(paymentHint(row(paid))).toBe('em 14/12/2026, pelo Asaas');
    expect(paymentHint(row({ ...paid, paidByHand: true }))).toBe('em 14/12/2026, pela operação');
    expect(entryHint(row({ companyId: null }))).toBe('sem a senha criada');
    expect(entryHint(row({ entry: 'Allowed', entryAt: '2026-12-15T01:00:00Z' }))).toBe('em 14/12/2026');
  });

  it('says how long ago while it is recent, and the day after that', () => {
    const now = Date.parse('2026-12-14T12:00:00Z');
    expect(since('2026-12-14T09:00:00Z', now)).toBe('há 3 h');
    expect(since('2026-12-13T09:00:00Z', now)).toBe('ontem');
    expect(since('2026-12-10T09:00:00Z', now)).toBe('em 10/12/2026');
  });

  it('warns of what the two statuses do not say together', () => {
    expect(noteOf(row())).toBeNull();
    expect(noteOf(row({ entry: 'Blocked', ...paid, paidAfterBlocked: true }))?.text).toMatch(/^Pagou depois de bloqueada/);
    expect(noteOf(row({ entry: 'Allowed', payment: 'Refunded' }))?.warns).toBe(true);
    expect(noteOf(row({ entry: 'Allowed', overdue: true }))?.text).toBe('O mesmo boleto ainda pode ser pago até 20/01/2027.');
  });

  it('tells a boleto that can no longer be paid, whether its day came or not', () => {
    const over = { ...row().boleto!, over: true };
    expect(noteOf(row({ boleto: over, overdue: true }))).toEqual({ warns: true, text: 'Este boleto não vale mais. Quem comprou gera outro na página do pedido.' });
    expect(paymentHint(row({ boleto: over, overdue: true }))).toBe('venceu em 21/12/2026');
    expect(paymentHint(row({ boleto: over }))).toBe('boleto cancelado');
    expect(paymentLook(row({ boleto: over })).name).toBe('Pendente');
    expect(noteOf(row({ boleto: over, entry: 'Blocked' }))).toBeNull();
  });

  it('calls late who came in, left the boleto and did not pay', () => {
    const left = row({ entry: 'Allowed', method: 'Pix', boleto: null, overdue: true });
    expect(paymentLook(left).name).toBe('Em atraso');
    expect(noteOf(left)).toEqual({ warns: true, text: 'Trocou o boleto pelo Pix e ainda não pagou.' });
  });
});

describe('the statuses the operation may put', () => {
  const refused = (over: Parameters<typeof row>[0]) => paymentChoices(row(over)).filter(choice => choice.refused).map(choice => choice.value);

  it('gives back only what was paid, and never takes back what Asaas confirmed', () => {
    expect(refused({})).toEqual(['Refunded']);
    expect(refused(paid)).toEqual(['Pending']);
    expect(refused({ ...paid, paidByHand: true })).toEqual([]);
  });
});
