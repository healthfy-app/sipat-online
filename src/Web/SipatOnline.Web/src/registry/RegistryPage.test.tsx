import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import RegistryPage from './RegistryPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getCompanyRegistry: vi.fn(), addRegistryItems: vi.fn(), updateRegistryItem: vi.fn(), removeRegistryItem: vi.fn(),
  addUnitSectors: vi.fn(), removeUnitSector: vi.fn(), listRegistryPeople: vi.fn(), getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
}));

const registry: api.CompanyRegistry = {
  units: [{ id: 'u-1', name: 'Minas Gerais', isActive: true, peopleCount: 3 }, { id: 'u-2', name: 'São Paulo', isActive: true, peopleCount: 0 }],
  sectors: [{ id: 's-1', name: 'RH', isActive: true, peopleCount: 2 }, { id: 's-2', name: 'TI', isActive: true, peopleCount: 0 }],
  unitSectors: [{ unitId: 'u-1', sectorId: 's-1', peopleCount: 2 }, { unitId: 'u-1', sectorId: 's-2', peopleCount: 0 }],
};

beforeEach(() => { vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry); });
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('who is in each place', () => {
  const ana = { id: 'ana', person: 'Ana Souza', login: 'ana.souza', unit: 'Minas Gerais', sector: 'RH' };
  const asked = expect.objectContaining({ offset: 0, sort: 'name', descending: false });

  it('opens the people of a unit, of a sector of it and of a sector of the company, and goes on to the person', async () => {
    vi.mocked(api.listRegistryPeople).mockResolvedValue({ items: [ana], totalCount: 1 });
    vi.mocked(api.getLearningParticipantReport).mockResolvedValue({ participantId: 'ana', displayName: 'Ana Souza', loginIdentifier: 'ana.souza', tracks: [] });
    vi.mocked(api.getParticipantOutcomes).mockResolvedValue({ games: [], certificates: [] } as never);
    const user = userEvent.setup();
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    const minas = within(await screen.findByRole('listitem', { name: 'Minas Gerais' }));

    await user.click(minas.getByRole('button', { name: '3 pessoas' }));
    const unit = within(await screen.findByRole('dialog', { name: 'Minas Gerais' }));
    expect(await unit.findByText('Ana Souza')).toBeInTheDocument();
    expect(api.listRegistryPeople).toHaveBeenLastCalledWith({ unitId: 'u-1' }, asked);
    // the unit is on the title: what is left to say of each one is the sector
    expect(unit.getAllByRole('columnheader').map(title => title.textContent)).toEqual(['Colaborador', 'Setor']);
    await user.click(unit.getByRole('button', { name: /Ana Souza/ }));
    expect(await screen.findByRole('dialog', { name: 'Ana Souza' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Fechar' }));

    await user.click(minas.getByRole('button', { name: '2 pessoas' }));
    expect(await screen.findByRole('dialog', { name: 'RH · Minas Gerais' })).toBeInTheDocument();
    expect(api.listRegistryPeople).toHaveBeenLastCalledWith({ unitId: 'u-1', sectorId: 's-1' }, asked);
    await user.click(screen.getByRole('button', { name: 'Fechar' }));

    await user.click(within(screen.getByRole('region', { name: 'Nomes dos setores' })).getByRole('button', { name: '2 pessoas' }));
    expect(await screen.findByRole('dialog', { name: 'RH' })).toBeInTheDocument();
    expect(api.listRegistryPeople).toHaveBeenLastCalledWith({ sectorId: 's-1' }, asked);
  });

  it('opens nothing where nobody is, nor from the address of a unit the company does not have', async () => {
    render(<MemoryRouter initialEntries={['/admin/cadastro?detalhe=pessoas_outra']}><RegistryPage /></MemoryRouter>);
    const paulo = within(await screen.findByRole('listitem', { name: 'São Paulo' }));
    expect(paulo.getByText('0 pessoas')).toBeVisible();
    expect(paulo.queryByRole('button', { name: '0 pessoas' })).toBeNull();
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(api.listRegistryPeople).not.toHaveBeenCalled();
  });
});

describe('registry page', () => {
  it('shows each unit with its own sectors inside, and how many people each has', async () => {
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    const minas = within(await screen.findByRole('list', { name: 'Setores de Minas Gerais' }));
    expect(minas.getByText('RH')).toBeVisible();
    expect(minas.getByText('TI')).toBeVisible();
    expect(within(screen.getByRole('list', { name: 'Setores de São Paulo' })).getByText('Sem setores ainda.')).toBeVisible();
    expect(within(screen.getByRole('listitem', { name: 'Minas Gerais' })).getByText('3 pessoas')).toBeVisible();
  });

  it('makes a unit by typing its name and pressing Enter', async () => {
    const user = userEvent.setup();
    vi.mocked(api.addRegistryItems).mockResolvedValue(registry);
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    await user.type(await screen.findByRole('textbox', { name: 'Nova unidade' }), 'Rio de Janeiro{Enter}');
    expect(api.addRegistryItems).toHaveBeenCalledWith('units', ['Rio de Janeiro']);
  });

  it('makes sectors inside a unit, several at once when pasted from a sheet', async () => {
    const user = userEvent.setup();
    vi.mocked(api.addUnitSectors).mockResolvedValue(registry);
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    // the field offers the company's sector names as it is typed in, so it is a combobox
    await user.click(await screen.findByLabelText('Novo setor em São Paulo'));
    await user.paste('RH\nProdução\n\n Manutenção \n');
    await user.keyboard('{Enter}');
    expect(api.addUnitSectors).toHaveBeenCalledWith('u-2', ['RH', 'Produção', 'Manutenção']);
  });

  it('takes a sector out of a unit only when nobody of the unit is in it', async () => {
    const user = userEvent.setup();
    vi.mocked(api.removeUnitSector).mockResolvedValue({ ...registry, unitSectors: [registry.unitSectors![0]] });
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    expect(await screen.findByRole('button', { name: 'Tirar RH de Minas Gerais' })).toBeDisabled();
    await user.click(screen.getByRole('button', { name: 'Tirar TI de Minas Gerais' }));
    expect(api.removeUnitSector).toHaveBeenCalledWith('u-1', 's-2');
    expect(screen.queryByRole('button', { name: 'Tirar TI de Minas Gerais' })).not.toBeInTheDocument();
  });

  it('renaming a unit is inline and saves the new name', async () => {
    const user = userEvent.setup();
    vi.mocked(api.updateRegistryItem).mockResolvedValue({ ...registry.units[0], name: 'Sede' });
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    await user.click(await screen.findByRole('button', { name: 'Editar Minas Gerais' }));
    const input = screen.getByRole('textbox', { name: 'Novo nome' });
    await user.clear(input);
    await user.type(input, 'Sede');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(api.updateRegistryItem).toHaveBeenCalledWith('units', 'u-1', { name: 'Sede' });
    expect(await screen.findByRole('heading', { name: 'Sede' })).toBeVisible();
  });

  it('a sector name is one for the whole company: Excluir asks, calls the API and says what happened', async () => {
    const user = userEvent.setup();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    vi.mocked(api.removeRegistryItem).mockResolvedValue({ deleted: true });
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    const names = await screen.findByRole('region', { name: 'Nomes dos setores' });
    expect(within(names).queryByRole('textbox', { name: 'Cole um nome por linha' })).not.toBeInTheDocument();
    await user.click(within(names).getByRole('button', { name: 'Excluir RH' }));
    expect(api.removeRegistryItem).toHaveBeenCalledWith('sectors', 's-1');
    expect(await screen.findByText('RH foi excluído.')).toBeVisible();
  });

  it('asks for no required fields: a person is never held back for a missing one', async () => {
    render(<MemoryRouter><RegistryPage /></MemoryRouter>);
    await screen.findByRole('heading', { name: 'Cadastro' });
    expect(screen.queryByText('Campos obrigatórios')).not.toBeInTheDocument();
  });
});
