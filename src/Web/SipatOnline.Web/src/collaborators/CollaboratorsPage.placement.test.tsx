import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import CollaboratorsPage from './CollaboratorsPage';
import { people, item, registry, profile, renderPage, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  it('asks the unit of who is added: leaving it for later is a choice, never the silence', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.importParticipants).mockResolvedValue({ created: 1, updated: 0, unchanged: 0, rejected: [], credentials: [{ row: 1, name: 'Bia Souza', login: 'bia' }] });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Adicionar colaboradores' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Adicionar colaboradores' }));
    const unit = await dialog.findByLabelText('Unidade');
    expect(unit).toHaveDisplayValue('Escolha a unidade');
    expect(unit).toBeRequired();
    await user.type(dialog.getByLabelText('Nome'), 'Bia Souza');
    await user.type(dialog.getByLabelText('Senha inicial'), 'Senha12345');
    await user.selectOptions(unit, 'Definir depois');
    expect(dialog.getByText(/não aparece para nenhum coordenador/)).toBeVisible();
    await user.click(dialog.getByRole('button', { name: 'Adicionar colaborador' }));
    expect(api.importParticipants).toHaveBeenCalledWith(false, [{ row: 1, name: 'Bia Souza', password: 'Senha12345' }], { createOnly: true });
  });

  it('holds the sheet that leaves people without a unit until someone says where they go', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.importParticipants).mockResolvedValue({ created: 2, updated: 0, unchanged: 0, rejected: [], credentials: [], unplaced: 2 });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Adicionar colaboradores' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Adicionar colaboradores' }));
    await user.click(dialog.getByRole('button', { name: 'Importar planilha' }));
    await user.upload(dialog.getByLabelText('Planilha'), new File(['Login;Senha;Nome completo\nbia;Bia@2026x;Bia\nana;Ana@2026x;Ana\n'], 'carga.csv', { type: 'text/csv' }));
    const where = await dialog.findByLabelText('2 pessoas sem unidade:');
    expect(dialog.getByRole('button', { name: 'Confirmar carga' })).toBeDisabled();
    await user.selectOptions(where, 'Colocar em Matriz');
    // the numbers are read again with it, and what is saved is what was shown
    await waitFor(() => expect(api.importParticipants).toHaveBeenLastCalledWith(true, expect.anything(), { defaultUnitId: 'u-1' }));
    await user.click(await dialog.findByRole('button', { name: 'Confirmar carga' }));
    await waitFor(() => expect(api.importParticipants).toHaveBeenLastCalledWith(false, expect.anything(), { defaultUnitId: 'u-1' }));
  });

  it('filters by sector and shows the unit and sector columns', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-1', 'u-1', 's-1'), profile('p-2', null, 's-2')]);
    renderPage();
    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(within(table).getByRole('columnheader', { name: 'Unidade' })).toBeVisible();
    expect(within(table).getByRole('columnheader', { name: 'Setor' })).toBeVisible();
    expect(within(table).getAllByRole('row')).toHaveLength(4);

    await user.selectOptions(screen.getByLabelText('Filtrar por setor'), 's-1');
    expect(within(table).getAllByRole('row')).toHaveLength(2);
    expect(within(table).getByText('Maria José Oliveira')).toBeVisible();
    expect(within(table).getByText('Matriz')).toBeVisible();

    await user.selectOptions(screen.getByLabelText('Filtrar por setor'), 'none');
    expect(within(table).getByText('Ana Lima')).toBeVisible();
    expect(within(table).queryByText('Maria José Oliveira')).not.toBeInTheDocument();
  });

  it('with a unit chosen at the top, lists only its people and drops its own unit filter', async () => {
    localStorage.setItem('sipat:unit:acme', 'u-1');
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry(), units: [item('u-1', 'Matriz'), item('u-2', 'Filial')] });
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-1', 'u-1', null), profile('p-2', 'u-2', null)]);
    render(<MemoryRouter><UnitScopeProvider enabled scopeKey="acme"><CollaboratorsPage /></UnitScopeProvider></MemoryRouter>);

    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    await waitFor(() => expect(within(table).queryByText('José Maria Santos')).not.toBeInTheDocument());
    expect(within(table).getByText('Maria José Oliveira')).toBeVisible();
    expect(screen.queryByLabelText('Filtrar por unidade')).not.toBeInTheDocument();
    // and the server is asked for that unit only
    await waitFor(() => expect(api.listAllParticipants).toHaveBeenLastCalledWith('u-1'));
    expect(api.listLearningParticipation).toHaveBeenLastCalledWith('u-1');
    expect(api.listParticipantProfiles).toHaveBeenLastCalledWith('u-1');
    expect(screen.getByLabelText('Filtrar por setor')).toBeVisible();
    localStorage.clear();
  });

  it('says who has no unit, shows only them when asked, and puts them in one', async () => {
    localStorage.clear();
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry(), people: 2, unplaced: 1 });
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-1', 'u-1', null), profile('p-2', null, null)]);
    vi.mocked(api.changePlacement).mockResolvedValue({ changed: 1, added: 0, removed: 0, receivedTrainings: ['SIPAT Matriz'] });
    render(<MemoryRouter><UnitScopeProvider enabled scopeKey="acme"><CollaboratorsPage /></UnitScopeProvider></MemoryRouter>);

    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(await screen.findByText('1 pessoa sem unidade.')).toBeVisible();
    expect(await within(table).findByText('Sem unidade')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Ver quem é' }));
    await waitFor(() => expect(api.listAllParticipants).toHaveBeenLastCalledWith(api.NO_UNIT));
    expect(within(table).queryByText('Maria José Oliveira')).not.toBeInTheDocument();

    vi.mocked(api.listAllParticipants).mockResolvedValue([people[1]]);
    await user.click(screen.getByRole('button', { name: 'Colocar em uma unidade' }));
    const dialog = await screen.findByRole('dialog', { name: 'Unidade e setor' });
    await user.click(within(dialog).getByRole('radio', { name: /Matriz/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changePlacement).toHaveBeenCalledWith(['p-2'], 'unit', 'u-1'));
    expect(await screen.findByText('1 colaborador passou para Matriz e recebeu SIPAT Matriz.')).toBeVisible();
    localStorage.clear();
  });

  it('moves two selected people to a sector from the one "Unidade e setor" button', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.changePlacement).mockResolvedValue({ changed: 2, added: 0, removed: 0, receivedTrainings: [] });
    renderPage();

    await user.click(await screen.findByRole('checkbox', { name: 'Selecionar Maria José Oliveira' }));
    await user.click(screen.getByRole('checkbox', { name: 'Selecionar José Maria Santos' }));
    expect(screen.queryByRole('button', { name: 'Mudar setor' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Unidade e setor' }));
    const dialog = await screen.findByRole('dialog', { name: 'Unidade e setor' });
    await user.click(within(dialog).getByRole('tab', { name: 'Setores' }));
    expect(within(dialog).queryByRole('radio', { name: /Antigo/ })).not.toBeInTheDocument();
    await user.click(within(dialog).getByRole('radio', { name: /Produção/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(api.changePlacement).toHaveBeenCalledWith(['p-1', 'p-2'], 'sector', 's-1'));
    expect(await screen.findByRole('status')).toHaveTextContent('2 colaboradores passaram para Produção.');
  });

  it('says which trainings the people received for moving to a unit', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.changePlacement).mockResolvedValue({ changed: 1, added: 5, removed: 0, receivedTrainings: ['SIPAT Matriz'] });
    renderPage();
    await user.click(await screen.findByRole('checkbox', { name: 'Selecionar Maria José Oliveira' }));
    await user.click(screen.getByRole('button', { name: 'Unidade e setor' }));
    const dialog = await screen.findByRole('dialog', { name: 'Unidade e setor' });
    await user.click(within(dialog).getByRole('radio', { name: /Matriz/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changePlacement).toHaveBeenCalledWith(['p-1'], 'unit', 'u-1'));
    expect(await screen.findByRole('status')).toHaveTextContent('1 colaborador passou para Matriz e recebeu SIPAT Matriz.');
  });

  it('takes the sector away from the selected people', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry());
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-1', null, 's-1')]);
    vi.mocked(api.changePlacement).mockResolvedValue({ changed: 1, added: 0, removed: 0, receivedTrainings: [] });
    renderPage();
    await user.click(await screen.findByRole('checkbox', { name: 'Selecionar Maria José Oliveira' }));
    await user.click(screen.getByRole('button', { name: 'Unidade e setor' }));
    const dialog = await screen.findByRole('dialog', { name: 'Unidade e setor' });
    await user.click(within(dialog).getByRole('tab', { name: 'Setores' }));
    await user.click(within(dialog).getByRole('radio', { name: 'Sem setor' }));
    await user.click(within(dialog).getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changePlacement).toHaveBeenCalledWith(['p-1'], 'sector', null));
    expect(await screen.findByRole('status')).toHaveTextContent('1 colaborador ficou sem setor.');
  });

  it('edits unit and sector by choosing: the sectors offered are only the ones of the unit chosen', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({
      ...registry(), units: [item('u-1', 'Matriz'), item('u-2', 'Filial')],
      unitSectors: [{ unitId: 'u-1', sectorId: 's-1', peopleCount: 0 }, { unitId: 'u-2', sectorId: 's-2', peopleCount: 0 }],
    });
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-3', null, null)]);
    vi.mocked(api.saveParticipantProfile).mockResolvedValue(profile('p-3', 'u-1', 's-1'));
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Editar Ana Lima' }));
    const dialog = await screen.findByRole('dialog', { name: 'Editar colaborador' });
    // nothing to type, so nothing to get wrong: with no unit, there is no sector to choose yet
    expect(within(dialog).getByLabelText('Setor')).toBeDisabled();
    await user.type(within(dialog).getByLabelText('Matrícula'), '123');
    await user.selectOptions(within(dialog).getByLabelText('Unidade'), 'Matriz');
    const sector = within(dialog).getByLabelText('Setor');
    expect(within(sector).getByRole('option', { name: 'Produção' })).toBeInTheDocument();
    expect(within(sector).queryByRole('option', { name: 'Manutenção' })).not.toBeInTheDocument();
    expect(within(sector).queryByRole('option', { name: 'Antigo' })).not.toBeInTheDocument();
    await user.selectOptions(sector, 'Produção');
    await user.click(within(dialog).getByRole('button', { name: 'Salvar alterações' }));

    await waitFor(() => expect(api.saveParticipantProfile).toHaveBeenCalledTimes(1));
    expect(api.saveParticipantProfile).toHaveBeenCalledWith('p-3', { registrationNumber: '123', email: null, phone: null, unitId: 'u-1', sectorId: 's-1' });
    expect(await screen.findByRole('status')).toHaveTextContent('Dados de Ana Lima atualizados (cadastro).');
  });

  it('changing the unit of a collaborator drops a sector the new unit does not have', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({
      ...registry(), units: [item('u-1', 'Matriz'), item('u-2', 'Filial')],
      unitSectors: [{ unitId: 'u-1', sectorId: 's-1', peopleCount: 1 }, { unitId: 'u-2', sectorId: 's-2', peopleCount: 0 }],
    });
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([profile('p-3', 'u-1', 's-1')]);
    vi.mocked(api.saveParticipantProfile).mockResolvedValue(profile('p-3', 'u-2', null));
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Editar Ana Lima' }));
    const dialog = await screen.findByRole('dialog', { name: 'Editar colaborador' });
    expect(within(dialog).getByLabelText('Unidade')).toHaveDisplayValue('Matriz');
    expect(within(dialog).getByLabelText('Setor')).toHaveDisplayValue('Produção');
    await user.selectOptions(within(dialog).getByLabelText('Unidade'), 'Filial');
    expect(within(dialog).getByLabelText('Setor')).toHaveDisplayValue('Sem setor');
    await user.click(within(dialog).getByRole('button', { name: 'Salvar alterações' }));
    await waitFor(() => expect(api.saveParticipantProfile).toHaveBeenCalledWith('p-3', { registrationNumber: null, email: null, phone: null, unitId: 'u-2', sectorId: null }));
  });
});
