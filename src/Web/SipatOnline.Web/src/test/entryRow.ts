import type { EntryRow } from '@/api';

/** A company that waits for the operation, its boleto still on time, for the tests. */
export const entryRow = (over: Partial<EntryRow> = {}): EntryRow => ({
  id: 'e1', number: '20261214-7F3A9C01', createdAt: '2026-12-14T11:00:00Z', company: 'Boa Safra', cnpj: '98765432000198', key: 'boa-safra',
  name: 'Ana Lima', email: 'ana@boasafra.com.br', phone: '11988887777', plan: 'Ouro', people: 120, value: 981, method: 'Boleto',
  status: 'Pending', letIn: false, keptOut: true, dueOn: '2026-12-21',
  entry: 'Waiting', entryAt: '2026-12-14T11:05:00Z', companyId: 'c1', renewal: false, knownCompany: null, payment: 'Pending', paidAt: null, paidByHand: false, paidAfterBlocked: false,
  boleto: { text: '38090.10006 00001.122084', dueOn: '2026-12-21', lastDay: '2027-01-20', over: false }, overdue: false, ...over,
});
