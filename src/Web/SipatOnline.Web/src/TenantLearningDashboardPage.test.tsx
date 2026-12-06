import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import TenantLearningDashboardPage from './TenantLearningDashboardPage';

afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe('tenant learning dashboard', () => {
  it('shows company-wide participant distribution and progress by track', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({
          offset: 0,
          limit: 100,
          totalCount: 3,
          items: [
            { id: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001', isActive: true },
            { id: 'p2', displayName: 'Bruno Lima', loginIdentifier: 'MAT-002', isActive: true },
            { id: 'p3', displayName: 'Carla Nunes', loginIdentifier: 'MAT-003', isActive: false },
            { id: 'p4', displayName: 'Davi Rocha', loginIdentifier: 'MAT-004', isActive: true },
          ],
        });
      }
      if (url === '/api/admin/learning/participation') {
        return Response.json([
          {
            participantId: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001',
            trackId: 't1', trackTitle: 'Ergonomia', assignedAt: '2026-01-01T00:00:00Z',
            lessonCount: 2, completedLessonCount: 2, progressPercentage: 100, isCompleted: true,
          },
          {
            participantId: 'p2', displayName: 'Bruno Lima', loginIdentifier: 'MAT-002',
            trackId: 't1', trackTitle: 'Ergonomia', assignedAt: '2026-01-02T00:00:00Z',
            lessonCount: 2, completedLessonCount: 1, progressPercentage: 40, isCompleted: false,
          },
          // who lost the access, and an account that is not in the list, weigh on nothing
          {
            participantId: 'p3', displayName: 'Carla Nunes', loginIdentifier: 'MAT-003',
            trackId: 't1', trackTitle: 'Ergonomia', assignedAt: '2026-01-02T00:00:00Z',
            lessonCount: 2, completedLessonCount: 0, progressPercentage: 0, isCompleted: false,
          },
          {
            participantId: 'conta-fora', displayName: 'Fora', loginIdentifier: 'FORA',
            trackId: 't1', trackTitle: 'Ergonomia', assignedAt: '2026-01-02T00:00:00Z',
            lessonCount: 2, completedLessonCount: 2, progressPercentage: 100, isCompleted: true,
          },
        ]);
      }
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Onde as pessoas estão' })).toBeVisible();
    expect(screen.getByText('2 pessoas recebem')).toBeVisible();
    expect(screen.getByText('1 pessoa com acesso não recebe')).toBeVisible();
    expect(screen.queryByText(/contas no total/)).not.toBeInTheDocument();
    // who started and has a day open to finish is what the administrator acts on
    expect(screen.getByRole('button', { name: /^Pendentes/ })).toHaveTextContent(/^Pendentes1/);
    const split = within(screen.getByRole('list', { name: 'Pessoas por situação' }));
    expect(split.getAllByRole('button').map((row) => row.textContent)).toEqual(['Concluíram150%', 'Com dia pendente150%', 'Não começaram00%']);
    expect(within(screen.getByRole('list', { name: 'Presença em cada dia' })).getByText('1 de 2 · 50%')).toBeVisible();
    expect(screen.getByRole('heading', { name: 'Engajamento' })).toBeVisible();
    // the people come last: the picture of the company first
    const headings = screen.getAllByRole('heading', { level: 2 }).map((heading) => heading.textContent);
    expect(headings.at(-1)).toMatch(/^Colaboradores da /);
    const steps = within(screen.getByRole('list', { name: 'Pessoas em cada etapa' }));
    expect(steps.getAllByRole('button').map((row) => row.textContent)).toEqual(['Não começaram0', 'Estão em Ergonomia1', 'Concluíram1']);
    const table = within(screen.getByRole('table', { name: 'Colaboradores da empresa' }));
    expect(table.getByText('Ana Costa')).toBeVisible();
    expect(table.getByText('1 de 1')).toBeVisible();
    for (const out of ['Carla Nunes', 'Davi Rocha', 'Fora']) expect(table.queryByText(out)).not.toBeInTheDocument();
  });

  it('shows in the list only the people with a day to finish, from the card of the pending ones', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: 3, items: ['Ana', 'Bruno', 'Carla'].map((name, index) => ({ id: `p${index}`, displayName: name, loginIdentifier: `MAT-${index}`, isActive: true })) });
      }
      if (url === '/api/admin/learning/participation') {
        const day = (person: number, position: number, opensOn: string, completed: number) => ({
          participantId: `p${person}`, displayName: ['Ana', 'Bruno', 'Carla'][person], loginIdentifier: `MAT-${person}`, trackId: `d${position}`, trackTitle: `Dia ${position}`,
          assignedAt: '2026-01-01T00:00:00Z', lessonCount: 2, completedLessonCount: completed, progressPercentage: completed * 50, isCompleted: completed === 2,
          dayPosition: position, opensOn,
        });
        // the first day is open, the second opens far ahead
        return Response.json([0, 1, 2].flatMap(person => [day(person, 1, '2026-01-01', [2, 1, 0][person]), day(person, 2, '2099-01-10', 0)]));
      }
      throw new Error(`Unexpected request: ${url}`);
    }));
    const user = userEvent.setup();

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByText('1 de 2 dias abertos')).toBeVisible();
    expect(screen.getByText('O próximo abre em 10/01')).toBeVisible();
    expect(screen.getByText('Abre em 10/01')).toBeVisible();
    await user.click(screen.getByRole('button', { name: /^Pendentes/ }));
    expect(screen.getByRole('status')).toHaveTextContent('Mostrando só:Com dia pendente');
    const table = within(screen.getByRole('table', { name: 'Colaboradores da empresa' }));
    expect(table.getByText('Bruno')).toBeVisible();
    for (const out of ['Ana', 'Carla']) expect(table.queryByText(out)).not.toBeInTheDocument();
  });

  it('says that nobody receives a training yet, instead of counting people nothing was given to', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({
          offset: 0,
          limit: 100,
          totalCount: 2,
          items: [
            { id: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001', isActive: true },
            { id: 'p2', displayName: 'Bruno Lima', loginIdentifier: 'MAT-002', isActive: true },
          ],
        });
      }
      if (url === '/api/admin/learning/participation') return Response.json([]);
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Ninguém recebe um treinamento ainda' })).toBeVisible();
    expect(screen.getByText('2 pessoas com acesso não recebem')).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Pessoas em cada etapa' })).not.toBeInTheDocument();
    expect(screen.queryByText('PRÓXIMO PASSO')).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Escolher participantes' })).not.toBeInTheDocument();
  });

  it('shows an explicit empty state without a zero-valued chart for a company with no participants', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] });
      }
      if (url === '/api/admin/learning/participation') return Response.json([]);
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Ainda não há colaboradores' })).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Pessoas em cada etapa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('table', { name: 'Colaboradores da empresa' })).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Nenhum dia entregue' })).toBeVisible();
  });

  it('pages through the company participants and filters them by name', async () => {
    const people = Array.from({ length: 11 }, (_, index) => ({
      id: `p${index}`, displayName: `Pessoa ${String(index + 1).padStart(2, '0')}`, loginIdentifier: `MAT-${index}`, isActive: true,
    }));
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: people.length, items: people });
      }
      if (url === '/api/admin/learning/participation') return Response.json(people.map(person => ({
        participantId: person.id, displayName: person.displayName, loginIdentifier: person.loginIdentifier, trackId: 't1', trackTitle: 'Ergonomia',
        assignedAt: '2026-01-01T00:00:00Z', lessonCount: 2, completedLessonCount: 0, progressPercentage: 0, isCompleted: false,
      })));
      throw new Error(`Unexpected request: ${url}`);
    }));
    const user = userEvent.setup();

    render(<MemoryRouter><TenantLearningDashboardPage companyName="Acme" /></MemoryRouter>);

    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(screen.getByRole('heading', { name: 'Colaboradores da Acme' })).toBeVisible();
    expect(within(table).getAllByRole('row')).toHaveLength(9);
    expect(screen.getByText('Mostrando 1–8 de 11')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Página anterior' })).toBeDisabled();

    await user.click(screen.getByRole('button', { name: 'Próxima página' }));
    expect(screen.getByText('Mostrando 9–11 de 11')).toBeVisible();
    expect(within(table).getByText('Pessoa 11')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Próxima página' })).toBeDisabled();

    await user.type(screen.getByPlaceholderText('Buscar por nome ou login'), 'pessoa 03');
    expect(screen.getByText('Mostrando 1–1 de 1')).toBeVisible();
    expect(within(table).getByText('Pessoa 03')).toBeVisible();
  });

  it('reports load failures instead of rendering a successful-looking empty dashboard', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('Serviço indisponível')));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('alert')).toHaveTextContent('Serviço indisponível');
    expect(screen.queryByRole('list', { name: 'Pessoas em cada etapa' })).not.toBeInTheDocument();
  });
});
