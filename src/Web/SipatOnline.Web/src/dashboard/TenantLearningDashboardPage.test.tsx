import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import TenantLearningDashboardPage from './TenantLearningDashboardPage';
import { participationTable } from '@/test/participationTable';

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
      if (url === '/api/admin/learning/participation?table=true') {
        return Response.json(participationTable([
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
        ]));
      }
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Onde as pessoas estão' })).toBeVisible();
    expect(screen.getByText('2 pessoas recebem')).toBeVisible();
    expect(screen.getByText('1 com acesso não recebe')).toBeVisible();
    expect(screen.queryByText(/contas no total/)).not.toBeInTheDocument();
    // who started and has a day open to finish is what the administrator acts on
    expect(screen.getAllByRole('button', { name: /^Pendentes/ })[0]).toHaveTextContent(/^Pendentes1/);
    const split = within(screen.getByRole('list', { name: 'Pessoas por situação' }));
    expect(split.getAllByRole('button').map((row) => row.textContent)).toEqual(['Concluíram150%', 'Pendentes150%', 'Não começaram00%']);
    expect(within(screen.getByRole('list', { name: 'Presença em cada dia' })).getByText(/50%/)).toBeVisible();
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

  it('goes from the number of the pending ones to who they are, and from one of them to their days', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: 3, items: ['Ana', 'Bruno', 'Carla'].map((name, index) => ({ id: `p${index}`, displayName: name, loginIdentifier: `MAT-${index}`, isActive: true })) });
      }
      if (url === '/api/admin/learning/participation?table=true') {
        const day = (person: number, position: number, opensOn: string, completed: number) => ({
          participantId: `p${person}`, displayName: ['Ana', 'Bruno', 'Carla'][person], loginIdentifier: `MAT-${person}`, trackId: `d${position}`, trackTitle: `Dia ${position}`,
          assignedAt: '2026-01-01T00:00:00Z', lessonCount: 2, completedLessonCount: completed, progressPercentage: completed * 50, isCompleted: completed === 2,
          dayPosition: position, opensOn,
        });
        // the first day is open, the second opens far ahead
        return Response.json(participationTable([0, 1, 2].flatMap(person => [day(person, 1, '2026-01-01', [2, 1, 0][person]), day(person, 2, '2099-01-10', 0)])));
      }
      if (url === '/api/admin/learning/participants/p1/outcomes') {
        return Response.json({ completedActivities: 1, skippedActivities: 0, certificates: [], games: [{ trackId: 'd1', title: 'Corta o risco', outcome: 'completed', stars: 3, score: 120, recordedAt: '2026-01-02T12:00:00Z' }] });
      }
      if (url === '/api/admin/learning/participants/p1/report') {
        const card = { sipatEventId: '', description: null, revisionNumber: 1, lessonCount: 2 };
        const video = (id: string, watchedPercentage: number) => ({ id, title: `Vídeo ${id}`, description: null, position: 1, durationMilliseconds: 60_000, lastPlaybackPositionMilliseconds: 0,
          watchedPercentage, isCompleted: watchedPercentage === 100, completedAt: watchedPercentage === 100 ? '2026-01-02T12:00:00Z' : null });
        return Response.json({ participantId: 'p1', loginIdentifier: 'MAT-1', displayName: 'Bruno', tracks: [
          { track: { ...card, id: 'd1', title: 'Dia 1', dayPosition: 1, completedLessonCount: 1, progressPercentage: 50 }, lessons: [video('a', 100), video('b', 0)] },
          { track: { ...card, id: 'd2', title: 'Dia 2', dayPosition: 2, completedLessonCount: 0, progressPercentage: 0, isLocked: true, opensOn: '2099-01-10' }, lessons: [] },
        ] });
      }
      throw new Error(`Unexpected request: ${url}`);
    }));
    const user = userEvent.setup();

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByText('1 de 2 dias abertos')).toBeVisible();
    expect(screen.getByText('O próximo abre em 10/01')).toBeVisible();
    expect(screen.getByText('Abre em 10/01')).toBeVisible();
    await user.click(screen.getAllByRole('button', { name: /^Pendentes/ })[0]);
    const list = within(await screen.findByRole('dialog', { name: 'Pendentes' }));
    expect(list.getByText(/^1 pessoa/)).toHaveTextContent('Começaram e têm dia aberto para terminar');
    for (const out of ['Ana', 'Carla']) expect(list.queryByText(out)).not.toBeInTheDocument();

    await user.click(list.getByRole('button', { name: /Bruno/ }));
    const person = within(await screen.findByRole('dialog', { name: 'Bruno' }));
    // the day where they stopped is the one open, with what was made of its video and of its game
    expect(await person.findByRole('button', { name: /^Dia 1/ })).toHaveAttribute('aria-expanded', 'true');
    expect(person.getByText('Corta o risco')).toBeVisible();
    expect(person.getByRole('button', { name: /^Dia 2/ })).toHaveTextContent('Abre em 10/01');

    await user.click(person.getByRole('button', { name: 'Voltar para Pendentes' }));
    expect(await screen.findByRole('dialog', { name: 'Pendentes' })).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Fechar pendentes' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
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
      if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable());
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Ninguém recebe um treinamento ainda' })).toBeVisible();
    expect(screen.getByText('2 com acesso não recebem')).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Pessoas em cada etapa' })).not.toBeInTheDocument();
    expect(screen.queryByText('PRÓXIMO PASSO')).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Escolher participantes' })).not.toBeInTheDocument();
  });

  it('shows an explicit empty state without a zero-valued chart for a company with no participants', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] });
      }
      if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable());
      throw new Error(`Unexpected request: ${url}`);
    }));

    render(<MemoryRouter><TenantLearningDashboardPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'Ainda não há colaboradores' })).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Pessoas em cada etapa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('table', { name: 'Colaboradores da empresa' })).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Nenhum dia entregue' })).toBeVisible();
  });

  it('pages through the company participants and filters them by name', async () => {
    const people = Array.from({ length: 30 }, (_, index) => ({
      id: `p${index}`, displayName: `Pessoa ${String(index + 1).padStart(2, '0')}`, loginIdentifier: `MAT-${index}`, isActive: true,
    }));
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/admin/users/participants?offset=0&limit=1000') {
        return Response.json({ offset: 0, limit: 100, totalCount: people.length, items: people });
      }
      if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable(people.map(person => ({
        participantId: person.id, displayName: person.displayName, loginIdentifier: person.loginIdentifier, trackId: 't1', trackTitle: 'Ergonomia',
        assignedAt: '2026-01-01T00:00:00Z', lessonCount: 2, isCompleted: person.id === 'p20',
        // the 21st finished and the 12th is halfway
        completedLessonCount: person.id === 'p20' ? 2 : person.id === 'p11' ? 1 : 0, progressPercentage: person.id === 'p20' ? 100 : person.id === 'p11' ? 50 : 0,
      }))));
      throw new Error(`Unexpected request: ${url}`);
    }));
    const user = userEvent.setup();

    render(<MemoryRouter><TenantLearningDashboardPage companyName="Acme" /></MemoryRouter>);

    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(screen.getByRole('heading', { name: 'Colaboradores da Acme' })).toBeVisible();
    // a hundred fit in a page, whoever finished first and the rest by progress
    const people30 = () => within(table).getAllByRole('row').slice(1).map(row => within(row).getAllByRole('cell')[0].textContent);
    expect(people30()).toHaveLength(30);
    expect(people30().slice(0, 3)).toEqual(['Pessoa 21MAT-20', 'Pessoa 12MAT-11', 'Pessoa 01MAT-0']);
    expect(screen.getByRole('columnheader', { name: 'Situação' })).toHaveAttribute('aria-sort', 'descending');
    expect(screen.queryByRole('button', { name: 'Próxima página' })).not.toBeInTheDocument();

    // any title puts the table in its order, and a second click turns it around
    await user.click(screen.getByRole('button', { name: 'Colaborador' }));
    expect(people30()[0]).toBe('Pessoa 01MAT-0');
    await user.click(screen.getByRole('button', { name: 'Colaborador' }));
    expect(people30()[0]).toBe('Pessoa 30MAT-29');
    expect(screen.getByRole('columnheader', { name: 'Colaborador' })).toHaveAttribute('aria-sort', 'descending');
    await user.click(screen.getByRole('button', { name: 'Colaborador' }));

    await user.selectOptions(screen.getByRole('combobox', { name: 'Por página' }), '25');
    expect(people30()).toHaveLength(25);
    expect(screen.getByText('Mostrando 1–25 de 30')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Página anterior' })).toBeDisabled();

    await user.click(screen.getByRole('button', { name: 'Próxima página' }));
    expect(screen.getByText('Mostrando 26–30 de 30')).toBeVisible();
    expect(within(table).getByText('Pessoa 30')).toBeVisible();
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
