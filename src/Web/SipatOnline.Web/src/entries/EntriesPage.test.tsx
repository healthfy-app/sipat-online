import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import EntriesPage from './EntriesPage';
import { entryRow as row } from '@/test/entryRow';
import { entryPageOf } from '@/test/entryPage';
import { whole } from '@/test/whole';
import { entriesChanged } from './entryStatus';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listEntries: vi.fn(), changeEntry: vi.fn(), sayEntryPayment: vi.fn(), getPaymentAccount: vi.fn(), joinOrderToCompany: vi.fn(),
}));

const boreal = row({ id: 'e2', company: 'Boreal', key: 'boreal', name: 'Bruno Reis', email: 'bruno@boreal.com.br', entry: 'Allowed', companyId: 'c2', value: 600 });
const cedro = row({ id: 'e3', company: 'Cedro', key: 'cedro', cnpj: '12345678000195', entry: 'Allowed', companyId: 'c3', payment: 'Paid', paidAt: '2026-12-13T12:00:00Z' });
const account: api.PaymentAccount = { canKeep: true, connected: false, test: false, keyEnd: null, connectedAt: null, ways: null, noticeAt: null, answeredAt: null, chargedAt: null, failedAt: null, failure: null, failing: false, standing: null };
let kept: api.EntryRow[] = [];
const have = (...entries: api.EntryRow[]) => {
  kept = entries;
  vi.mocked(api.listEntries).mockImplementation(async asked => entryPageOf(kept, asked));
};
/** The server makes the change: the line it answers is also the one the list has from then on. */
const made = (line: api.EntryRow) => async () => {
  kept = kept.map(item => (item.id === line.id ? line : item));
  return line;
};
const show = (address = '/') => render(<MemoryRouter initialEntries={[address]}><EntriesPage /></MemoryRouter>);
const choose = async (user: ReturnType<typeof userEvent.setup>, status: RegExp, to: RegExp) => {
  await user.click(screen.getByRole('button', { name: status }));
  await user.click(await screen.findByRole('menuitemradio', { name: to }));
};

beforeEach(() => { vi.mocked(api.getPaymentAccount).mockResolvedValue(account); });
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('an order of a CNPJ that already is a company', () => {
  const known = { id: 'k1', name: 'Aurora' };

  it('Juntar asks before joining, naming both companies, and calls the route', async () => {
    have(row({ knownCompany: known }));
    vi.mocked(api.joinOrderToCompany).mockImplementation(made(row({ renewal: true, companyId: 'k1', knownCompany: null })));
    const user = userEvent.setup();
    show();

    expect(await screen.findByText(whole('CNPJ de cliente: Aurora'))).toBeVisible();
    await user.click(screen.getByRole('button', { name: /^Juntar à empresa Aurora/ }));
    expect(api.joinOrderToCompany).not.toHaveBeenCalled();
    const asked = within(screen.getByRole('dialog', { name: 'Juntar à empresa Aurora?' }));
    expect(asked.getByText(whole(/A empresa Boa Safra, criada por este pedido, será inativada/))).toBeVisible();
    await user.click(asked.getByRole('button', { name: 'Juntar à empresa Aurora' }));

    expect(api.joinOrderToCompany).toHaveBeenCalledWith('e1', 'k1');
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('agora é outra SIPAT da Aurora'));
    expect(screen.getByText(whole('Renovação · Boa Safra'))).toBeVisible();
    expect(screen.queryByRole('button', { name: /Juntar à empresa/ })).not.toBeInTheDocument();
  });

  it('marks a renewal and offers no join for it', async () => {
    have(row({ renewal: true, companyId: 'k1', knownCompany: known }));
    show();
    expect(await screen.findByText(whole('Renovação · Boa Safra'))).toBeVisible();
    expect(screen.queryByRole('button', { name: /Juntar à empresa/ })).not.toBeInTheDocument();
  });

  it('keeps the dialog open with what the server refused', async () => {
    have(row({ knownCompany: known }));
    vi.mocked(api.joinOrderToCompany).mockRejectedValue(new Error('Este pedido já é uma renovação.'));
    const user = userEvent.setup();
    show();
    await user.click(await screen.findByRole('button', { name: /^Juntar à empresa Aurora/ }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Juntar à empresa Aurora' }));
    expect(await within(screen.getByRole('dialog')).findByRole('alert')).toBeVisible();
  });
});

describe('the companies that came in before paying', () => {
  it('lets one in with one click, keeps it among the pending ones and tells the menu', async () => {
    have(row(), boreal, cedro);
    vi.mocked(api.changeEntry).mockImplementation(made(row({ entry: 'Allowed', entryAt: '2026-12-14T12:00:00Z' })));
    const heard = vi.fn();
    window.addEventListener(entriesChanged, heard);
    const user = userEvent.setup();
    show();

    const waiting = await screen.findByRole('region', { name: 'Esperando a sua decisão' });
    expect(within(waiting).getAllByRole('listitem')).toHaveLength(1);
    await user.click(within(waiting).getByRole('button', { name: 'Liberar a Boa Safra' }));

    expect(api.changeEntry).toHaveBeenCalledWith('e1', 'Allowed');
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('A Boa Safra foi liberada. O endereço abre em até 10 minutos, e Ana Lima recebe o aviso por e-mail. O pagamento continua pendente.'));
    const owing = screen.getByRole('region', { name: 'Já liberadas, falta o pagamento' });
    expect(within(owing).getByText('Boa Safra')).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Esperando a sua decisão' })).not.toBeInTheDocument();
    // the button went away with the card: the keyboard goes on from the status that changed
    expect(screen.getByRole('button', { name: /^Entrada da Boa Safra: Liberada/ })).toHaveFocus();
    expect(heard).toHaveBeenCalledOnce();
    window.removeEventListener(entriesChanged, heard);
  });

  it('moves the entry and the payment one apart from the other, and asks before what is hard to take back', async () => {
    have(boreal);
    vi.mocked(api.changeEntry).mockImplementation(made({ ...boreal, entry: 'Blocked', payment: 'Paid' }));
    vi.mocked(api.sayEntryPayment).mockImplementation(made({ ...boreal, payment: 'Paid', paidAt: '2026-12-14T12:00:00Z', paidByHand: true }));
    const user = userEvent.setup();
    show();

    await screen.findByText('Boreal');
    await choose(user, /^Pagamento da Boreal: Pendente/, /^Pago/);
    expect(api.sayEntryPayment).not.toHaveBeenCalled();
    const asked = within(screen.getByRole('dialog', { name: 'Marcar a Boreal como paga?' }));
    expect(asked.getByText(/O boleto não é cancelado no Asaas/)).toBeVisible();
    await user.click(asked.getByRole('button', { name: 'Marcar como pago' }));
    expect(api.sayEntryPayment).toHaveBeenCalledWith('e2', 'Paid');
    expect(api.changeEntry).not.toHaveBeenCalled();
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('A Boreal foi marcada como paga. Agora está na aba Em dia.'));
    expect(screen.getByRole('tabpanel', { name: /Pendentes/ })).toHaveFocus();

    await user.click(screen.getByRole('tab', { name: /Em dia/ }));
    expect(await screen.findByRole('button', { name: /^Entrada da Boreal: Liberada/ })).toBeVisible();
    await choose(user, /^Entrada da Boreal: Liberada/, /^Bloqueada/);
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Bloquear a entrada' }));
    expect(api.changeEntry).toHaveBeenCalledWith('e2', 'Blocked');
  });

  it('keeps the question open with what was refused, and reads again how things are', async () => {
    have(row());
    vi.mocked(api.changeEntry).mockRejectedValue(new Error('Este pedido acabou de mudar.'));
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: 'Bloquear a Boa Safra' }));
    const dialog = within(screen.getByRole('dialog'));
    await user.click(dialog.getByRole('button', { name: 'Bloquear a entrada' }));
    expect(await dialog.findByRole('alert')).toHaveTextContent('Este pedido acabou de mudar.');
    expect(api.listEntries).toHaveBeenCalledTimes(2);
    await user.click(dialog.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('keeps the question of one company open while the change of another ends', async () => {
    have(row(), boreal);
    let end: (line: api.EntryRow) => void = () => undefined;
    vi.mocked(api.changeEntry).mockReturnValueOnce(new Promise(resolve => { end = resolve; }));
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: 'Liberar a Boa Safra' }));
    await choose(user, /^Entrada da Boreal: Liberada/, /^Bloqueada/);
    end(row({ entry: 'Allowed' }));
    await screen.findByText(/^A Boa Safra foi liberada\./);
    expect(screen.getByRole('dialog', { name: 'Bloquear a entrada da Boreal?' })).toBeVisible();
  });

  it('says why a status cannot be chosen, to the keyboard too, and does not choose it', async () => {
    have(boreal);
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: /^Pagamento da Boreal: Pendente/ }));
    const refused = await screen.findByRole('menuitemradio', { name: /^Devolvido\s*Só depois de pago/ });
    expect(refused).toHaveAttribute('aria-disabled', 'true');
    await user.keyboard('{End}');
    expect(refused).toHaveFocus();
    await user.keyboard('{Enter}');
    expect(refused).toBeVisible();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(api.sayEntryPayment).not.toHaveBeenCalled();
  });

  it('shows what was refused until it is closed', async () => {
    have(row());
    vi.mocked(api.changeEntry).mockRejectedValue(new Error('Este pedido acabou de mudar.'));
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: 'Liberar a Boa Safra' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Este pedido acabou de mudar.');
    await user.click(screen.getByRole('button', { name: 'Fechar o aviso' }));
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('offers the line of a boleto only while it can be paid', async () => {
    have({ ...boreal, companyId: null, boleto: { ...boreal.boleto!, over: true } }, row());
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: 'Opções da Boa Safra' }));
    expect(await screen.findByRole('menuitem', { name: 'Copiar a linha do boleto' })).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Opções da Boreal' })).not.toBeInTheDocument();
  });

  it('finds a company by its CNPJ in any tab, and opens on the tab of the address', async () => {
    have(row(), boreal, cedro, ...['a', 'b', 'c'].map(id => row({ id, company: `Empresa ${id}` })));
    const user = userEvent.setup();
    show('/?aba=em-dia');

    expect(await screen.findByText('Cedro')).toBeVisible();
    await user.type(screen.getByRole('searchbox'), '12.345.678/0001-95');
    await waitFor(() => expect(screen.getByRole('tab', { name: /Pendentes/ })).toHaveTextContent('0'));
    expect(screen.getByRole('tab', { name: /Em dia/ })).toHaveTextContent('1');
    expect(screen.getByRole('tab', { name: /Pendentes/ })).toHaveTextContent('0');
    await user.clear(screen.getByRole('searchbox'));
    await user.type(screen.getByRole('searchbox'), 'bruno');
    expect(await screen.findByText('Nenhuma empresa aqui com essa busca')).toBeVisible();
    expect(screen.getByRole('tab', { name: /Pendentes/ })).toHaveTextContent('1');
  });

  it('lists alone what a number of the top counts, and all of them again', async () => {
    const delta = row({ id: 'e4', company: 'Delta', key: 'delta', entry: 'Allowed', companyId: 'c4', overdue: true, value: 250 });
    have(row(), boreal, cedro, delta);
    const user = userEvent.setup();
    show();

    const numbers = within(await screen.findByRole('region', { name: 'Resumo das pendentes' }));
    await user.click(numbers.getByRole('button', { name: /^Em atraso/ }));
    const late = within(await screen.findByRole('region', { name: 'Em atraso' }));
    expect(late.getAllByRole('listitem')).toHaveLength(1);
    expect(late.getByText('Delta')).toBeVisible();
    expect(numbers.getByRole('button', { name: /^Em atraso/ })).toHaveAttribute('aria-pressed', 'true');
    await user.click(late.getByRole('button', { name: 'Ver todas as pendentes' }));
    expect(await screen.findByRole('region', { name: 'Esperando a sua decisão' })).toBeVisible();

    await user.click(numbers.getByRole('button', { name: /^Em dia/ }));
    expect(await screen.findByText('Cedro')).toBeVisible();
    expect(screen.getByRole('tab', { name: /Em dia/ })).toHaveAttribute('aria-selected', 'true');
  });

  it('opens the conversation with who bought, and links only to a portal that is open', async () => {
    have(row(), boreal);
    show();

    const card = within((await screen.findByText('Boa Safra')).closest('li')!);
    const chat = new URL(card.getByRole('link', { name: 'WhatsApp' }).getAttribute('href')!);
    expect(chat.origin + chat.pathname).toBe('https://chat.test/5511988887777');
    expect(chat.searchParams.get('text')).toBe('Olá, Ana! Aqui é da SIPAT Online. É sobre o pedido 20261214-7F3A9C01, da Boa Safra.');
    expect(card.queryByRole('link', { name: /^boa-safra\./ })).not.toBeInTheDocument();
    expect(within(screen.getByText('Boreal').closest('li')!).getByRole('link', { name: /^boreal\./ })).toBeVisible();
  });

  it('says, with nobody there, whether the boleto is still to be turned on', async () => {
    have();
    const { unmount } = show();
    expect(await screen.findByRole('link', { name: 'Ligar em Recebimento' })).toHaveAttribute('href', '/platform/financeiro?aba=recebimento');
    unmount();

    vi.mocked(api.getPaymentAccount).mockResolvedValue({ ...account, connected: true, ways: { pix: true, boleto: true, card: true, dueInDays: 5 } });
    show();
    expect(await screen.findByText('Nenhuma empresa pendente')).toBeVisible();
    await waitFor(() => expect(screen.queryByText('O boleto ainda está desligado')).not.toBeInTheDocument());
  });

  it('tells what went wrong and reads again when asked', async () => {
    vi.mocked(api.listEntries).mockRejectedValueOnce(new Error('O servidor não respondeu.'));
    const user = userEvent.setup();
    show();
    expect(await screen.findByRole('alert')).toHaveTextContent('O servidor não respondeu.');
    have(row());
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(await screen.findByText('Boa Safra')).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('brings the list by itself when the server is back', async () => {
    vi.mocked(api.listEntries).mockRejectedValueOnce(new Error('O servidor não respondeu.'));
    show();
    expect(await screen.findByRole('alert')).toHaveTextContent('O servidor não respondeu.');
    have(row());
    document.dispatchEvent(new Event('visibilitychange'));
    expect(await screen.findByText('Boa Safra')).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('reads a page at a time, and goes back one when the last line of a page leaves the list', async () => {
    const many = Array.from({ length: 26 }, (_, index) => row({ id: `m${index}`, company: `Empresa ${index}`, companyId: `c${index}`, entry: 'Allowed' }));
    have(...many);
    localStorage.setItem('sipat.list-page-size', '25');
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: 'Próxima página' }));
    await waitFor(() => expect(api.listEntries).toHaveBeenLastCalledWith({ offset: 25, limit: 25, group: 'Pending', search: '' }));
    const last = await screen.findByRole('list', { name: 'Já liberadas, falta o pagamento' });
    await waitFor(() => expect(within(last).getAllByRole('listitem')).toHaveLength(1));

    kept = kept.slice(0, 25);
    document.dispatchEvent(new Event('visibilitychange'));
    await waitFor(() => expect(api.listEntries).toHaveBeenLastCalledWith({ offset: 0, limit: 25, group: 'Pending', search: '' }));
    await waitFor(() => expect(within(screen.getByRole('list', { name: 'Já liberadas, falta o pagamento' })).getAllByRole('listitem')).toHaveLength(25));
    localStorage.clear();
  });
});
