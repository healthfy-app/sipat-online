import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { desk, door, link, open, person, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

const at = '2026-12-08T15:00:00Z';

describe('what is behind the numbers of the signup', () => {
  it('shows only who waits by a link, lets in only them, and everyone again', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ items: [person('1', 'Ana Ferreira'), person('3', 'Bruno Dias')], total: 2, clean: 2, listed: true });
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const user = open();
    await user.click(await within(await screen.findByRole('region', { name: 'Links' })).findByRole('button', { name: '2 esperando' }));
    const queue = screen.getByRole('region', { name: 'Esperando' });
    expect(queue).toHaveFocus();
    expect(within(queue).getByText('Pelo link')).toBeVisible();
    await waitFor(() => expect(api.listSignupRequests).toHaveBeenLastCalledWith(expect.objectContaining({ linkId: 'l-1' })));

    await user.click(within(queue).getByRole('button', { name: 'Liberar todas as 2' }));
    await waitFor(() => expect(api.listCleanSignups).toHaveBeenCalledWith(null, 'l-1'));

    await user.click(within(queue).getByRole('button', { name: 'Mostrar todos' }));
    expect(within(queue).queryByText('Pelo link')).toBeNull();
    await waitFor(() => expect(api.listSignupRequests).toHaveBeenLastCalledWith(expect.objectContaining({ linkId: undefined })));
  });

  it('shows who waits by the login page, and lets the filter go once nobody does', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, door: { ...door, waiting: 1 } });
    const user = open();
    await user.click(await within(await screen.findByRole('region', { name: 'Cadastro pela tela de login' })).findByRole('button', { name: '1 esperando' }));
    expect(screen.getByText('Pela tela de login')).toBeVisible();
    await waitFor(() => expect(api.listSignupRequests).toHaveBeenLastCalledWith(expect.objectContaining({ linkId: 'd-1' })));

    vi.mocked(api.getSignupDesk).mockResolvedValue(desk);
    await user.click(await screen.findByRole('button', { name: 'Liberar Ana Ferreira' }));
    await waitFor(() => expect(screen.queryByText('Pela tela de login')).toBeNull());
  });

  it('shows only the links that are open', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [link, { ...link, id: 'l-2', name: 'Escritório', state: 'closed', isOpen: false }] });
    const user = open();
    const opened = await screen.findByRole('button', { name: /^Links abertos/ });
    expect(screen.getByText('Escritório')).toBeVisible();
    await user.click(opened);
    expect(opened).toHaveAttribute('aria-pressed', 'true');
    expect(screen.queryByText('Escritório')).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Mostrar todos' }));
    expect(screen.getByText('Escritório')).toBeVisible();
  });

  it('shows who of the HR list is in, who is missing, and everyone again', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, rosterTotal: 3, rosterClaimed: 1 });
    vi.mocked(api.listSignupRoster).mockResolvedValue({ items: [{ id: 'r-1', name: 'Dora Reis', registration: '9', unit: null, sector: null, claimedAt: null }], total: 3, claimed: 1 });
    const user = open();
    const entered = await screen.findByRole('button', { name: '1 já entrou' });
    await user.click(entered);
    await waitFor(() => expect(api.listSignupRoster).toHaveBeenLastCalledWith(expect.objectContaining({ missing: false })));
    expect(entered).toHaveAttribute('aria-pressed', 'true');
    await user.click(screen.getByRole('button', { name: '2 faltam' }));
    await waitFor(() => expect(api.listSignupRoster).toHaveBeenLastCalledWith(expect.objectContaining({ missing: true })));
    expect(screen.getByRole('checkbox', { name: 'Só quem ainda não entrou' })).toBeChecked();
    await user.click(screen.getByRole('button', { name: /^Na lista do RH/ }));
    await waitFor(() => expect(api.listSignupRoster).toHaveBeenLastCalledWith(expect.objectContaining({ missing: undefined })));
  });

  it('opens who took the places of a link, and only who is in goes on to the person', async () => {
    vi.mocked(api.listSignupLinkPeople).mockResolvedValue({ totalCount: 3, items: [
      { id: 'q-1', personId: 'ana', person: 'Ana Souza', login: 'ana.souza', waiting: false, signedUpAt: at },
      { id: 'q-2', personId: null, person: 'Beto Lima', login: '77', waiting: true, signedUpAt: at },
      { id: 'q-3', personId: 'saiu', person: null, login: null, waiting: false, signedUpAt: at },
    ] });
    const user = open();
    await user.click(await screen.findByRole('button', { name: '12', description: 'Ver quem são' }));
    const panel = within(await screen.findByRole('dialog', { name: 'Fábrica, turno da manhã' }));
    expect(await panel.findByRole('button', { name: /Ana Souza/ })).toBeInTheDocument();
    expect(api.listSignupLinkPeople).toHaveBeenLastCalledWith('l-1', expect.objectContaining({ sort: 'signedUpAt', descending: true }));
    expect(within(panel.getByRole('row', { name: /Beto Lima/ })).getByText('Esperando')).toBeInTheDocument();
    expect(panel.queryByRole('button', { name: /Beto Lima/ })).toBeNull();
    expect(panel.getByText('Pessoa removida')).toBeInTheDocument();
  });

  it('opens everyone with access', async () => {
    vi.mocked(api.listRegistryPeople).mockResolvedValue({ items: [{ id: 'ana', person: 'Ana Souza', login: 'ana.souza', unit: 'Matriz', sector: null }], totalCount: 40 });
    const user = open();
    await user.click(await screen.findByRole('button', { name: /^Com acesso ativo/ }));
    const panel = within(await screen.findByRole('dialog', { name: 'Com acesso ativo' }));
    expect(await panel.findByText('Matriz')).toBeInTheDocument();
    expect(api.listRegistryPeople).toHaveBeenLastCalledWith({}, expect.objectContaining({ offset: 0, sort: 'name' }));
  });
});
