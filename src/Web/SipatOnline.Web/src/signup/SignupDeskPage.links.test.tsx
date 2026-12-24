import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { link, desk, clipboard, open, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

describe('the links', () => {
  it('hands out the address with the key after the "#"', async () => {
    const user = open('?aba=links');
    expect(await screen.findByText('7K2M9-QXD4T-RB8WH')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Copiar link' }));
    expect(clipboard).toHaveBeenCalledWith(`${window.location.origin}/cadastro#7K2M9-QXD4T-RB8WH`);
    await user.click(screen.getByRole('button', { name: 'QR e cartaz' }));
    const dialog = await screen.findByRole('dialog', { name: 'Fábrica, turno da manhã' });
    expect(within(dialog).getByRole('img', { name: 'QR Code do link' }).querySelector('svg')).not.toBeNull();
    expect(within(dialog).getByRole('button', { name: 'Imprimir cartaz' })).toBeVisible();
  });

  it('closes a link, and changes the key of one that leaked only after a yes', async () => {
    vi.mocked(api.changeSignupLink).mockResolvedValue({ ...link, isOpen: false, state: 'closed' });
    vi.mocked(api.changeSignupKey).mockResolvedValue({ ...link, key: 'AAAAA-BBBBB-CCCCC' });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open('?aba=links');
    await user.click(await screen.findByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Trocar a chave' }));
    expect(api.changeSignupKey).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Trocar a chave' }));
    await waitFor(() => expect(api.changeSignupKey).toHaveBeenCalledWith('l-1'));
    await user.click(screen.getByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Encerrar' }));
    await waitFor(() => expect(api.changeSignupLink).toHaveBeenCalledWith('l-1', expect.objectContaining({ isOpen: false, name: link.name })));
  });

  it('warns that someone may be guessing, and goes back to normal only after a yes', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [{ ...link, guarded: true, misses: 150 }] });
    vi.mocked(api.trustSignupLink).mockResolvedValue(link);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    expect(await screen.findByText(/Por segurança, ninguém entra direto/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Ver o link' }));
    expect(await screen.findByText(/150 tentativas/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'São pessoas da empresa' }));
    expect(api.trustSignupLink).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'São pessoas da empresa' }));
    await waitFor(() => expect(api.trustSignupLink).toHaveBeenCalledWith('l-1'));
  });

  it('makes a link with an end and a number of places, and shows it ready to hand out', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [], waiting: 0 });
    vi.mocked(api.createSignupLink).mockResolvedValue({ ...link, name: 'Todos' });
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = await screen.findByRole('dialog', { name: 'Novo link de cadastro' });
    await user.type(within(dialog).getByLabelText('Nome do link'), 'Todos');
    // what the company still has to fill is what the link opens with
    expect(within(dialog).getByLabelText('Vagas')).toHaveValue(560);
    // the closed door is the one it opens with: nobody is in without a person
    expect(within(dialog).getByRole('radio', { name: /Todos esperam você liberar/ })).toBeChecked();
    await user.click(within(dialog).getByRole('radio', { name: /Só quem está na lista do RH/ }));
    expect(within(dialog).getByLabelText('Login (matrícula)')).toBeDisabled();
    await user.click(within(dialog).getByRole('button', { name: 'Criar link' }));
    await waitFor(() => expect(api.createSignupLink).toHaveBeenCalledWith(expect.objectContaining({ name: 'Todos', maxPeople: 560, rosterOnly: true, instant: false, registration: 'required', isOpen: true })));
    expect(await screen.findByRole('dialog', { name: 'Todos' })).toBeVisible();
  });
});
