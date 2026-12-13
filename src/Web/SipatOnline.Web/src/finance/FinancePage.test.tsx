import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import FinancePage from './FinancePage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getFinanceReport: vi.fn(), registerDirectSale: vi.fn(), changeDirectSale: vi.fn(), removeDirectSale: vi.fn(),
  listSiteOrders: vi.fn(), getPaymentAccount: vi.fn(), turnCardOn: vi.fn(),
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

const account: api.PaymentAccount = {
  canKeep: true, connected: true, test: false, clientIdEnd: '1234', connectedAt: '2026-12-01T12:00:00Z', card: null,
  noticeAt: null, answeredAt: '2026-12-01T12:00:00Z', chargedAt: null, failedAt: '2026-12-12T12:00:00Z', failure: 'Refused', failing: true,
};
const order: api.SiteOrderRow = {
  id: 'o1', number: '20261120-00000007', createdAt: '2026-11-20T12:00:00Z', status: 'Paid', plan: 'Prata', people: 50, value: 900, company: 'Aurora',
  cnpj: '98765432000198', key: 'aurora', name: 'Ana Lima', email: 'ana@aurora.com.br', phone: '11988887777', method: 'Pix', paidAt: '2026-11-20T12:05:00Z', companyId: null,
};
const show = (address = '/') => render(<MemoryRouter initialEntries={[address]}><FinancePage /></MemoryRouter>);

beforeEach(() => { vi.mocked(api.getPaymentAccount).mockResolvedValue({ ...account, failing: false }); });
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe("the operation's finance", () => {
  it('shows the year, guesses the renewals in two ways and lets only a sale written by hand be taken away', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.removeDirectSale).mockResolvedValue();
    const user = userEvent.setup();
    show();

    expect(await screen.findByRole('heading', { name: 'Gestor financeiro' })).toBeVisible();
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

  it('keeps one history of the sales of the site and of the ones written by hand, and warns when the payments fail', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.listSiteOrders).mockResolvedValue([order, { ...order, id: 'o2', status: 'Pending', paidAt: null, company: 'Cedro', name: 'Beto' }]);
    vi.mocked(api.getPaymentAccount).mockResolvedValue(account);
    const user = userEvent.setup();
    show('/?aba=vendas');

    const table = within(await screen.findByRole('table', { name: 'Vendas de 2026' }));
    // the header, the sale by hand, the two orders of the site, and one that only the report still has
    expect(table.getAllByRole('row')).toHaveLength(5);
    await user.type(screen.getByLabelText('Buscar'), '98.765.432/0001');
    expect(table.getAllByRole('row')).toHaveLength(3);
    await user.clear(screen.getByLabelText('Buscar'));
    expect(screen.getByText(/1 compra paga ainda sem o acesso criado/)).toBeVisible();
    await user.type(screen.getByLabelText('Buscar'), 'beto');
    expect(table.getAllByRole('row')).toHaveLength(2);
    expect(table.getByText('Aguardando o pagamento')).toBeVisible();

    await user.click(within(screen.getByRole('alert')).getByRole('button', { name: 'Ver o recebimento' }));
    expect(await screen.findByText('Com falha')).toBeVisible();
    expect(screen.getByRole('alert')).toHaveTextContent('O PicPay não aceitou as credenciais.');
  });

  it('turns the card on with the operator\'s password, split in up to three unless told otherwise', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.listSiteOrders).mockResolvedValue([]);
    vi.mocked(api.turnCardOn).mockResolvedValue({ ...account, failing: false, card: { merchant: '98765432000198', tokenEnd: 'oken', installments: 3 } });
    const user = userEvent.setup();
    show('/?aba=recebimento');

    await user.click(await screen.findByRole('button', { name: 'Ligar o cartão' }));
    const dialog = within(screen.getByRole('dialog'));
    expect(dialog.getByRole('button', { name: 'Ligar o cartão' })).toBeDisabled();
    await user.type(dialog.getByLabelText('CNPJ da conta no PicPay'), '98.765.432/0001-98');
    await user.type(dialog.getByLabelText('Token do checkout transparente'), 'a-token');
    await user.type(dialog.getByLabelText('Sua senha'), 'the password');
    await user.click(dialog.getByRole('button', { name: 'Ligar o cartão' }));

    expect(api.turnCardOn).toHaveBeenCalledWith({ merchant: '98.765.432/0001-98', token: 'a-token', installments: 3, password: 'the password' });
    expect(await screen.findByText('Em até 3x sem juros')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Desligar' })).toBeVisible();
  });

  it('writes down a sale made outside the site, with the value for each person beside it', async () => {
    vi.mocked(api.getFinanceReport).mockResolvedValue(report());
    vi.mocked(api.registerDirectSale).mockResolvedValue({ id: 'new' });
    const user = userEvent.setup();
    show();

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
