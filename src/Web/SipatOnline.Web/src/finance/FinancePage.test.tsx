import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import FinancePage from './FinancePage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getFinanceReport: vi.fn(), registerDirectSale: vi.fn(), changeDirectSale: vi.fn(), removeDirectSale: vi.fn(),
}));

const none = { sameValue: 0, sitePrice: 0 };
const months = (over: Partial<api.FinanceMonth>[]) => Array.from({ length: 12 }, (_, index): api.FinanceMonth =>
  ({ month: index + 1, sales: 0, people: 0, received: 0, toReceive: 0, renewal: none, ...over.find(item => item.month === index + 1) }));

/** A year with one company that bought twice (by hand and on the site) and one that bought nothing. */
const report = (): api.FinanceReport => ({
  year: 2026, years: [2027, 2026], today: '2026-12-12',
  totals: { received: 3900, toReceive: 0, overdue: 0, overdueSales: 0, sales: 2, siteSales: 1, companies: 1, people: 150, previousReceived: 0, renewal: none },
  months: months([{ month: 3, sales: 1, people: 150, received: 3000 }, { month: 11, sales: 1, people: 40, received: 900 }]),
  forecast: {
    months: [{ year: 2026, month: 12, toReceive: 0, renewal: none }, { year: 2027, month: 3, toReceive: 0, renewal: { sameValue: 3000, sitePrice: 600 } }],
    renewals: [{ companyId: 'a', company: 'Aurora', day: '2027-03-02', people: 150, amount: { sameValue: 3000, sitePrice: 600 } }],
  },
  companies: [
    { id: 'a', name: 'Aurora', plan: 'Prata', isActive: true, people: 150, received: 3900, toReceive: 0, sitePrice: 600, sales: [
      { id: 's1', origin: 'Direct', day: '2026-03-02', value: 3000, people: 150, received: true, note: 'Fechada por telefone', number: null },
      { id: 's2', origin: 'Site', day: '2026-11-20', value: 900, people: 40, received: true, note: null, number: '2026-000007' },
    ] },
    { id: 'b', name: 'Boreal', plan: 'Ouro', isActive: true, people: 0, received: 0, toReceive: 0, sitePrice: null, sales: [] },
  ],
  prices: [{ top: 150, values: { Bronze: 500, Prata: 600, Ouro: 700, Diamante: 800 } }],
});

afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe("the operation's finance", () => {
  it('shows the year, guesses the renewals in two ways and lets only a sale written by hand be taken away', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.removeDirectSale).mockResolvedValue();
    const user = userEvent.setup();
    render(<FinancePage />);

    expect(await screen.findByRole('heading', { name: 'Financeiro' })).toBeVisible();
    expect(screen.getByRole('row', { name: /Total de 2026/ })).toHaveTextContent('R$ 3.900,00');
    const forecast = screen.getByRole('region', { name: /Projeção/ });
    expect(within(forecast).getByText('R$ 3.000,00', { selector: 'strong' })).toBeVisible();
    await user.click(within(forecast).getByRole('button', { name: 'Tabela do site' }));
    expect(within(forecast).getByText('R$ 600,00', { selector: 'strong' })).toBeVisible();

    await user.click(screen.getByRole('button', { name: /Aurora/ }));
    // the sales open from transparent: in the document first, and to be seen a moment later
    await waitFor(() => expect(screen.getByText(/Pedido 2026-000007/)).toBeVisible());
    expect(screen.getAllByRole('button', { name: /^Alterar a venda/ })).toHaveLength(1);
    await user.click(screen.getByRole('button', { name: /^Excluir a venda de R\$\s3\.000,00/ }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Excluir venda' }));

    expect(api.removeDirectSale).toHaveBeenCalledWith('s1');
    expect(await screen.findByText('Venda excluída.')).toBeVisible();
    expect(api.getFinanceReport).toHaveBeenCalledTimes(2);
  });

  it('writes down a sale made outside the site, with the value for each person beside it', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.registerDirectSale).mockResolvedValue({ id: 'new' });
    const user = userEvent.setup();
    render(<FinancePage />);

    await user.click(await screen.findByRole('button', { name: 'Registrar venda' }));
    const dialog = within(screen.getByRole('dialog'));
    await user.click(dialog.getByRole('button', { name: 'Registrar venda' }));
    expect(dialog.getByText('Escolha a empresa.')).toBeVisible();
    expect(api.registerDirectSale).not.toHaveBeenCalled();

    await user.selectOptions(dialog.getByLabelText('Empresa'), 'Boreal');
    await user.type(dialog.getByLabelText('Valor da venda'), '1.400,00');
    await user.type(dialog.getByLabelText('Pessoas'), '70');
    expect(dialog.getByText('R$ 20,00 por pessoa.')).toBeVisible();
    expect(dialog.getByRole('status')).toHaveTextContent('o Ouro para até 150 pessoas custa R$ 700,00. Esta venda está R$ 700,00 acima da tabela.');
    await user.click(dialog.getByRole('button', { name: 'Registrar venda' }));

    expect(api.registerDirectSale).toHaveBeenCalledWith({ companyId: 'b', value: 1400, people: 70, day: '2026-12-12', received: true, note: null });
    expect(await screen.findByText(/Venda de R\$ 1\.400,00 registrada para a Boreal\./)).toBeVisible();
  });
});
