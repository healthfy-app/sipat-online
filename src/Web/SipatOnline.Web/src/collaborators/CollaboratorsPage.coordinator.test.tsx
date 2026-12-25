import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import CollaboratorsPage from './CollaboratorsPage';
import { people, item, registry, profile, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  describe('for who coordinates a unit', () => {
    const open = async (units = [item('u-1', 'Matriz')]) => {
      localStorage.clear();
      vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry(), units });
      vi.mocked(api.listParticipantProfiles).mockResolvedValue(people.map(person => profile(person.id, 'u-1', null)));
      render(<MemoryRouter><UnitScopeProvider enabled mine scopeKey="acme"><CollaboratorsPage /></UnitScopeProvider></MemoryRouter>);
      await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    };
    const add = async () => {
      const user = userEvent.setup();
      await user.click(screen.getByRole('button', { name: 'Adicionar colaboradores' }));
      return { user, dialog: within(await screen.findByRole('dialog', { name: 'Adicionar colaboradores' })) };
    };

    it('speaks of the unit, and has nobody to delegate to nor roles to filter by', async () => {
      vi.mocked(api.listAllParticipants).mockResolvedValue([{ ...people[0], level: 'Coordinator', power: 'See' }, { ...people[1], level: 'Collaborator', power: 'Account' }]);
      await open();
      expect(screen.getByText('Gestão da unidade')).toBeVisible();
      expect(screen.queryByLabelText('Papel')).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: /^Ações de/ })).not.toBeInTheDocument();
    });

    it('adds in the one unit they have, without choosing it', async () => {
      vi.mocked(api.importParticipants).mockResolvedValue({ created: 1, updated: 0, unchanged: 0, rejected: [], credentials: [{ row: 1, name: 'Bia Souza', login: 'bia' }] });
      await open();
      const { user, dialog } = await add();
      await waitFor(() => expect(dialog.getByLabelText('Unidade')).toHaveDisplayValue('Matriz'));
      expect(dialog.getByLabelText('Unidade')).toBeDisabled();
      expect(dialog.queryByRole('option', { name: 'Definir depois' })).not.toBeInTheDocument();
      await user.type(dialog.getByLabelText('Nome'), 'Bia Souza');
      await user.type(dialog.getByLabelText('Senha inicial'), 'Senha12345');
      await user.click(dialog.getByRole('button', { name: 'Adicionar colaborador' }));
      expect(api.importParticipants).toHaveBeenCalledWith(false, [{ row: 1, name: 'Bia Souza', password: 'Senha12345', unit: 'Matriz' }], { createOnly: true });
    });

    it('with two units, says in which one the sheet puts who it does not say', async () => {
      vi.mocked(api.importParticipants).mockResolvedValue({ created: 1, updated: 0, unchanged: 0, rejected: [], credentials: [] });
      await open([item('u-1', 'Matriz'), item('u-2', 'Filial')]);
      const { user, dialog } = await add();
      await user.click(dialog.getByRole('button', { name: 'Importar planilha' }));
      expect(dialog.getByLabelText('Planilha')).toBeDisabled();
      await user.selectOptions(await dialog.findByLabelText('Quem não tem unidade na planilha entra em'), 'Filial');
      await user.upload(dialog.getByLabelText('Planilha'), new File(['Login;Senha;Nome completo\nbia;Bia@2026x;Bia Souza\n'], 'carga.csv', { type: 'text/csv' }));
      await waitFor(() => expect(api.importParticipants).toHaveBeenCalledWith(true, expect.anything(), expect.objectContaining({ defaultUnitId: 'u-2' })));
    });
  });
});
