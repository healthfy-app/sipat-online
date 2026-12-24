import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { people, renderPage, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  it('edits name, registration and password of a collaborator, sending only what changed', async () => {
    const user = userEvent.setup();
    vi.mocked(api.renameUser).mockResolvedValue(people[1]);
    vi.mocked(api.changeEmployeeLogin).mockResolvedValue({ loginIdentifier: 'jose.santos' });
    vi.mocked(api.resetEmployeePassword).mockResolvedValue(undefined);
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Editar José Maria Santos' }));
    const dialog = await screen.findByRole('dialog', { name: 'Editar colaborador' });
    expect(within(dialog).getByRole('button', { name: 'Salvar alterações' })).toBeDisabled();
    await user.clear(within(dialog).getByLabelText('Nome'));
    await user.type(within(dialog).getByLabelText('Nome'), 'José Santos');
    await user.clear(within(dialog).getByLabelText('Login'));
    await user.type(within(dialog).getByLabelText('Login'), 'jose.santos');
    await user.type(within(dialog).getByLabelText('Nova senha (opcional)'), 'SenhaNova123');
    await user.click(within(dialog).getByRole('button', { name: 'Salvar alterações' }));

    expect(api.renameUser).toHaveBeenCalledWith('p-2', 'José Santos');
    expect(api.changeEmployeeLogin).toHaveBeenCalledWith('p-2', 'jose.santos');
    expect(api.resetEmployeePassword).toHaveBeenCalledWith('p-2', 'SenhaNova123');
    expect(api.changeUserStatus).not.toHaveBeenCalled();
    expect(await screen.findByRole('status')).toHaveTextContent('Dados de José Santos atualizados (nome, login, senha).');
  });

  it('says what was already saved when a later change fails', async () => {
    const user = userEvent.setup();
    vi.mocked(api.renameUser).mockResolvedValue(people[0]);
    vi.mocked(api.changeEmployeeLogin).mockRejectedValue(new Error('Já existe uma conta com esse login nesta empresa.'));
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Editar Maria José Oliveira' }));
    const dialog = await screen.findByRole('dialog', { name: 'Editar colaborador' });
    await user.type(within(dialog).getByLabelText('Nome'), ' Silva');
    await user.clear(within(dialog).getByLabelText('Login'));
    await user.type(within(dialog).getByLabelText('Login'), 'jose.maria');
    await user.click(within(dialog).getByRole('button', { name: 'Salvar alterações' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Já existe uma conta com esse login nesta empresa. Já foi salvo: nome.');
  });

  it('deactivates the chosen collaborators after asking', async () => {
    const user = userEvent.setup();
    vi.mocked(api.changeUserStatus).mockResolvedValue(people[0]);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    renderPage();

    await user.click(await screen.findByRole('checkbox', { name: 'Selecionar Maria José Oliveira' }));
    await user.click(screen.getByRole('button', { name: 'Inativar' }));
    expect(confirm).toHaveBeenCalled();
    await waitFor(() => expect(api.changeUserStatus).toHaveBeenCalledWith('p-1', false));
    expect(await screen.findByRole('status')).toHaveTextContent('1 colaborador inativado.');
    confirm.mockRestore();
  });
});
