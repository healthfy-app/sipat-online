import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { financeReportWithDebts } from '@/test/financeReport';
import FinancePage from './FinancePage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()), getFinanceReport: vi.fn(), changeDirectSale: vi.fn(), listQuoteRequests: vi.fn(), getPaymentAccount: vi.fn(() => new Promise(() => {})),
}));

const Address = () => <output data-testid="address">{useLocation().search}</output>;
const address = () => screen.getByTestId('address').textContent;
const show = (at = '/') => render(<MemoryRouter initialEntries={[at]}><FinancePage /><Address /></MemoryRouter>);
const panel = (name: string) => screen.findByRole('dialog', { name });
const lines = (of: HTMLElement) => within(of).getAllByRole('row').slice(1).map(row => row.textContent);

beforeEach(() => { vi.mocked(api.getFinanceReport).mockResolvedValue(financeReportWithDebts()); });
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('the numbers of the finance', () => {
  it('goes from what was received to the sales, from a sale to its company, and changes a sale right there', async () => {
    const user = userEvent.setup();
    show();

    await user.click(within(await screen.findByRole('region', { name: 'Números de 2026' })).getByTitle('Ver o que foi recebido'));
    const received = await panel('Recebido');
    expect(received).toHaveAccessibleDescription(/^2026 · 2 vendas · R\$\s3\.900,00$/);
    expect(lines(received)).toEqual([expect.stringMatching(/^Aurora20\/11\/202640Pelo siteR\$\s900,00$/), expect.stringMatching(/^Aurora02\/03\/2026150Por foraR\$\s3\.000,00$/)]);

    await user.click(within(received).getAllByRole('button', { name: 'Aurora' })[0]);
    const aurora = await panel('Aurora');
    expect(address()).toBe('?detalhe=recebido.empresa_a');
    expect(within(aurora).getByRole('link', { name: 'Abrir a página da empresa' })).toHaveAttribute('href', '/platform/companies/a');
    await user.click(within(aurora).getByRole('button', { name: /^Alterar a venda de R\$\s700,00/ }));
    const form = within(await panel('Alterar venda da Aurora'));
    await user.click(form.getByRole('button', { name: 'Salvar alteração' }));
    expect(api.changeDirectSale).toHaveBeenCalledOnce();

    // the sale was written over the panel, which is still where it was
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'Alterar venda da Aurora' })).toBeNull());
    await user.click(within(await panel('Aurora')).getByRole('button', { name: 'Voltar para Recebido' }));
    expect(await panel('Recebido')).toBeVisible();
  });

  it('opens a month from the table and from the chart, with the renewals beside the sales', async () => {
    const user = userEvent.setup();
    show();

    const months = await screen.findByRole('region', { name: 'Tabela mês a mês · 2026' });
    const december = within(months).getByRole('row', { name: /^dezembro/ });
    await user.click(within(december).getAllByRole('button', { name: /^R\$\s700,00$/ })[0]);
    expect(await panel('A receber')).toHaveAccessibleDescription(/^dezembro de 2026 · 1 venda · R\$\s700,00$/);
    await user.keyboard('{Escape}');

    await user.click(await screen.findByRole('button', { name: /^março de 2027 · A receber R\$\s400,00 · Renovação prevista R\$\s3\.000,00$/ }));
    const march = await panel('A entrar');
    expect(march).toHaveAccessibleDescription(/^março de 2027 · 1 venda · 1 renovação · R\$\s3\.400,00$/);
    expect(lines(march)).toEqual([expect.stringMatching(/^Aurora.*02\/03\/2027.*Renovação prevista/), expect.stringMatching(/^Boreal.*10\/03\/2027.*A receber/)]);
    // a month with nothing says so, and opens nothing
    await user.keyboard('{Escape}');
    await user.click(await screen.findByRole('button', { name: 'maio de 2026 · nada neste mês' }));
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('shows what is late even when it is of another year, with the company that owes it', async () => {
    const user = userEvent.setup();
    show();

    await user.click(within(await screen.findByText(/em atraso, em/)).getByRole('button', { name: '1 venda' }));
    const late = await panel('Em atraso');
    expect(lines(late)).toEqual([expect.stringMatching(/^Boreal01\/10\/2025/)]);
    await user.click(within(late).getByRole('button', { name: 'Boreal' }));
    const boreal = await panel('Boreal');
    expect(boreal).toHaveAccessibleDescription('Nenhuma venda em 2026');
    expect(within(boreal).getAllByRole('button', { name: /^Alterar a venda/ })).toHaveLength(2);
  });

  it('puts the companies in the order of the number that was clicked, and keeps the year in the address', async () => {
    const user = userEvent.setup();
    show('/?ano=2026');

    await user.click(await screen.findByRole('button', { name: 'Pessoas nas vendas' }));
    const people = await panel('Pessoas nas vendas');
    expect(within(people).getByRole('columnheader', { name: /Pessoas/ })).toHaveAttribute('aria-sort', 'descending');
    expect(address()).toBe('?ano=2026&detalhe=empresas_pessoas');
    await user.keyboard('{Escape}');

    expect(api.getFinanceReport).toHaveBeenLastCalledWith(2026);
    await user.selectOptions(await screen.findByLabelText('Ano'), '2027');
    await waitFor(() => expect(api.getFinanceReport).toHaveBeenLastCalledWith(2027));
    vi.mocked(api.listQuoteRequests).mockReturnValue(new Promise(() => {}));
    await user.click(screen.getByRole('tab', { name: 'Orçamentos' }));
    expect(address()).toBe('?aba=orcamentos&ano=2027');
  });
});
