import { describe, expect, it } from 'vitest';
import { entryRow as row } from '@/test/entryRow';
import { askingOf, doneOf } from './entryWords';

const paid = { payment: 'Paid', paidAt: '2026-12-14T12:00:00Z' } as const;
const letIn = (over: Parameters<typeof row>[0] = {}) => doneOf({ row: row(over), what: 'entry', to: 'Allowed' });
const points = (over: Parameters<typeof row>[0], to: 'Waiting' | 'Blocked') => askingOf({ row: row(over), what: 'entry', to })?.points.join(' ');

describe('what is told once a company was let in', () => {
  it('promises an e-mail only to who gets one', () => {
    expect(letIn(paid)).toBe('A Boa Safra foi liberada. O endereço abre em até 10 minutos, e Ana Lima recebe o aviso por e-mail.');
    expect(letIn({ ...paid, companyId: null })).toBe('A Boa Safra foi liberada. O portal abre assim que a senha for criada, e Ana Lima recebe o link por e-mail.');
    expect(letIn({ companyId: null })).toBe('A Boa Safra foi liberada. O portal abre assim que a senha for criada. O pagamento continua pendente.');
    expect(letIn({ payment: 'Refunded' })).toBe('A Boa Safra foi liberada. O endereço abre em até 10 minutos.');
    expect(letIn({ payment: 'Refunded', companyId: null })).toBe('A Boa Safra foi liberada.');
  });
});

describe('what is asked before a door is closed', () => {
  it('says that a payment opens a door that only waits, and not one that was closed', () => {
    expect(points({ entry: 'Allowed' }, 'Waiting')).toContain('Se for confirmado, a entrada é liberada sozinha.');
    expect(points({ entry: 'Allowed', ...paid }, 'Waiting')).toContain('O pagamento continua como está.');
    expect(points({ entry: 'Allowed' }, 'Blocked')).toContain('O boleto continua valendo no banco.');
  });

  it('says nothing of a boleto that can no longer be paid', () => {
    expect(points({ entry: 'Allowed', boleto: { ...row().boleto!, over: true } }, 'Blocked')).not.toContain('O boleto continua valendo');
  });
});
