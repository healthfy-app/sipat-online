import { describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from './App';
import { sessionOf } from './test/testSession';
import { prepareAppTests } from '@/test/appScene';

vi.mock('./chat/ChatWidget', async () => (await import('@/test/appDoubles')).chatWidget());
vi.mock('./comments/desk/CommentsBadge', async () => (await import('@/test/appDoubles')).commentsBadge());
vi.mock('./chat/help/SupportBadge', async () => (await import('@/test/appDoubles')).supportBadge());
vi.mock('./signup/desk/SignupBadge', async () => (await import('@/test/appDoubles')).signupBadge());
vi.mock('./entries/EntriesBadge', async () => (await import('@/test/appDoubles')).entriesBadge());
vi.mock('./signup/SignupWay', async () => (await import('@/test/appDoubles')).signupWay());

prepareAppTests();

describe('tenant portal', () => {
  it('shows the company its plan medal beside the logo, with the plan on hover', async () => {
    window.history.pushState({}, '', '/admin/appearance');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf('Administrator'));
      if (url === '/api/admin/capabilities') return Response.json({
        customizeGrid: true, customBranding: true, customCertificate: true, quizzes: false, internalVideos: false, plan: 'Ouro',
      });
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    const navigation = await screen.findByRole('complementary', { name: 'Navegação principal' });
    const medal = await within(navigation).findByRole('button', { name: 'Plano Ouro' });
    expect(within(navigation).getByRole('link', { name: 'Acme - início' })).not.toContainElement(medal);
    await userEvent.setup().hover(medal);
    const tooltip = await screen.findByRole('tooltip');
    expect(within(tooltip).getByText(/Inclusão de logos e cores personalizadas/)).toHaveTextContent('(incluído)');
  });

  it.each([
    { label: 'catalog', path: '/learning', coursesActive: true },
    { label: 'page of a training', path: '/learning/treinamentos/unassigned', coursesActive: true },
    { label: 'course player', path: '/learning/tracks/unassigned', coursesActive: true },
    { label: 'certificates', path: '/learning/certificates', coursesActive: false },
  ])('uses the favicon brand and one consistently styled active learner link in $label', async ({ path, coursesActive }) => {
    window.history.pushState({}, '', path);
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', logoReference: null,
        primaryColor: '#123456', secondaryColor: '#FFFFFF',
      });
      if (url === '/api/identity/session') return Response.json(sessionOf('Collaborator', { id: 'participant', loginIdentifier: 'participant', displayName: 'Maria' }));
      if (url === '/api/learning/tracks' || url === '/api/learning/certificates') return Response.json([]);
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    const sidebar = await screen.findByRole('complementary', { name: 'Área do aluno' });
    const courses = within(sidebar).getByRole('link', { name: 'Meus treinamentos' });
    const certificates = within(sidebar).getByRole('link', { name: 'Meus certificados' });
    expect(coursesActive ? courses : certificates).toHaveAttribute('aria-current', 'page');
    expect(coursesActive ? certificates : courses).not.toHaveAttribute('aria-current');
    expect(within(sidebar).getByRole('img', { name: 'SIPAT Online' })).toHaveAttribute('src', '/favicon.svg');
  });

  it('keeps an administrator of the company inside its administration', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(
        Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
        }),
      )
      .mockResolvedValueOnce(
        Response.json({ title: 'Não autenticado.' }, { status: 401 }),
      )
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-token' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(
        Response.json(sessionOf('Administrator', { loginIdentifier: 'admin', displayName: 'Admin SIPAT' })),
      )
      .mockResolvedValueOnce(
        Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] }),
      )
      .mockResolvedValueOnce(Response.json([]));
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();

    render(<App />);

    await user.type(await screen.findByLabelText('Login'), 'admin');
    await user.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('heading', { name: 'Visão geral' })).toBeVisible();
    expect(window.location.pathname).toBe('/admin/dashboard');
    expect(screen.getByRole('link', { name: 'Visão geral' })).toHaveAttribute('href', '/admin/dashboard');
    expect(screen.getByRole('link', { name: 'Conteúdos' })).toHaveAttribute('href', '/admin/treinamentos');
    expect(screen.queryByRole('link', { name: 'Trilhas e vídeos' })).not.toBeInTheDocument();
    // the page's own calls, plus the units for the switch at the top, where each person is and the lists of the company
    // (the overview by unit), who each training is for, and the company's certificates (the Certificado column of the table)
    // and its prize draws (the menu and the top of the overview)
    await waitFor(() => expect(fetchMock.mock.calls.slice(5).map(([url]) => url).sort()).toEqual([
      '/api/admin/capabilities', '/api/admin/draws', '/api/admin/draws', '/api/admin/learning/certificates', '/api/admin/learning/participation?table=true', '/api/admin/registry', '/api/admin/sipat-plans',
      '/api/admin/users/participants/profiles', '/api/admin/users/participants?offset=0&limit=1000',
    ]));
  });

  it('shows the learner portal without the administration sidebar for participants', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(
        Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
        }),
      )
      .mockResolvedValueOnce(
        Response.json({ title: 'Não autenticado.' }, { status: 401 }),
      )
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-token' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(
        Response.json(sessionOf('Collaborator', { loginIdentifier: 'participant', displayName: 'Maria Participante' })),
      )
      // the person's own picture, by the greeting
      .mockResolvedValueOnce(Response.json({ picture: null }))
      // the participant's home, in one answer, and what shows over it: the place in the ranking and the draws
      .mockResolvedValueOnce(Response.json({ tracks: [], experiences: [] }))
      .mockResolvedValueOnce(Response.json({ visible: false }))
      .mockResolvedValueOnce(Response.json([]));
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();

    render(<App />);

    await user.type(await screen.findByLabelText('Login'), 'participant');
    await user.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('heading', {
      name: 'Você ainda não tem um treinamento disponível',
    })).toBeVisible();
    expect(screen.queryByRole('navigation', { name: 'Navegação principal' }))
      .not.toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Seções da área do aluno' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Meus treinamentos' })).toHaveAttribute('href', '/learning');
    expect(screen.queryByText('Fórum')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Sair' })).toBeVisible();
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(9));
  });

  it('shows assigned learning progress in the learner sidebar', async () => {
    let signedIn = false;
    const track = {
      id: 'track-1',
      sipatEventId: 'sipat-1',
      title: 'Segurança no trabalho',
      description: null,
      revisionNumber: 1,
      lessonCount: 2,
      completedLessonCount: 1,
      progressPercentage: 50,
    };
    const lesson = {
      id: 'lesson-1',
      title: 'Identificação de riscos',
      description: null,
      position: 1,
      durationMilliseconds: 5000,
      lastPlaybackPositionMilliseconds: 0,
      watchedPercentage: 0,
      isCompleted: false,
      completedAt: null,
    };
    vi.stubGlobal('fetch', vi.fn(async (input: string) => {
      if (input === '/api/tenant/branding') {
        return Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
        });
      }
      if (input === '/api/identity/session') {
        return signedIn
          ? Response.json(sessionOf('Collaborator', { id: 'participant-1', loginIdentifier: 'participant', displayName: 'Maria' }))
          : Response.json({ title: 'Não autenticado.' }, { status: 401 });
      }
      if (input === '/api/identity/antiforgery') return Response.json({ requestToken: 'csrf-token' });
      if (input === '/api/identity/login') {
        signedIn = true;
        return new Response(null, { status: 204 });
      }
      if (input === '/api/learning/home') return Response.json({ tracks: [track], experiences: [{ track, lessons: [lesson] }] });
      if (input === '/api/learning/tracks') return Response.json([track]);
      if (input === '/api/learning/tracks/track-1') return Response.json({ track, lessons: [lesson] });
      if (input.endsWith('/playback')) {
        return Response.json({ title: 'Vídeo indisponível.' }, { status: 503 });
      }
      throw new Error(`Unexpected request: ${input}`);
    }));
    const user = userEvent.setup();

    render(<App />);

    await user.type(await screen.findByLabelText('Login'), 'participant');
    await user.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('heading', { name: 'Meus treinamentos' })).toBeVisible();
    const sidebar = screen.getByRole('complementary', { name: 'Área do aluno' });
    expect(await within(sidebar).findByText('50% concluído')).toBeVisible();
    expect(within(sidebar).getByText('0 de 1 treinamento')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Meus treinamentos' })).toHaveAttribute('aria-current', 'page');
  });
});
