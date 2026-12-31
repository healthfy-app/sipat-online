import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { forgetCompanyPeople } from '@/collaborators/companyPeople';
import { whole } from '@/test/whole';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import AdministrationPanel from './AdministrationPanel';
import DelegateDialog, { inWords } from './DelegateDialog';
import FirstCoordinationCard from './FirstCoordinationCard';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getCompanyTeam: vi.fn(), setCoordination: vi.fn(), delegateCoordination: vi.fn(), addRegistryItems: vi.fn(), getCompanyRegistry: vi.fn(),
  listAllParticipants: vi.fn(), listParticipantProfiles: vi.fn(), promoteToAdministrator: vi.fn(), changeEmployeeLogin: vi.fn(), listRegistryPeople: vi.fn(),
}));

const member = (id: string, name: string, unitId: string | null = null, unitName: string | null = null): api.TeamMember =>
  ({ id, name, login: id, picture: null, unitId, unitName, isActive: true });
const maria = member('maria', 'Maria Souza', 'vila', 'Vila Velha');
const joao = member('joao', 'João Lima', 'vila', 'Vila Velha');
const unit = (id: string, name: string, coordinators: api.TeamMember[] = [], isActive = true): api.TeamUnit => ({ id, name, isActive, people: 300, coordinators });
const team = (over: Partial<api.CompanyTeam> = {}): api.CompanyTeam => ({
  administrators: [member('rita', 'Rita Paes', 'vila', 'Vila Velha')],
  units: [unit('vila', 'Vila Velha', [maria, joao]), unit('serra', 'Serra'), unit('velha', 'Filial antiga', [], false)],
  history: [
    { at: '2026-12-01T14:20:00Z', what: 'unit.given', by: 'Rita Paes', whose: 'Maria Souza', unit: 'Vila Velha' },
    { at: '2026-12-01T09:02:00Z', what: 'admin.given', by: 'Equipe SIPAT Online', whose: 'Rita Paes', unit: null },
  ],
  appoints: false, ...over,
});
const registry: api.CompanyRegistry = { units: [{ id: 'vila', name: 'Vila Velha', isActive: true, peopleCount: 2 }, { id: 'serra', name: 'Serra', isActive: true, peopleCount: 1 }], sectors: [], people: 3, unplaced: 0 };

beforeEach(() => {
  localStorage.clear();
  vi.mocked(api.getCompanyTeam).mockResolvedValue(team());
  vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry);
  vi.mocked(api.listAllParticipants).mockResolvedValue([
    { id: 'rita', loginIdentifier: 'rita', displayName: 'Rita Paes', isActive: true, level: 'Administrator' },
    { id: 'ana', loginIdentifier: 'ana', displayName: 'Ana Costa', isActive: true, level: 'Collaborator' },
    { id: 'bia', loginIdentifier: 'bia', displayName: 'Bia Reis', isActive: true, level: 'Collaborator' },
    { id: 'saiu', loginIdentifier: 'saiu', displayName: 'Saiu Da Empresa', isActive: false, level: 'Collaborator' },
  ]);
  vi.mocked(api.listParticipantProfiles).mockResolvedValue([
    { id: 'ana', registrationNumber: null, email: null, phone: null, unitId: 'serra', sectorId: null },
    { id: 'bia', registrationNumber: null, email: null, phone: null, unitId: 'vila', sectorId: null },
  ]);
  vi.mocked(api.setCoordination).mockImplementation(async (userId, units) => ({ userId, units: units.map(id => ({ id, name: id === 'vila' ? 'Vila Velha' : 'Serra' })) }));
});
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('delegating the coordination of a unit', () => {
  const open = async (people?: { id: string; name: string; unitId: string | null }[], extra: { unit?: { id: string; name: string } } = {}) => {
    const onDone = vi.fn();
    render(<DelegateDialog onClose={vi.fn()} onDone={onDone} people={people} {...extra} />);
    await waitFor(() => expect(screen.queryByText('Carregando...')).not.toBeInTheDocument());
    return { onDone, user: userEvent.setup(), dialog: within(screen.getByRole('dialog')) };
  };

  it('starts on the unit of the person, says who already coordinates each one and what it gives', async () => {
    const { dialog, user, onDone } = await open([{ id: 'ana', name: 'Ana Costa', unitId: 'serra' }]);
    expect(dialog.getByRole('checkbox', { name: /Serra/ })).toBeChecked();
    expect(dialog.getByText('a unidade da pessoa · sem coordenador')).toBeVisible();
    expect(dialog.getByText('já coordena: Maria Souza e João Lima')).toBeVisible();
    // a unit put away, with nobody of theirs in it, is not there to be delegated
    expect(dialog.queryByRole('checkbox', { name: /Filial antiga/ })).not.toBeInTheDocument();
    expect(dialog.getByText('montar e publicar treinamentos da unidade')).toBeVisible();
    expect(dialog.getByText('quem está sem unidade')).toBeVisible();
    await user.click(dialog.getByRole('checkbox', { name: /Vila Velha/ }));
    await user.click(dialog.getByRole('button', { name: 'Delegar coordenação' }));
    expect(api.setCoordination).toHaveBeenCalledWith('ana', ['serra', 'vila']);
    expect(onDone).toHaveBeenCalledWith(expect.stringMatching(/^Ana Costa agora coordena Serra e Vila Velha\. .*até 5 minutos\.$/));
  });

  it('changing it says what the person stops seeing, and taking the last unit takes the coordination', async () => {
    const { dialog, user, onDone } = await open([{ id: 'maria', name: 'Maria Souza', unitId: 'vila' }]);
    expect(screen.getByRole('dialog', { name: 'Mudar coordenação' })).toBeVisible();
    expect(dialog.getByRole('button', { name: 'Salvar' })).toBeDisabled();
    await user.click(dialog.getByRole('checkbox', { name: /Vila Velha/ }));
    expect(dialog.getByText(whole('A pessoa deixa de ver Vila Velha agora. O que ela montou continua da unidade.'))).toBeVisible();
    await user.click(dialog.getByRole('button', { name: 'Retirar coordenação' }));
    expect(api.setCoordination).toHaveBeenCalledWith('maria', []);
    expect(onDone).toHaveBeenCalledWith('Maria Souza não coordena mais nenhuma unidade.');
  });

  it('gives each of many their own unit, says who has none, and then who was left out and why', async () => {
    vi.mocked(api.delegateCoordination).mockResolvedValue({ delegated: 1, kept: [{ id: 'bia', name: 'Bia Reis', reason: 'Está sem unidade.' }] });
    const { dialog, user, onDone } = await open([{ id: 'ana', name: 'Ana Costa', unitId: 'serra' }, { id: 'bia', name: 'Bia Reis', unitId: null }]);
    expect(dialog.getByRole('radio', { name: /Cada uma coordena a própria unidade/ })).toBeChecked();
    expect(dialog.getByText(whole('Ficam de fora, sem unidade: Bia Reis.'))).toBeVisible();
    await user.click(dialog.getByRole('button', { name: 'Delegar coordenação' }));
    expect(api.delegateCoordination).toHaveBeenCalledWith({ userIds: ['ana', 'bia'], own: true });
    const kept = within(await screen.findByRole('dialog', { name: 'Nem todos receberam a coordenação' }));
    expect(kept.getByText('Está sem unidade.')).toBeVisible();
    await user.click(kept.getByRole('button', { name: 'Entendi' }));
    expect(onDone).toHaveBeenCalledWith(expect.stringContaining('1 pessoa agora coordena a própria unidade.'));
  });

  it('makes the first unit right there, in a company that has none', async () => {
    vi.mocked(api.getCompanyTeam).mockResolvedValueOnce(team({ units: [] })).mockResolvedValue(team({ units: [unit('vila', 'Vila Velha')] }));
    vi.mocked(api.addRegistryItems).mockResolvedValue(registry);
    const { dialog, user } = await open([{ id: 'ana', name: 'Ana Costa', unitId: null }]);
    expect(dialog.getByRole('button', { name: 'Delegar coordenação' })).toBeDisabled();
    await user.type(dialog.getByLabelText('Crie a primeira unidade'), 'Vila Velha');
    await user.click(dialog.getByRole('button', { name: 'Criar' }));
    expect(api.addRegistryItems).toHaveBeenCalledWith('units', ['Vila Velha']);
    expect(await dialog.findByRole('checkbox', { name: /Vila Velha/ })).toBeChecked();
    expect(dialog.getByRole('button', { name: 'Delegar coordenação' })).toBeEnabled();
  });

  it('asks who, when it opens about a unit: the people of it first, and nobody of the administration', async () => {
    vi.mocked(api.delegateCoordination).mockResolvedValue({ delegated: 1, kept: [] });
    const { dialog, user, onDone } = await open(undefined, { unit: { id: 'serra', name: 'Serra' } });
    const names = within(dialog.getByRole('list', { name: 'Quem coordena Serra' })).getAllByRole('checkbox').map(box => box.closest('label')!.querySelector('strong')!.textContent);
    expect(names).toEqual(['Ana Costa', 'Bia Reis']);
    await user.click(dialog.getByRole('checkbox', { name: /Bia Reis/ }));
    await user.click(dialog.getByRole('button', { name: 'Delegar coordenação' }));
    expect(api.delegateCoordination).toHaveBeenCalledWith({ userIds: ['bia'], unitIds: ['serra'] });
    expect(onDone).toHaveBeenCalledWith(expect.stringContaining('Bia Reis coordena Serra.'));
  });

  it('shows the reason when the server refuses, and stays open', async () => {
    vi.mocked(api.setCoordination).mockRejectedValue(new Error('Só uma conta ativa coordena uma unidade.'));
    const { dialog, user, onDone } = await open([{ id: 'ana', name: 'Ana Costa', unitId: 'serra' }]);
    await user.click(dialog.getByRole('button', { name: 'Delegar coordenação' }));
    expect(await dialog.findByRole('alert')).toHaveTextContent('Só uma conta ativa coordena uma unidade.');
    expect(onDone).not.toHaveBeenCalled();
  });

  it('puts names together as they are said', () => {
    expect([inWords([]), inWords(['Serra']), inWords(['Serra', 'Vila Velha']), inWords(['A', 'B', 'C'])]).toEqual(['', 'Serra', 'Serra e Vila Velha', 'A, B e C']);
  });
});

describe('the administration of the company', () => {
  const open = async (company?: { id: string; name: string }) => {
    render(<MemoryRouter><AdministrationPanel company={company} unitsHref="/admin/cadastro" /></MemoryRouter>);
    await screen.findByRole('region', { name: 'Administradores' });
    return userEvent.setup();
  };

  it('says who administrates, who coordinates each unit, which has nobody, and what was given', async () => {
    await open();
    const administrators = within(screen.getByRole('region', { name: 'Administradores' }));
    expect(administrators.getByText('Rita Paes')).toBeVisible();
    // the administrator of the company changes no administrator
    expect(administrators.getByText('quem muda é a SIPAT Online')).toBeVisible();
    expect(administrators.queryByRole('button')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Adicionar administrador' })).not.toBeInTheDocument();
    const units = within(screen.getByRole('region', { name: 'Coordenadores' }));
    expect(within(units.getByRole('listitem', { name: 'Vila Velha' })).getAllByRole('button', { name: /^Mudar a coordenação de/ })).toHaveLength(2);
    expect(within(units.getByRole('listitem', { name: 'Serra' })).getByText('Sem coordenador')).toBeVisible();
    const history = within(screen.getByRole('region', { name: 'Histórico' }));
    expect(history.getByText('Rita Paes delegou Vila Velha a Maria Souza')).toBeVisible();
    expect(history.getByText('Equipe SIPAT Online deu a administração a Rita Paes')).toBeVisible();
  });

  it('opens who is in the unit from how many they are', async () => {
    vi.mocked(api.listRegistryPeople).mockResolvedValue({ items: [{ id: 'ana', person: 'Ana Costa', login: 'ana', unit: 'Serra', sector: null }], totalCount: 300 });
    const user = await open();
    await user.click(within(screen.getByRole('listitem', { name: 'Serra' })).getByRole('button', { name: '300 pessoas' }));
    expect(await within(await screen.findByRole('dialog', { name: 'Serra' })).findByText('Ana Costa')).toBeInTheDocument();
    expect(api.listRegistryPeople).toHaveBeenLastCalledWith({ unitId: 'serra' }, expect.objectContaining({ offset: 0 }));
  });

  it('chooses who coordinates the unit that has nobody, and reads everything again', async () => {
    vi.mocked(api.delegateCoordination).mockResolvedValue({ delegated: 1, kept: [] });
    const user = await open();
    await user.click(screen.getByRole('button', { name: 'Escolher quem coordena Serra' }));
    await user.click(await screen.findByRole('checkbox', { name: /Ana Costa/ }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Delegar coordenação' }));
    expect(await screen.findByRole('status')).toHaveTextContent('Ana Costa coordena Serra.');
    expect(vi.mocked(api.getCompanyTeam).mock.calls.length).toBeGreaterThanOrEqual(3);
  });

  it('lets the operation choose, among the collaborators, who administrates', async () => {
    vi.mocked(api.getCompanyTeam).mockResolvedValue(team({ appoints: true }));
    vi.mocked(api.promoteToAdministrator).mockResolvedValue(undefined as never);
    const user = await open({ id: 'c-1', name: 'Acme' });
    const administrators = within(screen.getByRole('region', { name: 'Administradores' }));
    expect(administrators.getByRole('button', { name: 'Editar Rita Paes' })).toHaveTextContent('Login e senha');
    await user.click(screen.getByRole('button', { name: 'Adicionar administrador' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Escolher um colaborador' }));
    const choose = within(await screen.findByRole('dialog', { name: 'Escolher um colaborador' }));
    // neither who already is one nor who lost the access
    expect((await choose.findAllByRole('radio')).map(radio => radio.closest('label')!.querySelector('strong')!.textContent)).toEqual(['Ana Costa', 'Bia Reis']);
    await user.click(choose.getByRole('radio', { name: /Ana Costa/ }));
    await user.click(choose.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByRole('dialog', { name: 'Tornar administrador' })).toBeVisible();
  });

  it('lets the operation correct the name, the login and the password of an administrator, and not the access, which is elsewhere', async () => {
    vi.mocked(api.getCompanyTeam).mockResolvedValue(team({ appoints: true }));
    vi.mocked(api.changeEmployeeLogin).mockResolvedValue({ loginIdentifier: 'rita.paes' });
    const user = await open({ id: 'c-1', name: 'Acme' });
    await user.click(screen.getByRole('button', { name: 'Editar Rita Paes' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Editar administrador' }));
    expect(dialog.queryByLabelText(/Acesso ativo/)).not.toBeInTheDocument();
    expect(dialog.getByLabelText('Nova senha (opcional)')).toBeVisible();
    await user.clear(dialog.getByLabelText('Login'));
    await user.type(dialog.getByLabelText('Login'), 'rita.paes');
    await user.click(dialog.getByRole('button', { name: 'Salvar alterações' }));
    expect(api.changeEmployeeLogin).toHaveBeenCalledWith('rita', 'rita.paes');
    expect(await screen.findByRole('status')).toHaveTextContent('Dados de Rita Paes atualizados (login).');
  });

  it('a company without units is told where they are made', async () => {
    vi.mocked(api.getCompanyTeam).mockResolvedValue(team({ units: [], history: [] }));
    await open();
    expect(screen.getByRole('link', { name: 'Criar unidades' })).toHaveAttribute('href', '/admin/cadastro');
    expect(screen.getByText('Nada foi mudado ainda.')).toBeVisible();
  });
});

describe('the first time of who coordinates', () => {
  const open = (mine: boolean) => render(<MemoryRouter><UnitScopeProvider enabled mine={mine} scopeKey="acme"><FirstCoordinationCard personId="ana" /></UnitScopeProvider></MemoryRouter>);

  it('says what changed, once, and again when the units change', async () => {
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry, units: [registry.units[0]] });
    const user = userEvent.setup();
    open(true);
    expect(await screen.findByRole('heading', { name: 'Agora você coordena Vila Velha' })).toBeVisible();
    expect(screen.getByRole('link', { name: /Ver quem falta/ })).toHaveAttribute('href', '/admin/learning?status=not-started');
    await user.click(screen.getByRole('button', { name: 'Fechar' }));
    cleanup();
    forgetCompanyPeople();
    const { container } = open(true);
    await waitFor(() => expect(api.getCompanyRegistry).toHaveBeenCalledTimes(2));
    expect(container).toBeEmptyDOMElement();
    cleanup();
    forgetCompanyPeople();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry);
    open(true);
    expect(await screen.findByRole('heading', { name: 'Agora você coordena Vila Velha e Serra' })).toBeVisible();
  });

  it('is not for who administrates the company', async () => {
    const { container } = open(false);
    await waitFor(() => expect(api.getCompanyRegistry).toHaveBeenCalled());
    expect(container).toBeEmptyDOMElement();
  });
});
