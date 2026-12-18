import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { entryRow } from '@/entries/entryRow';
import LifecyclePage from './LifecyclePage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getPlatformDashboard: vi.fn(), listEntries: vi.fn(), getCompanyRenewals: vi.fn(), changeCompanyAccess: vi.fn(), changeEntry: vi.fn(), changeCompanyStatus: vi.fn(),
}));

const company = (id: string, name: string, over: Partial<api.PlatformCompanyOverview> = {}): api.PlatformCompanyOverview => ({
  id, key: name.toLowerCase(), name, createdAt: '2026-11-01T12:00:00Z', isActive: true, plan: 'Prata', employeeCount: 40, administratorCount: 1, totalUserCount: 41,
  maxPeople: 50, accessUntil: null, renewals: 0, ...over,
});
// today is 10/01/2027 in Brasília
const aurora = company('a1', 'Aurora', { accessUntil: '2027-02-20', renewals: 2 });
const boreal = company('b1', 'Boreal', { accessUntil: '2027-01-12' });
const cedro = company('c1', 'Cedro', { accessUntil: '2027-01-05' });
const duna = company('d1', 'Duna');
const ebano = company('e1', 'Ébano', { isActive: false, accessUntil: '2027-03-01' });
const faia = company('f1', 'Faia', { isActive: false });
const waiting = entryRow({ id: 'o1', company: 'Faia', companyId: 'f1' });

const show = (address = '/platform/ciclo-de-vida') => render(<MemoryRouter initialEntries={[address]}><LifecyclePage /></MemoryRouter>);
const box = (name: string) => screen.getByRole('region', { name });

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] });
  vi.setSystemTime(new Date('2027-01-10T15:00:00Z'));
  vi.mocked(api.getPlatformDashboard).mockResolvedValue([aurora, boreal, cedro, duna, ebano, faia]);
  vi.mocked(api.listEntries).mockResolvedValue({ chatAddress: '', entries: [waiting, entryRow({ id: 'o2', companyId: 'a1', renewal: true })] });
  vi.mocked(api.getCompanyRenewals).mockResolvedValue({
    renewals: [
      { at: '2027-01-02T13:00:00Z', origin: 'operation', until: '2027-02-20' },
      { at: '2026-12-01T13:00:00Z', origin: 'site', until: '2027-01-21' },
    ],
    changes: [{ at: '2027-01-02T13:00:00Z', detail: '2027-01-01→2027-02-20 · Pedido da Aurora · reabertura' }],
  });
});
afterEach(() => { cleanup(); vi.useRealTimers(); vi.resetAllMocks(); });

const user = () => userEvent.setup({ advanceTimers: () => undefined });

describe('the lifecycle of the companies', () => {
  it('counts the companies of each stage, and a renewal waiting does not take an open company out of it', async () => {
    show();
    expect(await screen.findByRole('region', { name: 'Aberta: 1' })).toBeVisible();
    for (const name of ['Aguardando liberação: 1', 'Vence em 7 dias: 1', 'Encerrada: 1', 'Sem prazo: 1', 'Inativas: 1']) expect(box(name)).toBeVisible();
    expect(within(box('Aguardando liberação: 1')).getByRole('button', { name: /^Faia: Aguardando liberação/ })).toBeVisible();
    expect(within(box('Aberta: 1')).getByText('↻ 2')).toBeVisible();
    // another SIPAT bought by boleto waits in Pendentes: Aurora stays Aberta, and says it
    expect(within(box('Aberta: 1')).getByRole('button', { name: /^Aurora: Aberta, aberta até 20\/02\/2027, renovação aguardando/ })).toBeVisible();
    expect(within(box('Aberta: 1')).getByText('renovação aguardando')).toBeVisible();
  });

  it('a click on a box opens the tab Empresas with only that stage', async () => {
    const person = user();
    show();
    await person.click(within(await screen.findByRole('region', { name: 'Encerrada: 1' })).getByRole('button', { name: /^Encerrada/ }));

    expect(screen.getByRole('tab', { name: /Empresas/ })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('button', { name: /Encerrada 1/, pressed: true })).toBeVisible();
    const rows = within(screen.getByRole('table', { name: 'Empresas e suas etapas' })).getAllByRole('row');
    expect(rows).toHaveLength(2);
    expect(rows[1]).toHaveTextContent('Cedro');
    expect(rows[1]).toHaveTextContent('05/01/2027');
  });

  it('the summary shows each renewal and the latest changes, and Encerrar hoje needs a reason and sends yesterday', async () => {
    vi.mocked(api.changeCompanyAccess).mockResolvedValue({ accessUntil: '2027-01-09' });
    const person = user();
    show();
    await person.click(await screen.findByRole('button', { name: /^Aurora: Aberta/ }));

    const summary = within(screen.getByRole('dialog', { name: 'Aurora' }));
    expect(await summary.findByText('pela operação · aberta até 20/02/2027')).toBeVisible();
    expect(summary.getByText('pelo site · aberta até 21/01/2027')).toBeVisible();
    expect(summary.getByText('01/01/2027 → 20/02/2027 · Pedido da Aurora · reabertura')).toBeVisible();
    await person.click(summary.getByRole('button', { name: /Encerrada · Encerrar hoje/ }));

    const asked = within(screen.getByRole('dialog', { name: 'Encerrar a Aurora hoje?' }));
    expect(asked.getByText(/ontem, 09\/01\/2027/)).toBeVisible();
    await person.click(asked.getByRole('button', { name: 'Encerrar hoje' }));
    expect(asked.getByRole('alert')).toHaveTextContent('Diga o motivo');
    expect(api.changeCompanyAccess).not.toHaveBeenCalled();
    await person.type(asked.getByLabelText('Motivo'), 'fim do contrato');
    await person.click(asked.getByRole('button', { name: 'Encerrar hoje' }));

    expect(api.changeCompanyAccess).toHaveBeenCalledWith('a1', '2027-01-09', 'fim do contrato');
    expect(await screen.findByText(/^Aurora foi encerrada/)).toBeVisible();
    expect(api.getPlatformDashboard).toHaveBeenCalledTimes(2);
  });

  it('what the server refuses stays in the window, and the company stays where it was', async () => {
    vi.mocked(api.changeCompanyAccess).mockRejectedValue(new Error('A empresa não foi encontrada.'));
    const person = user();
    show();
    await person.click(await screen.findByRole('button', { name: /^Duna: Sem prazo/ }));
    await person.click(within(screen.getByRole('dialog', { name: 'Duna' })).getByRole('button', { name: /Aberta · Dar um prazo/ }));

    const asked = within(screen.getByRole('dialog', { name: 'Prazo de uso da Duna' }));
    expect(asked.getByLabelText('Aberta até')).toHaveValue('2027-02-09');
    await person.click(asked.getByRole('button', { name: 'Salvar prazo' }));

    expect(await asked.findByRole('alert')).toHaveTextContent('A empresa não foi encontrada.');
    // the window covers the page, which is hidden from the reader while it is open
    expect(screen.getByRole('region', { name: 'Sem prazo: 1', hidden: true })).toHaveTextContent('Duna');
    expect(api.getPlatformDashboard).toHaveBeenCalledTimes(1);
  });

  it('Prorrogar adds 30 days to a last day still ahead', async () => {
    const person = user();
    show();
    await person.click(await screen.findByRole('button', { name: /^Boreal: Vence em 7 dias/ }));
    await person.click(within(screen.getByRole('dialog', { name: 'Boreal' })).getByRole('button', { name: /Aberta · Prorrogar/ }));

    expect(within(screen.getByRole('dialog', { name: 'Prazo de uso da Boreal' })).getByLabelText('Aberta até')).toHaveValue('2027-02-11');
  });

  it('a company that waits is let in by the same route as Pendentes, after saying what happens', async () => {
    vi.mocked(api.changeEntry).mockResolvedValue({ ...waiting, entry: 'Allowed' });
    const person = user();
    show();
    await person.click(await screen.findByRole('button', { name: /^Faia: Aguardando/ }));
    const summary = within(screen.getByRole('dialog', { name: 'Faia' }));
    expect(summary.queryByRole('button', { name: /Encerrada/ })).not.toBeInTheDocument();
    await person.click(summary.getByRole('button', { name: /Aberta · Liberar a entrada/ }));

    const asked = within(screen.getByRole('dialog', { name: 'Liberar a entrada da Faia?' }));
    expect(asked.getByText('A empresa fica aberta por 30 dias, contados a partir de hoje.')).toBeVisible();
    await person.click(asked.getByRole('button', { name: 'Liberar a entrada' }));

    expect(api.changeEntry).toHaveBeenCalledWith('o1', 'Allowed');
    await waitFor(() => expect(api.getPlatformDashboard).toHaveBeenCalledTimes(2));
  });
});
