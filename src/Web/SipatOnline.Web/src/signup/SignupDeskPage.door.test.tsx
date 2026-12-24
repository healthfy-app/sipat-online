import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { door, desk, person, queue, open, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

describe('the door of the login page', () => {
  const card = async () => within(await screen.findByRole('region', { name: 'Cadastro pela tela de login' }));

  it('is seen by the company as it is, and only the operation changes it', async () => {
    open('?aba=links');
    expect((await card()).getByText('Ligado')).toBeVisible();
    expect((await card()).getByText(/Quem muda isso é a SIPAT Online/)).toBeVisible();
    expect((await card()).queryAllByRole('button')).toHaveLength(0);
  });

  it('is there without anyone making it, and is turned off and on', async () => {
    vi.mocked(api.changeSignupDoor).mockResolvedValue({ ...door, isOpen: false });
    const user = open('?aba=links', true);
    expect((await card()).queryByText(/Quem muda isso é a SIPAT Online/)).not.toBeInTheDocument();
    expect((await card()).getByText('Ligado')).toBeVisible();
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, door: { ...door, isOpen: false } });
    await user.click((await card()).getByRole('button', { name: 'Desligar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenCalledWith({ isOpen: false, rosterOnly: false, askPlace: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', direct: false }));
    expect(await (await card()).findByText('Desligado')).toBeVisible();
    await user.click((await card()).getByRole('button', { name: 'Ligar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenLastCalledWith(expect.objectContaining({ isOpen: true })));
  });

  it('says what it asks, and can show nothing of the company', async () => {
    vi.mocked(api.changeSignupDoor).mockResolvedValue(door);
    const user = open('?aba=links', true);
    await user.click((await card()).getByRole('button', { name: 'O que pedir' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Cadastro pela tela de login' }));
    await user.selectOptions(dialog.getByLabelText('Celular'), 'Obrigatório');
    await user.selectOptions(dialog.getByLabelText('Login (matrícula)'), 'Não pedir');
    await user.click(dialog.getByRole('radio', { name: /Só quem está na lista do RH/ }));
    expect(dialog.getByLabelText('Login (matrícula)')).toBeDisabled();
    await user.click(dialog.getByLabelText(/Perguntar a unidade e o setor/));
    await user.click(dialog.getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenCalledWith({ isOpen: true, rosterOnly: true, askPlace: false, registration: 'required', email: 'none', phone: 'required', picture: 'optional', direct: false }));
  });

  it('takes the "entra direto" off when only the HR list may ask', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, door: { ...door, direct: true } });
    vi.mocked(api.changeSignupDoor).mockResolvedValue(door);
    const user = open('?aba=links', true);
    await user.click((await card()).getByRole('button', { name: 'O que pedir' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Cadastro pela tela de login' }));
    await user.click(dialog.getByRole('radio', { name: /Só quem está na lista do RH/ }));
    await user.click(dialog.getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenCalledWith(expect.objectContaining({ rosterOnly: true, direct: false })));
  });

  it('empties a line full of strangers only after a yes, page after page, and only its own', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, waiting: 3, door: { ...door, waiting: 3, full: true } });
    const pages = [[person('1', 'Robô Um'), person('2', 'Robô Dois')], [person('3', 'Robô Três')], []];
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open('?aba=links');
    expect((await card()).getByText(/A fila da tela de login está cheia/)).toBeVisible();
    await user.click((await card()).getByRole('button', { name: 'Recusar todos da tela de login' }));
    expect(confirm.mock.calls[0][0]).toContain('3 pessoas que esperam');
    expect(api.refuseSignups).not.toHaveBeenCalled();

    confirm.mockReturnValue(true);
    vi.mocked(api.listSignupRequests).mockImplementation(async () => { const items = pages.shift() ?? []; return { items, total: items.length, clean: 0, listed: false }; });
    await user.click((await card()).getByRole('button', { name: 'Recusar todos da tela de login' }));
    await waitFor(() => expect(api.refuseSignups).toHaveBeenCalledTimes(2));
    expect(vi.mocked(api.refuseSignups).mock.calls.map(([ids]) => ids)).toEqual([['1', '2'], ['3']]);
    expect(api.listSignupRequests).toHaveBeenCalledWith({ linkId: 'd-1' });
  });

  it('tells who asked there, and whose login already has an owner', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, items: [{ ...person('9', 'Carlos Estranho', ['taken']), atLogin: true, link: 'Tela de login' }], total: 1 });
    const user = open();
    expect(await screen.findByText('Já existe um acesso com esse login')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Ver o crachá de Carlos Estranho' }));
    expect(await within(await screen.findByRole('dialog', { name: 'Carlos Estranho' })).findAllByText(/pela tela de login\./)).not.toHaveLength(0);
  });
});
