import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { desk, person, queue, open, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

describe('who is waiting to be let in', () => {
  it('lets in with one button everyone with nothing against them, and nobody else', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, total: 3, clean: 2 });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Liberar as 2 sem alerta' }));
    expect(confirm.mock.calls[0][0]).toContain('2 pessoas');
    await waitFor(() => expect(api.approveSignups).toHaveBeenCalledWith(['1', '3']));
    expect(await screen.findByText('2 pessoas liberadas.')).toBeVisible();
  });

  it('offers to let everybody in only when there is an HR list to check them against', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ items: [person('1', 'Ana Ferreira'), person('2', 'Carlos Nunes')], total: 2, clean: 0, listed: false });
    const user = open();
    await screen.findByText('Ana Ferreira');
    expect(screen.queryByRole('button', { name: /Liberar todas/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Adicionar a lista do RH' }));
    expect(await screen.findByRole('dialog', { name: 'Adicionar à lista do RH' })).toBeVisible();
  });

  it('asks again before letting in someone with an alert, saying which', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    expect(await screen.findByText('Não está na lista do RH')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Liberar Carlos Nunes' }));
    expect(confirm.mock.calls[0][0]).toContain('Não está na lista do RH');
    expect(api.approveSignups).not.toHaveBeenCalled();

    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Liberar Carlos Nunes' }));
    await waitFor(() => expect(api.approveSignups).toHaveBeenCalledWith(['2'], false));
  });

  it('refuses only after a yes, because the data goes at once', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Recusar Ana Ferreira' }));
    expect(confirm.mock.calls[0][0]).toContain('apagados na hora');
    expect(api.refuseSignups).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Recusar Ana Ferreira' }));
    await waitFor(() => expect(api.refuseSignups).toHaveBeenCalledWith(['1']));
  });

  it('shows the badge, and seals it when the person is let in from there', async () => {
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Ver o crachá de Ana Ferreira' }));
    const dialog = await screen.findByRole('dialog', { name: 'Ana Ferreira' });
    expect(within(dialog).getByRole('img', { name: /Aguardando liberação/ })).toBeVisible();
    await user.click(within(dialog).getByRole('button', { name: 'Liberar' }));
    expect(await within(dialog).findByRole('img', { name: /Liberado/ })).toBeVisible();
    expect(within(dialog).getByText('Ana já pode entrar.')).toBeVisible();
  });

  it('tells what the server did not take, person by person', async () => {
    vi.mocked(api.approveSignups).mockResolvedValue({ done: 0, left: [{ id: '1', name: 'Ana Ferreira', reason: 'Essa matrícula já tem cadastro.' }] });
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Liberar Ana Ferreira' }));
    expect(await screen.findByText('Ana Ferreira: Essa matrícula já tem cadastro.')).toBeVisible();
  });
});

describe('the page follows who signs up', () => {
  it('shows who has just signed up by itself, and at once when it comes back to the eyes', async () => {
    open();
    await screen.findByText('Ana Ferreira');
    await waitFor(() => expect(api.getSignupWaiting).toHaveBeenCalled());
    expect(screen.queryByText('Bia Ramos')).not.toBeInTheDocument();

    vi.mocked(api.getSignupWaiting).mockResolvedValue({ waiting: 3, latest: '2026-11-30T12:05:00Z' });
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, waiting: 3 });
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, items: [...queue.items, person('3', 'Bia Ramos')], total: 3 });
    window.dispatchEvent(new Event('focus'));
    expect(await screen.findByText('Bia Ramos')).toBeVisible();
    expect(await screen.findByRole('heading', { name: 'Esperando 3' })).toBeVisible();
  });

  it('does not read everything again while nothing changes', async () => {
    open();
    await screen.findByText('Ana Ferreira');
    await waitFor(() => expect(api.getSignupWaiting).toHaveBeenCalled());
    const before = vi.mocked(api.listSignupRequests).mock.calls.length;
    for (let index = 0; index < 3; index++) window.dispatchEvent(new Event('focus'));
    await waitFor(() => expect(vi.mocked(api.getSignupWaiting).mock.calls.length).toBeGreaterThan(3));
    expect(vi.mocked(api.listSignupRequests).mock.calls.length).toBe(before);
  });
});
