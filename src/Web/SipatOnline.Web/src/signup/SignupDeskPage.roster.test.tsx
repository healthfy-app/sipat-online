import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { open, prepareSignupDeskTests } from '@/test/signupDeskScene';

vi.mock('@/api', async importOriginal => (await import('@/test/signupDeskApiDouble')).signupDeskApi(importOriginal));

prepareSignupDeskTests();

describe('the HR list', () => {
  const registry = { units: [{ id: 'u-1', name: 'Matriz', isActive: true, peopleCount: 0 }], sectors: [{ id: 's-1', name: 'Produção', isActive: true, peopleCount: 0 }], unitSectors: [{ unitId: 'u-1', sectorId: 's-1', peopleCount: 0 }] };
  const result = (part: Partial<api.SignupRosterResult>): api.SignupRosterResult => ({ added: 0, updated: 0, unchanged: 0, alreadyIn: 0, refused: [], ...part });
  async function add() {
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry);
    const user = open('?aba=lista');
    await user.click(await screen.findByRole('button', { name: 'Adicionar a lista do RH' }));
    return { user, dialog: within(await screen.findByRole('dialog', { name: 'Adicionar à lista do RH' })) };
  }

  it('takes each person in their own fields, whatever the number of words of the name', async () => {
    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 1 }));
    const { user, dialog } = await add();
    await user.type(dialog.getByLabelText('Login (matrícula) da pessoa 1'), '12345');
    await user.type(dialog.getByLabelText('Nome completo da pessoa 1'), 'Maria das Graças de Souza');
    await user.selectOptions(await dialog.findByLabelText('Unidade da pessoa 1'), 'Matriz');
    await user.selectOptions(dialog.getByLabelText('Setor da pessoa 1'), 'Produção');
    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    const rows = [{ row: 1, name: 'Maria das Graças de Souza', registration: '12345', unit: 'Matriz', sector: 'Produção' }];
    await waitFor(() => expect(api.addSignupRoster).toHaveBeenLastCalledWith(rows, false));
    expect(vi.mocked(api.addSignupRoster).mock.calls[0]).toEqual([rows, true]);
    expect(await screen.findByText('Lista gravada: 1 nova.')).toBeVisible();
  });

  it('fills the fields with what is pasted from Excel, and saves nothing while a line is wrong', async () => {
    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 1, refused: [{ row: 2, message: 'Falta o nome completo.' }] }));
    const { user, dialog } = await add();
    await dialog.findByLabelText('Unidade da pessoa 1');
    await user.click(dialog.getByLabelText('Nome completo da pessoa 1'));
    await user.paste('Nome\tMatrícula\tUnidade\nMaria das Graças de Souza\t12345\tMATRIZ\nJoão\t12346\t');
    expect(dialog.getByLabelText('Nome completo da pessoa 1')).toHaveValue('Maria das Graças de Souza');
    expect(dialog.getByLabelText('Login (matrícula) da pessoa 1')).toHaveValue('12345');
    expect(dialog.getByLabelText('Unidade da pessoa 1')).toHaveValue('Matriz');
    expect(dialog.getByLabelText('Nome completo da pessoa 2')).toHaveValue('João');
    // and there is always a line for the next person
    expect(dialog.getByLabelText('Nome completo da pessoa 3')).toHaveValue('');

    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    expect(await dialog.findByText('Falta o nome completo.')).toBeVisible();
    expect(dialog.getByText(/Nada foi gravado ainda/)).toBeVisible();
    expect(vi.mocked(api.addSignupRoster).mock.calls.every(([, dryRun]) => dryRun)).toBe(true);

    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 2 }));
    await user.type(dialog.getByLabelText('Nome completo da pessoa 2'), ' Lima');
    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    await waitFor(() => expect(api.addSignupRoster).toHaveBeenLastCalledWith([expect.objectContaining({ name: 'Maria das Graças de Souza' }), expect.objectContaining({ row: 2, name: 'João Lima' })], false));
  });

  it('leaves a plain paste to the field, and shows a whole sheet before saving it', async () => {
    vi.mocked(api.addSignupRoster).mockImplementation(async rows => result({ added: rows.length }));
    const { user, dialog } = await add();
    await user.click(dialog.getByLabelText('Nome completo da pessoa 1'));
    await user.paste('José da Silva');
    expect(dialog.getByLabelText('Nome completo da pessoa 1')).toHaveValue('José da Silva');

    await user.paste(Array.from({ length: 60 }, (_, index) => `${1000 + index}\tPessoa Número ${index % 2 === 0 ? 'Par' : 'Ímpar'}`).join('\n'));
    await user.click(await dialog.findByRole('button', { name: 'Gravar na lista' }));
    await waitFor(() => expect(vi.mocked(api.addSignupRoster).mock.lastCall?.[0]).toHaveLength(60));
    expect(vi.mocked(api.addSignupRoster).mock.lastCall?.[1]).toBe(false);
    expect(await screen.findByText('Lista gravada: 60 novas.')).toBeVisible();
  });
});
