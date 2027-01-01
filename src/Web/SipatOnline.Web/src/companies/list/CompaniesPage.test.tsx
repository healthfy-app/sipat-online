import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { addDays, brasiliaToday } from '@/access/dates';
import PlatformHomePage from './CompaniesPage';
import * as api from '@/api';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  changeCompanyPlan: vi.fn(),
  changeCompanySignup: vi.fn(),
  changePeopleLimit: vi.fn(),
  createPlatformCompany: vi.fn(),
  createPlatformUser: vi.fn(),
  getPlatformDashboard: vi.fn(),
  listCompanyPeople: vi.fn(),
  listPlatformCourses: vi.fn(),
}));

afterEach(cleanup);

const acme = { id: 't1', key: 'acme', name: 'Acme', isActive: true, employeeCount: 10, administratorCount: 1, totalUserCount: 11 };
const beta = { id: 't2', key: 'beta', name: 'Beta', isActive: false, employeeCount: 3, administratorCount: 0, totalUserCount: 4 };

beforeEach(() => {
  vi.mocked(api.getPlatformDashboard).mockReset().mockResolvedValue([acme, beta] as api.PlatformCompanyOverview[]);
  vi.mocked(api.createPlatformUser).mockReset();
  vi.mocked(api.createPlatformCompany).mockReset();
});

function renderHome(path = '/platform') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <PlatformHomePage />
    </MemoryRouter>,
  );
}

describe('Platform companies', () => {
  it('lists companies with their administration state instead of a misplaced action', async () => {
    renderHome();

    expect(await screen.findByText('Acme')).toBeInTheDocument();
    const acmeRow = screen.getByRole('row', { name: /Acme/ });
    expect(acmeRow).toHaveTextContent(/Acme.*acme.*10.*Ativa/);
    expect(within(acmeRow).getByRole('link', { name: 'Abrir empresa Acme' })).toHaveAttribute('href', '/platform/companies/t1');
    expect(screen.queryByText(/sem administrador/i)).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Atribuir administrador' })).not.toBeInTheDocument();
    expect(screen.getByText('1 empresa ativa na plataforma')).toBeInTheDocument();
    expect(api.listPlatformCourses).not.toHaveBeenCalled();
  });

  it('combines company search and status filters', async () => {
    const user = userEvent.setup();
    renderHome();

    // the list opens on the active companies: the inactive one shows only when asked for
    await screen.findByText('Acme');
    expect(screen.queryByText('Beta')).not.toBeInTheDocument();
    await user.selectOptions(screen.getByLabelText('Status'), 'all');
    expect(screen.getByText('Beta')).toBeInTheDocument();
    await user.type(screen.getByLabelText('Buscar empresa'), 'a');
    await user.selectOptions(screen.getByLabelText('Status'), 'active');
    expect(screen.queryByText('Beta')).not.toBeInTheDocument();
    expect(screen.getByText('Acme')).toBeInTheDocument();
  });

  it('shows the companies a number of the top counts, and opens the participants by company', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([acme, beta, { ...acme, id: 't3', key: 'mostra', name: 'Mostra', isDemo: true, employeeCount: 5 }] as api.PlatformCompanyOverview[]);
    vi.mocked(api.listCompanyPeople).mockResolvedValue({ totalCount: 1, items: [{ id: 'u7', loginIdentifier: 'bia', displayName: 'Bia Reis', isActive: true, progressPercentage: 40, completedLessonCount: 2, lessonCount: 5 }] });
    renderHome();

    const numbers = within(await screen.findByRole('list', { name: 'Resumo das empresas' }));
    await user.click(numbers.getByRole('button', { name: /inativa$/ }));
    expect(screen.getByText('Beta')).toBeInTheDocument();
    expect(screen.queryByText('Acme')).not.toBeInTheDocument();
    await user.click(numbers.getByRole('button', { name: /de demonstração$/ }));
    expect(screen.getByText('Mostra')).toBeInTheDocument();
    expect(screen.queryByText('Beta')).not.toBeInTheDocument();

    // the demonstration and the inactive one are not in the count, nor on what it opens
    await user.click(numbers.getByRole('button', { name: /participantes$/ }));
    const panel = within(await screen.findByRole('dialog', { name: 'Participantes' }));
    expect(panel.getAllByRole('row')).toHaveLength(2);
    await user.click(panel.getByRole('button', { name: /Acme$/ }));
    expect(await screen.findByRole('button', { name: /^Bia Reis/ })).toBeVisible();
    expect(api.listCompanyPeople).toHaveBeenCalledWith('t1', expect.objectContaining({ offset: 0, sort: 'progress', descending: true }));
  });

  it("turns the signup of a company's login page off from its menu", async () => {
    const user = userEvent.setup();
    vi.mocked(api.changeCompanySignup).mockResolvedValue({ loginSignup: false });
    renderHome();

    await user.click(await screen.findByRole('button', { name: 'Ações da empresa Acme' }));
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ ...acme, loginSignup: false }, beta] as api.PlatformCompanyOverview[]);
    await user.click(screen.getByRole('menuitem', { name: 'Desligar cadastro na tela de login' }));

    expect(api.changeCompanySignup).toHaveBeenCalledWith('t1', false);
    expect(await screen.findByRole('status')).toHaveTextContent('Acme: cadastro na tela de login desligado.');
    await user.click(screen.getByRole('button', { name: 'Ações da empresa Acme' }));
    expect(await screen.findByRole('menuitem', { name: 'Ligar cadastro na tela de login' })).toBeInTheDocument();
  });

  it('adds an administrator from the company row menu without leaving the page', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformUser).mockResolvedValue({
      id: 'u1', tenantId: 't2', tenantKey: 'beta', tenantName: 'Beta', loginIdentifier: 'ana.admin',
      displayName: 'Ana Souza', roles: ['ClientAdmin'], isActive: true, createdAt: '2026-11-12T00:00:00Z',
    });
    renderHome();

    await screen.findByText('Acme');
    await user.selectOptions(screen.getByLabelText('Status'), 'all');
    await user.click(await screen.findByRole('button', { name: 'Ações da empresa Beta' }));
    expect(screen.getByRole('menuitem', { name: /Entrar no painel da empresa/ })).toHaveAttribute('href', '/admin/dashboard?companyId=t2');
    await user.click(screen.getByRole('menuitem', { name: /Adicionar administrador/ }));
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar administrador' });
    await user.type(within(dialog).getByLabelText('Nome'), 'Ana Souza');
    await user.type(within(dialog).getByLabelText('Login'), 'ana.admin');
    await user.type(within(dialog).getByLabelText('Senha inicial temporária'), 'SenhaSegura123!');
    await user.click(within(dialog).getByRole('button', { name: 'Adicionar administrador' }));

    expect(api.createPlatformUser).toHaveBeenCalledWith({
      tenantId: 't2', displayName: 'Ana Souza', loginIdentifier: 'ana.admin', initialPassword: 'SenhaSegura123!', role: 'ClientAdmin',
    });
    expect(await screen.findByRole('status')).toHaveTextContent('Ana Souza agora administra a Beta.');
  });

  it('shows how many people each company has of all it bought', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ ...acme, maxPeople: 1200 }, { ...beta, isActive: true, maxPeople: 3 }, { ...acme, id: 't4', name: 'Gama', key: 'gama' }] as api.PlatformCompanyOverview[]);
    renderHome();
    expect(await screen.findByRole('row', { name: /Acme/ })).toHaveTextContent('10de 1.200');
    expect(within(screen.getByRole('row', { name: /Beta/ })).getByTitle('A empresa chegou ao limite de pessoas')).toHaveTextContent('3de 3');
    expect(screen.getByRole('row', { name: /Gama/ })).toHaveTextContent('10sem limite');
  });

  it('changes the plan and the limit of people from the company row menu', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ ...acme, plan: 'Prata', maxPeople: 50 }] as api.PlatformCompanyOverview[]);
    vi.mocked(api.changeCompanyPlan).mockResolvedValue({ plan: 'Ouro' });
    vi.mocked(api.changePeopleLimit).mockResolvedValue({ maxPeople: 600 });
    renderHome();

    await user.click(await screen.findByRole('button', { name: 'Ações da empresa Acme' }));
    await user.click(screen.getByRole('menuitem', { name: 'Mudar plano' }));
    const plan = await screen.findByRole('dialog', { name: 'Plano da Acme' });
    expect(within(plan).getByRole('button', { name: 'Salvar plano' })).toBeDisabled();
    await user.click(within(plan).getByRole('combobox', { name: 'Plano: Prata' }));
    await user.click(await screen.findByRole('option', { name: /^Ouro/ }));
    await user.click(within(plan).getByRole('button', { name: 'Salvar plano' }));
    expect(api.changeCompanyPlan).toHaveBeenCalledWith('t1', 'Ouro');
    expect(await screen.findByRole('status')).toHaveTextContent('Acme agora está no plano Ouro.');

    await user.click(screen.getByRole('button', { name: 'Ações da empresa Acme' }));
    await user.click(screen.getByRole('menuitem', { name: 'Mudar limite de pessoas' }));
    const limit = await screen.findByRole('dialog', { name: 'Limite de pessoas da Acme' });
    const field = within(limit).getByLabelText('Pessoas contratadas');
    expect(field).toHaveValue(50);
    await user.clear(field);
    await user.type(field, '5');
    expect(within(limit).getByRole('status')).toHaveTextContent('Ninguém perde o acesso');
    await user.clear(field);
    await user.type(field, '600');
    await user.click(within(limit).getByRole('button', { name: 'Salvar limite' }));
    expect(api.changePeopleLimit).toHaveBeenCalledWith('t1', 600);
    expect(await screen.findByRole('status')).toHaveTextContent('Acme: limite de 600 pessoas.');
    // the list is read again after each change
    expect(api.getPlatformDashboard).toHaveBeenCalledTimes(3);
  });

  it('creates a company with its first administrator in a dialog', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCompany).mockResolvedValue({ id: 't3', key: 'gama-ltda', name: 'Gama Ltda', createdAt: '', isActive: true });
    renderHome();

    await user.click(await screen.findByRole('button', { name: 'Nova empresa' }));
    const dialog = screen.getByRole('dialog', { name: 'Nova empresa' });
    await user.type(within(dialog).getByLabelText('Nome da empresa'), 'Gama Ltda');
    expect(within(dialog).getByLabelText('Identificador do portal')).toHaveValue('gama-ltda');
    await user.type(within(dialog).getByLabelText('Nome do administrador'), 'Bruno');
    await user.type(within(dialog).getByLabelText('Login do administrador'), 'bruno');
    await user.type(within(dialog).getByLabelText('Senha inicial temporária'), 'SenhaSegura123!');
    // the plan starts on the smallest one and is picked from a list with each plan's medal and what it adds
    expect(within(dialog).getByRole('combobox', { name: /Plano: Bronze/ })).toBeVisible();
    await user.click(within(dialog).getByRole('combobox', { name: /Plano: Bronze/ }));
    await user.click(await screen.findByRole('option', { name: /Ouro.*logo, cores e certificado personalizados/ }));
    expect(within(dialog).getByRole('combobox', { name: /Plano: Ouro/ })).toBeVisible();
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar empresa' }));

    expect(api.createPlatformCompany).toHaveBeenCalledWith({
      key: 'gama-ltda', name: 'Gama Ltda', adminLoginIdentifier: 'bruno', adminDisplayName: 'Bruno', adminPassword: 'SenhaSegura123!', plan: 'Ouro',
      // the term starts at today + 30
      accessUntil: addDays(brasiliaToday(), 30),
    });
    expect(await screen.findByRole('status')).toHaveTextContent('Gama Ltda foi cadastrada');
  });

  it('sorts the company directory and paginates results', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue(
      Array.from({ length: 112 }, (_, index) => ({
        id: `t${index + 1}`,
        key: `empresa-${index + 1}`,
        name: `Empresa ${index + 1}`,
        isActive: true,
        employeeCount: 112 - index,
        administratorCount: 1,
        totalUserCount: 113 - index,
      })) as api.PlatformCompanyOverview[],
    );
    const user = userEvent.setup();
    renderHome();

    const table = await screen.findByRole('table', { name: 'Diretório de empresas' });
    await user.click(screen.getByRole('button', { name: 'Participantes' }));
    expect(screen.getByRole('columnheader', { name: /Participantes/ })).toHaveAttribute('aria-sort', 'ascending');
    expect(within(table).getAllByRole('row')[1]).toHaveTextContent('Empresa 112');
    expect(screen.getByText('Mostrando 1–100 de 112')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Próxima página' }));
    expect(within(table).getAllByRole('row')).toHaveLength(13);
    expect(within(table).getAllByRole('row')[1]).toHaveTextContent('Empresa 12');
    expect(screen.getByText('Página 2 de 2')).toBeInTheDocument();
  });
});
