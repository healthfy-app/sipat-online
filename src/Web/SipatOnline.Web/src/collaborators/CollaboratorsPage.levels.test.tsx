import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { whole } from '@/test/whole';
import { item, registry, profile, renderPage, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  describe('with the levels of each one', () => {
    const levels: api.ParticipantAccount[] = [
      { id: 'p-1', loginIdentifier: 'rita', displayName: 'Rita Administradora', isActive: true, level: 'Administrator', power: 'Record' },
      { id: 'p-2', loginIdentifier: 'caio', displayName: 'Caio Coordenador', isActive: true, level: 'Coordinator', power: 'Account' },
      { id: 'p-3', loginIdentifier: 'ana', displayName: 'Ana Lima', isActive: true, level: 'Collaborator', power: 'Account' },
    ];
    const team: api.CompanyTeam = {
      administrators: [], units: [{ id: 'u-1', name: 'Matriz', isActive: true, people: 3, coordinators: [{ id: 'p-2', name: 'Caio Coordenador', login: 'caio', picture: null, unitId: 'u-1', unitName: 'Matriz', isActive: true }] }],
      history: [], appoints: false,
    };
    beforeEach(() => {
      vi.mocked(api.listAllParticipants).mockResolvedValue(levels);
      vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
      vi.mocked(api.getCompanyTeam).mockResolvedValue(team);
    });
    const open = async (props?: { canAppoint?: boolean; canDelegate?: boolean; me?: string }) => {
      renderPage(props);
      return within(await screen.findByRole('table', { name: 'Colaboradores da empresa' }));
    };
    const row = (table: ReturnType<typeof within>, name: string) => within(table.getByText(name).closest('tr')!);

    it('tells who takes care of something by a badge, finds them, and offers only what would be accepted', async () => {
      const user = userEvent.setup();
      const table = await open({ canDelegate: true });
      expect(row(table, 'Rita Administradora').getByText('Administrador')).toBeVisible();
      expect(row(table, 'Caio Coordenador').getByText('Coordenador')).toBeVisible();
      // an administrator's record can be corrected; the account is the operation's
      expect(row(table, 'Rita Administradora').getByRole('button', { name: /^Editar/ })).toBeVisible();
      expect(row(table, 'Rita Administradora').queryByRole('button', { name: /^Excluir|^Ações/ })).not.toBeInTheDocument();
      expect(row(table, 'Caio Coordenador').getByRole('button', { name: /^Excluir/ })).toBeVisible();

      await user.selectOptions(screen.getByLabelText('Papel'), 'Coordinator');
      expect(table.queryByText('Ana Lima')).not.toBeInTheDocument();
      expect(table.getByText('Caio Coordenador')).toBeVisible();
      await user.selectOptions(screen.getByLabelText('Papel'), 'all');

      // of the three chosen, only the two whose account is of who is looking can lose the access
      await user.click(screen.getByRole('checkbox', { name: 'Selecionar todos os listados' }));
      expect(screen.getByRole('button', { name: 'Excluir 2' })).toBeVisible();
      expect(screen.queryByRole('button', { name: 'Tornar administrador' })).not.toBeInTheDocument();
    });

    it.each([['another administrator', 'p-9', true], ['themselves', 'p-1', false]])('an administrator only reads the e-mail of %s: %s', async (_whose, me, onlyRead) => {
      const user = userEvent.setup();
      const table = await open({ me });
      await user.click(row(table, 'Rita Administradora').getByRole('button', { name: /^Editar/ }));
      const dialog = within(await screen.findByRole('dialog', { name: 'Editar administrador' }));
      const email = dialog.getByLabelText<HTMLInputElement>('E-mail');
      expect(email.readOnly).toBe(onlyRead);
      expect(dialog.queryAllByText('Só a SIPAT Online ou a própria pessoa muda o e-mail de um administrador.')).toHaveLength(onlyRead ? 1 : 0);
    });

    it('shows no button to someone who only sees', async () => {
      vi.mocked(api.listAllParticipants).mockResolvedValue(levels.map(person => ({ ...person, power: 'See' as const })));
      const table = await open();
      expect(table.queryByRole('button', { name: /^Editar|^Excluir|^Ações/ })).not.toBeInTheDocument();
      expect(table.getAllByRole('button', { name: /^Ver andamento/ })).toHaveLength(3);
    });

    it('delegates a unit from the row of the person, which comes marked when it is theirs', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-3', 'u-1', null)]);
      vi.mocked(api.setCoordination).mockResolvedValue({ userId: 'p-3', units: [{ id: 'u-1', name: 'Matriz' }] });
      const table = await open({ canDelegate: true });
      await user.click(row(table, 'Ana Lima').getByRole('button', { name: 'Ações de Ana Lima' }));
      expect(screen.queryByRole('menuitem', { name: 'Tornar administrador' })).not.toBeInTheDocument();
      await user.click(await screen.findByRole('menuitem', { name: 'Delegar coordenação' }));
      const dialog = within(await screen.findByRole('dialog', { name: 'Delegar coordenação' }));
      expect(await dialog.findByText(whole('Ana Lima · trabalha em Matriz'))).toBeVisible();
      expect(dialog.getByRole('checkbox', { name: /Matriz/ })).toBeChecked();
      expect(dialog.getByText('a unidade da pessoa · já coordena: Caio Coordenador')).toBeVisible();
      await user.click(dialog.getByRole('button', { name: 'Delegar coordenação' }));
      expect(api.setCoordination).toHaveBeenCalledWith('p-3', ['u-1']);
      expect(await screen.findByText(/^Ana Lima agora coordena Matriz\./)).toBeVisible();
    });

    it('asks about the coordination of who changed unit, and keeping it changes nothing', async () => {
      const user = userEvent.setup();
      vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry(), units: [item('u-1', 'Matriz'), item('u-2', 'Filial')] });
      vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-2', 'u-1', null)]);
      vi.mocked(api.changePlacement).mockResolvedValue({
        changed: 1, added: 0, removed: 0, receivedTrainings: [],
        coordinators: [{ id: 'p-2', name: 'Caio Coordenador', unitId: 'u-2', unitName: 'Filial', coordinates: [{ id: 'u-1', name: 'Matriz' }] }],
      });
      await open({ canDelegate: true });
      await user.click(screen.getByRole('checkbox', { name: 'Selecionar Caio Coordenador' }));
      await user.click(screen.getByRole('button', { name: 'Unidade e setor' }));
      await user.click(within(await screen.findByRole('dialog', { name: 'Unidade e setor' })).getByRole('radio', { name: /Filial/ }));
      await user.click(within(screen.getByRole('dialog', { name: 'Unidade e setor' })).getByRole('button', { name: 'Salvar' }));
      const asked = within(await screen.findByRole('dialog', { name: 'E a coordenação?' }));
      expect(asked.getByRole('radio', { name: 'Manter em Matriz' })).toBeChecked();
      await user.click(asked.getByRole('radio', { name: 'Passar a coordenação para Filial' }));
      await user.click(asked.getByRole('button', { name: 'Concluir' }));
      expect(api.setCoordination).toHaveBeenCalledWith('p-2', ['u-2']);
      expect(await screen.findByText(/passou a coordenar Filial\./)).toBeVisible();
    });
  });
});
