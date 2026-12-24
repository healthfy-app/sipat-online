import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import SignupDeskPage from './SignupDeskPage';
import { link, desk, queue, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

describe('for who coordinates a unit', () => {
  const unit = (id: string, name: string) => ({ id, name, isActive: true, peopleCount: 3 });
  const openMine = async (tab = '', units = [unit('vila', 'Vila Velha')]) => {
    localStorage.clear();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units, sectors: [] });
    // the numbers of the company, the HR list and the login page are not theirs, and the server does not send them
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [], people: 0, maxPeople: null, rosterTotal: 0, rosterClaimed: 0, door: null });
    const user = userEvent.setup();
    render(<MemoryRouter initialEntries={[`/admin/autocadastro${tab}`]}><UnitScopeProvider enabled mine scopeKey="acme"><SignupDeskPage company="Acme" logo={null} /></UnitScopeProvider></MemoryRouter>);
    await screen.findByRole('region', { name: 'Resumo do autocadastro' });
    return user;
  };

  it('has who waits for their unit, and nothing of the company', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, listed: false });
    await openMine();
    expect(screen.getByText('Gestão da unidade')).toBeVisible();
    expect(screen.getAllByRole('heading', { level: 2 }).map(column => column.textContent)).toEqual(['Links 0', 'Esperando 2']);
    expect(screen.queryByText('Com acesso ativo')).not.toBeInTheDocument();
    expect(screen.queryByText('Na lista do RH')).not.toBeInTheDocument();
    expect(await screen.findByText('Ana Ferreira')).toBeVisible();
    expect(api.listSignupRoster).not.toHaveBeenCalled();
    await waitFor(() => expect(api.listSignupRequests).toHaveBeenLastCalledWith(expect.objectContaining({ place: 'vila' })));
  });

  it('hands back to the administrator who is not of the unit, after a yes', async () => {
    vi.mocked(api.signupsNotMine).mockResolvedValue({ done: 1, left: [] });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = await openMine();
    const choose = async () => {
      await user.click(await screen.findByRole('button', { name: 'Opções de Ana Ferreira' }));
      await user.click(await screen.findByRole('menuitem', { name: 'Não é da minha unidade' }));
    };
    await choose();
    expect(confirm.mock.calls[0][0]).toContain('quem decide é o administrador da empresa');
    expect(api.signupsNotMine).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await choose();
    await waitFor(() => expect(api.signupsNotMine).toHaveBeenCalledWith(['1']));
    expect(await screen.findByText('1 pessoa passada ao administrador.')).toBeVisible();
  });

  it('makes a link of their unit, that lets nobody in by itself', async () => {
    vi.mocked(api.createSignupLink).mockResolvedValue({ ...link, unitId: 'vila' });
    const user = await openMine('?aba=links');
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Novo link de cadastro' }));
    expect(dialog.queryByText('Quem entra')).not.toBeInTheDocument();
    expect(dialog.queryByText('Quem pode pedir')).not.toBeInTheDocument();
    expect(dialog.getByText(/esperam você ou o administrador liberar/)).toBeVisible();
    expect(await dialog.findByLabelText('Unidade')).toHaveDisplayValue('Vila Velha');
    await user.type(dialog.getByLabelText('Nome do link'), 'Turno da noite');
    await user.click(dialog.getByRole('button', { name: 'Criar link' }));
    await waitFor(() => expect(api.createSignupLink).toHaveBeenCalledWith(expect.objectContaining({ name: 'Turno da noite', unitId: 'vila', instant: false, rosterOnly: false })));
  });

  it('with two units, the link is of one of them, chosen', async () => {
    const user = await openMine('?aba=links', [unit('vila', 'Vila Velha'), unit('serra', 'Serra')]);
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Novo link de cadastro' }));
    const choose = await dialog.findByLabelText('Unidade');
    expect(choose).toHaveDisplayValue('Escolha a unidade');
    expect(choose).toBeRequired();
  });
});
