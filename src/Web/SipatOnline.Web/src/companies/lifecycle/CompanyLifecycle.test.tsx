import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { entryRow } from '@/test/entryRow';
import { entryPageOf } from '@/test/entryPage';
import CompanyLifecycle from './CompanyLifecycle';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listEntries: vi.fn(), getCompanyRenewals: vi.fn(), changeCompanyAccess: vi.fn(), changeEntry: vi.fn(), changeCompanyStatus: vi.fn(),
}));

const company = (over: Partial<api.PlatformCompanyOverview> = {}): api.PlatformCompanyOverview => ({
  id: 'a1', key: 'aurora', name: 'Aurora', createdAt: '2026-11-01T12:00:00Z', isActive: true, plan: 'Prata', employeeCount: 40, administratorCount: 1,
  totalUserCount: 41, maxPeople: 50, accessUntil: null, renewals: 0, ...over,
});
// today is 10/01/2027 in Brasília
const open = company({ accessUntil: '2027-02-09', renewals: 2 });
const soon = company({ accessUntil: '2027-01-14' });
const closed = company({ accessUntil: '2026-11-30' });

const onChanged = vi.fn();
const show = (shown: api.PlatformCompanyOverview) => render(<CompanyLifecycle company={shown} onChanged={onChanged} />);
const user = () => userEvent.setup({ advanceTimers: () => undefined });
const trail = () => screen.getByRole('list', { name: 'Caminho da empresa' });
const current = () => within(trail()).getAllByRole('listitem').find(point => point.getAttribute('aria-current') === 'step');
const states = () => within(trail()).getAllByRole('listitem').map(point => point.dataset.state);
const daysLeft = () => screen.getByText(/^falta/).parentElement;
const moves = async () => within(await screen.findByRole('group', { name: 'Mudar a etapa' })).getAllByRole('button').map(button => button.textContent);

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] });
  vi.setSystemTime(new Date('2027-01-10T15:00:00Z'));
  vi.mocked(api.listEntries).mockImplementation(async asked => entryPageOf([], asked));
  vi.mocked(api.getCompanyRenewals).mockResolvedValue({
    renewals: [{ at: '2027-01-02T13:00:00Z', origin: 'operation', until: '2027-02-09' }, { at: '2026-12-01T13:00:00Z', origin: 'site', until: '2027-01-01' }],
    changes: [{ at: '2027-01-02T13:00:00Z', before: '2026-12-31', after: '2027-02-09', origin: 'Pedido da Aurora · reabertura' }],
  });
});
afterEach(() => { cleanup(); vi.useRealTimers(); vi.resetAllMocks(); });

describe('the lifecycle of a company, on its page', () => {
  it('an open company: the points before it passed, the next ones ahead, the days left and its renewals', async () => {
    show(open);
    expect(await screen.findByText('Aberta até 09/02/2027')).toBeVisible();
    expect(daysLeft()).toHaveTextContent('faltam 30 dias');
    expect(current()).toHaveTextContent('Aberta, etapa atual');
    expect(states()).toEqual(['passed', 'passed', 'current', 'next', 'next']);
    expect(await moves()).toEqual(['Prorrogar', 'Encerrar hoje', 'Sem prazo', 'Inativar']);
    const renewals = screen.getByRole('region', { name: 'Renovações: 2' });
    const rows = await within(renewals).findAllByRole('listitem');
    expect(rows[0]).toHaveTextContent(/02\/01\/2027.*pela operação.*até 09\/02\/2027/);
    expect(rows[1]).toHaveTextContent(/01\/12\/2026.*pelo site.*até 01\/01\/2027/);
    const changes = screen.getByRole('region', { name: 'Histórico do prazo' });
    expect(within(changes).getByText('31/12/2026 → 09/02/2027')).toBeVisible();
    expect(within(changes).getByText('Pedido da Aurora · reabertura')).toBeVisible();
  });

  it('the latest renewal gave the last day: the term has a bar from it, and the trail its days', async () => {
    show(open);
    expect(await screen.findByText('Dia 9 de 39')).toBeVisible();
    expect(screen.getByText('desde 02/01/2027')).toBeVisible();
    const points = within(trail()).getAllByRole('listitem');
    expect(points[2]).toHaveTextContent('02/01/2027');
    expect(points[3]).toHaveTextContent('02/02/2027');
    expect(points[4]).toHaveTextContent('10/02/2027');
  });

  it('says the last week, the last day and the end in words', async () => {
    show(soon);
    expect(await screen.findByText('Vence em 14/01/2027')).toBeVisible();
    expect(daysLeft()).toHaveTextContent('faltam 4 dias');
    expect(current()).toHaveTextContent('Vence em 7 dias');
    // the latest renewal gave another day: nothing says when this term started, so no bar is drawn
    expect(screen.queryByText(/^Dia \d+ de/)).toBeNull();
    cleanup();
    show(company({ accessUntil: '2027-01-10' }));
    expect(await screen.findByText('Vence em 10/01/2027')).toBeVisible();
    expect(screen.getByText('vence').parentElement).toHaveTextContent('vence hoje');
    cleanup();
    show(closed);
    expect(await screen.findByText('Encerrada em 30/11/2026')).toBeVisible();
    expect(screen.getByText('Só o administrador entra, para ler')).toBeVisible();
    expect(states()).toEqual(['passed', 'passed', 'passed', 'passed', 'current']);
    expect(await moves()).toEqual(['Reabrir', 'Sem prazo', 'Inativar']);
  });

  it('a boleto that waits is let in or blocked; another SIPAT that waits only marks an open company', async () => {
    vi.mocked(api.listEntries).mockImplementation(async asked => entryPageOf([entryRow({ id: 'o1', companyId: 'a1' })], asked));
    show(company({ isActive: false }));
    expect(await screen.findByText('Boleto esperando liberação')).toBeVisible();
    expect(current()).toHaveTextContent('Aguardando liberação');
    expect(await moves()).toEqual(['Liberar', 'Bloquear']);
    cleanup();
    vi.mocked(api.listEntries).mockImplementation(async asked => entryPageOf([entryRow({ id: 'o2', companyId: 'a1', renewal: true }), entryRow({ id: 'o3', companyId: 'z9' })], asked));
    show(open);
    expect(await screen.findByText('renovação aguardando')).toBeVisible();
    expect(current()).toHaveTextContent('Aberta');
  });

  it('with no term or turned off, the trail is dimmed and says why', async () => {
    show(company());
    expect(await screen.findByText('Sem prazo · nunca fecha')).toBeVisible();
    expect(current()).toBeUndefined();
    expect(await moves()).toEqual(['Dar um prazo', 'Inativar']);
    cleanup();
    show(company({ isActive: false, accessUntil: '2027-03-01' }));
    expect(await screen.findByText('Inativa · ninguém entra')).toBeVisible();
    expect(await moves()).toEqual(['Reativar']);
  });

  it('a demonstration is never closed: no "Encerrar hoje"', async () => {
    show({ ...open, isDemo: true });
    expect(await moves()).toEqual(['Prorrogar', 'Sem prazo', 'Inativar']);
    cleanup();
    show({ ...closed, isDemo: true });
    expect(await moves()).toEqual(['Reabrir', 'Sem prazo', 'Inativar']);
  });

  it('Encerrar hoje asks the reason and sends yesterday; what the server refuses is shown and nothing moves', async () => {
    vi.mocked(api.changeCompanyAccess).mockRejectedValueOnce(new Error('A empresa mudou enquanto você olhava.'));
    const person = user();
    show(open);
    await person.click(await screen.findByRole('button', { name: 'Encerrar hoje' }));
    const asked = within(screen.getByRole('dialog', { name: 'Encerrar a Aurora hoje?' }));
    await person.type(asked.getByLabelText('Motivo'), 'Pedido da Aurora');
    await person.click(asked.getByRole('button', { name: 'Encerrar hoje' }));
    expect(await asked.findByRole('alert')).toHaveTextContent('A empresa mudou enquanto você olhava.');
    expect(api.changeCompanyAccess).toHaveBeenCalledWith('a1', '2027-01-09', 'Pedido da Aurora');
    expect(onChanged).not.toHaveBeenCalled();

    vi.mocked(api.changeCompanyAccess).mockResolvedValueOnce({ accessUntil: '2027-01-09' });
    await person.click(asked.getByRole('button', { name: 'Encerrar hoje' }));
    expect(await screen.findByText(/^Aurora foi encerrada/)).toBeVisible();
    expect(onChanged).toHaveBeenCalledTimes(1);
    await waitFor(() => expect(api.getCompanyRenewals).toHaveBeenCalledTimes(2));
  });

  it('Prorrogar adds 30 days to a last day still ahead', async () => {
    const person = user();
    show(soon);
    await person.click(await screen.findByRole('button', { name: 'Prorrogar' }));
    expect(within(screen.getByRole('dialog', { name: 'Prazo de uso da Aurora' })).getByLabelText('Aberta até')).toHaveValue('2027-02-13');
  });
});
