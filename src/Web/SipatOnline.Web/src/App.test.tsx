import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from './App';
import { configureCompanyAdministration, type CompanyLevel } from './api';
import { participationTable } from './test/participationTable';
import { sessionOf } from './testSession';

// the chat asks the server for its own state on every page; these tests count and order the portal's own calls
vi.mock('./chat/ChatWidget', () => ({ ChatWidget: () => null }));
vi.mock('./comments/CommentsBadge', () => ({ CommentsBadge: () => null, commentsChanged: 'sipat:comments-changed' }));
vi.mock('./chat/help/SupportBadge', () => ({ SupportBadge: () => null, supportChanged: 'sipat:support-changed' }));
vi.mock('./signup/SignupBadge', () => ({ SignupBadge: () => null }));
vi.mock('./entries/EntriesBadge', () => ({ EntriesBadge: () => null }));
vi.mock('./signup/SignupWay', () => ({ SignupWay: () => null }));

beforeEach(() => {
  configureCompanyAdministration(null);
  sessionStorage.clear();
  window.history.pushState({}, '', '/login');
});

afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

/** What a page that is not theirs says to each of them. */
const closed = (level: CompanyLevel) => (level === 'Coordinator' ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado');

describe('tenant portal', () => {
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('restricts identity settings for a %s account', async (level) => {
    window.history.pushState({}, '', '/admin/appearance');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null, customDomain: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf(level));
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    if (level === 'Administrator') {
      // the page and the menu both load on demand: the first test of the file waits for them to be built
      expect(await screen.findByRole('heading', { name: 'Identidade visual' }, { timeout: 5000 })).toBeVisible();
      expect(await screen.findByRole('link', { name: 'Identidade visual' })).toBeVisible();
    } else {
      // a coordinator is told whose page it is, and both have the way back
      expect(await screen.findByRole('heading', { name: level === 'Coordinator' ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado' })).toBeVisible();
      expect(screen.getByRole('link', { name: 'Voltar' })).toHaveAttribute('href', level === 'Coordinator' ? '/admin/dashboard' : '/learning');
      expect(screen.queryByRole('link', { name: 'Identidade visual' })).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Salvar identidade visual' })).not.toBeInTheDocument();
    }
  });
  it('shows the company its plan medal beside the logo, with the plan on hover', async () => {
    window.history.pushState({}, '', '/admin/appearance');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null, customDomain: null,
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
  describe('for who coordinates a unit', () => {
    const units = (...names: string[]) => ({
      units: names.map(name => ({ id: name.slice(0, 4).toLowerCase(), name, isActive: true, peopleCount: 300 })), sectors: [], people: 300 * names.length, unplaced: 0,
      rules: { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false },
    });
    const open = (path: string, session: unknown, registry = units('Vila Velha')) => {
      window.history.pushState({}, '', path);
      vi.stubGlobal('fetch', vi.fn(async (url: string) => {
        if (url === '/api/tenant/branding') return Response.json({
          tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
          logoReference: null, customDomain: null,
        });
        if (url === '/api/identity/session') return Response.json(session);
        if (url === '/api/admin/registry') return Response.json(registry);
        if (url.startsWith('/api/admin/users/participants?')) return Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] });
        if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable());
        if (url === '/api/admin/learning/tracks') return Response.json([]);
        throw new Error(`Unexpected request: ${url}`);
      }));
      render(<App />);
    };

    it('opens on the overview, with the menu of the unit and the unit fixed at the top', async () => {
      open('/', sessionOf('Coordinator', { id: 'rita', displayName: 'Rita' }));
      // the first to load the page waits for it
      expect(await screen.findByRole('heading', { name: 'Visão geral' }, { timeout: 10_000 })).toBeVisible();
      expect(window.location.pathname).toBe('/admin/dashboard');
      const menu = screen.getByRole('complementary', { name: 'Navegação principal' });
      expect(within(menu).getByText('GESTÃO DA UNIDADE')).toBeVisible();
      const links = within(menu).getAllByRole('link').filter(link => link.classList.contains('sidebar-link')).map(link => link.textContent);
      expect(links).toEqual(['Visão geral', 'Conteúdos', 'Colaboradores', 'Certificados', 'Autocadastro', 'Comentários', 'Ranking dos jogos', 'Meus treinamentos']);
      expect(await within(menu).findByRole('group', { name: 'Sua unidade: Vila Velha' })).toBeVisible();
      expect(within(menu).queryByRole('button', { name: /Vendo|Suas unidades/ })).not.toBeInTheDocument();
    });

    it('lets who coordinates two units choose among them, and only them', async () => {
      open('/admin/dashboard', sessionOf('Coordinator', { coordinates: [{ id: 'vila', name: 'Vila Velha' }, { id: 'serr', name: 'Serra' }] }), units('Vila Velha', 'Serra'));
      const menu = await screen.findByRole('complementary', { name: 'Navegação principal' });
      expect(within(menu).getByText('GESTÃO DAS UNIDADES')).toBeVisible();
      await userEvent.setup().click(await within(menu).findByRole('button', { name: 'Suas unidades: As minhas unidades' }));
      const options = (await screen.findAllByRole('menuitem')).map(item => item.textContent);
      expect(options).toEqual(['As minhas unidades600', 'Vila Velha300', 'Serra300', 'Setores das unidades']);
    });

    it.each(['/admin/administracao', '/admin/videos', '/admin/plano', '/admin/certificate'])('keeps %s to the administrator', async (path) => {
      open(path, sessionOf('Coordinator'));
      expect(await screen.findByRole('heading', { name: 'Esta página é do administrador da empresa' })).toBeVisible();
      expect(screen.getByRole('link', { name: 'Voltar' })).toHaveAttribute('href', '/admin/dashboard');
    });

    it('takes them to the sectors of their unit, and to nothing of the lists of the company', async () => {
      open('/admin/dashboard', sessionOf('Coordinator'));
      const menu = await screen.findByRole('complementary', { name: 'Navegação principal' });
      await userEvent.setup().click(await within(menu).findByRole('link', { name: 'Setores de Vila Velha' }));
      expect(await screen.findByRole('heading', { name: 'Setores', level: 1 }, { timeout: 10_000 })).toBeVisible();
      expect(await screen.findByLabelText('Novo setor em Vila Velha')).toBeVisible();
      expect(screen.queryByLabelText('Nova unidade')).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: /Ações de Vila Velha|quem coordena/ })).not.toBeInTheDocument();
    });

    it('shows the menu of a unit delegated while the person is inside, without signing in again', async () => {
      let session = sessionOf('Collaborator');
      let now = Date.now();
      vi.spyOn(Date, 'now').mockImplementation(() => now);
      window.history.pushState({}, '', '/learning');
      vi.stubGlobal('fetch', vi.fn(async (url: string) => {
        if (url === '/api/tenant/branding') return Response.json({
          tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
          logoReference: null, customDomain: null,
        });
        if (url === '/api/identity/session') return Response.json(session);
        if (url === '/api/admin/registry') return Response.json(units('Vila Velha'));
        if (url === '/api/learning/certificates') return Response.json([]);
        throw new Error(`Unexpected request: ${url}`);
      }));
      render(<App />);
      const sidebar = await screen.findByRole('complementary', { name: 'Área do aluno' });
      session = sessionOf('Coordinator');
      const user = userEvent.setup();
      // read a moment ago: it is not asked again at every page
      const certificates = within(sidebar).getByRole('link', { name: 'Meus certificados' });
      await user.click(certificates);
      await waitFor(() => expect(certificates).toHaveAttribute('aria-current', 'page'), { timeout: 10_000 });
      expect(screen.getByRole('complementary', { name: 'Área do aluno' })).toBeVisible();
      now += 6 * 60_000;
      await user.click(screen.getByRole('link', { name: 'Meus treinamentos' }));
      expect(await screen.findByText('GESTÃO DA UNIDADE', {}, { timeout: 10_000 })).toBeInTheDocument();
    });
  });

  it('has the page that says who takes care of the company for its administrator, and not for a collaborator', async () => {
    window.history.pushState({}, '', '/admin/administracao');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null, customDomain: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf('Administrator'));
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    expect(await screen.findByRole('heading', { name: 'Administração' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Administração' })).toHaveAttribute('href', '/admin/administracao');
  });

  it('opens the selected company for the owner while preserving the platform session and explicit exit', async () => {
    window.history.pushState({}, '', '/admin/dashboard?companyId=company-1');
    const requests: { url: string; company: string | null }[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      const company = new Headers(init?.headers).get('X-Sipat-Company');
      requests.push({ url, company });
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: company ? 'acme' : 'platform', tenantName: company ? 'Acme' : 'SIPAT Online',
        primaryColor: '#123456', secondaryColor: '#FFFFFF', logoReference: null, customDomain: null,
      });
      if (url === '/api/platform/identity/session') return Response.json(sessionOf('Operation', { id: 'owner', loginIdentifier: 'owner', displayName: 'Owner' }));
      if (url.startsWith('/api/admin/users/participants?')) return Response.json({
        offset: 0, limit: 100, totalCount: 0, items: [],
      });
      if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable());
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    expect(await screen.findByRole('heading', { name: 'Visão geral' })).toBeVisible();
    expect(screen.getByRole('status', { name: 'Modo de administração da empresa' }))
      .toHaveTextContent('Modo operador · Administrando Acme');
    expect(screen.getByRole('link', { name: 'Identidade visual' })).toHaveAttribute('href', '/admin/appearance');
    expect(screen.getByRole('link', { name: 'Voltar à plataforma' })).toHaveAttribute('href', '/platform');
    expect(screen.queryByRole('link', { name: 'Trilhas e vídeos' })).not.toBeInTheDocument();
    const companyNavigation = screen.getByRole('complementary', { name: 'Navegação principal' });
    expect(within(companyNavigation).getByText('GESTÃO DA EMPRESA')).toBeVisible();
    expect(within(companyNavigation).queryByRole('link', { name: 'Usuários' })).not.toBeInTheDocument();
    expect(within(companyNavigation).queryByRole('link', { name: 'Empresas' })).not.toBeInTheDocument();
    expect(sessionStorage.getItem('sipat-company-administration')).toBe('company-1');
    expect(requests).toContainEqual({ url: '/api/platform/identity/session', company: null });
    // the dashboard asks for its numbers after the heading is on screen
    await waitFor(() => expect(requests.filter(request => request.url.startsWith('/api/admin/')))
      .toEqual(expect.arrayContaining([
        { url: '/api/admin/learning/participation?table=true', company: 'company-1' },
        { url: '/api/admin/users/participants?offset=0&limit=1000', company: 'company-1' },
      ])));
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
        primaryColor: '#123456', secondaryColor: '#FFFFFF', customDomain: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf('Collaborator', { id: 'participant', loginIdentifier: 'participant', displayName: 'Maria' }));
      if (url === '/api/learning/tracks' || url === '/api/learning/certificates') return Response.json([]);
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    const sidebar = await screen.findByRole('complementary', { name: 'Área do aluno' });
    const courses = within(sidebar).getByRole('link', { name: 'Meus treinamentos' });
    const certificates = within(sidebar).getByRole('link', { name: 'Meus certificados' });
    expect(courses).toHaveClass('learner-sidebar-link');
    expect(certificates).toHaveClass('learner-sidebar-link');
    expect(coursesActive ? courses : certificates).toHaveClass('active');
    expect(coursesActive ? certificates : courses).not.toHaveClass('active');
    expect(coursesActive ? courses : certificates).toHaveAttribute('aria-current', 'page');
    expect(coursesActive ? certificates : courses).not.toHaveAttribute('aria-current');
    expect(within(sidebar).getByRole('img', { name: 'SIPAT Online' })).toHaveAttribute('src', '/favicon.svg');
  });
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('keeps the company video quality screen away from a platform %s account', async (level) => {
    window.history.pushState({}, '', '/platform/companies/c1/qualidade');
    const fetch = vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'platform', tenantName: 'SIPAT Online', logoReference: null, primaryColor: '#123456', secondaryColor: '#FFFFFF', customDomain: null,
      });
      if (url === '/api/platform/identity/session') return Response.json(sessionOf(level));
      return Response.json({});
    });
    vi.stubGlobal('fetch', fetch);
    render(<App />);

    expect(await screen.findByRole('heading', { name: closed(level) })).toBeVisible();
    expect(fetch.mock.calls.some(([url]) => String(url).includes('playback-quality'))).toBe(false);
    expect(screen.queryByRole('heading', { name: /Monitor de Desempenho/ })).not.toBeInTheDocument();
  });
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('keeps the company comparison screen away from a platform %s account', async (level) => {
    window.history.pushState({}, '', '/platform/qualidade');
    const fetch = vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'platform', tenantName: 'SIPAT Online', logoReference: null, primaryColor: '#123456', secondaryColor: '#FFFFFF', customDomain: null,
      });
      if (url === '/api/platform/identity/session') return Response.json(sessionOf(level));
      return Response.json({});
    });
    vi.stubGlobal('fetch', fetch);
    render(<App />);

    expect(await screen.findByRole('heading', { name: closed(level) })).toBeVisible();
    expect(fetch.mock.calls.some(([url]) => String(url).includes('playback-quality'))).toBe(false);
    expect(screen.queryByRole('heading', { name: 'Monitor de Desempenho' })).not.toBeInTheDocument();
  });
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('denies the operational editor to a %s account', async (level) => {
    window.history.pushState({}, '', '/platform/courses/course-1/edit');
    const fetch = vi.fn()
      .mockResolvedValueOnce(Response.json({
        tenantKey: 'acme', tenantName: 'Acme', logoReference: null,
        primaryColor: '#123456', secondaryColor: '#FFFFFF', customDomain: null,
      }))
      .mockResolvedValueOnce(Response.json(sessionOf(level)));
    vi.stubGlobal('fetch', fetch);
    render(<App />);
    expect(await screen.findByRole('heading', { name: closed(level) })).toBeVisible();
    // whoever administrates also asks for the company's capabilities and its prize draws (the menu shows the draw only
    // where it is on), which may land just after the heading
    await waitFor(() => expect(fetch).toHaveBeenCalledTimes(level === 'Collaborator' ? 2 : 4));
    expect(screen.queryByRole('navigation', { name: 'Etapas do assunto' })).not.toBeInTheDocument();
  });

  it('opens the sign-in page directly from the root when unauthenticated', async () => {
    window.history.pushState({}, '', '/');
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
          customDomain: null,
        }))
        .mockResolvedValueOnce(Response.json({ title: 'Não autenticado.' }, { status: 401 })),
    );
    render(<App />);

    expect(await screen.findByRole('heading', { name: 'Entre no seu treinamento' })).toBeVisible();
    expect(window.location.pathname).toBe('/login');
  });

  it('opens the appropriate portal from the root when already authenticated', async () => {
    window.history.pushState({}, '', '/');
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
          customDomain: null,
        }))
        .mockResolvedValueOnce(Response.json(sessionOf('Administrator', { displayName: 'Admin SIPAT' })))
        .mockResolvedValueOnce(Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] }))
        .mockResolvedValueOnce(Response.json([])),
    );

    render(<App />);

    expect(await screen.findByRole('heading', { name: 'Visão geral' })).toBeVisible();
    expect(window.location.pathname).toBe('/admin/dashboard');
  });

  it('loads the tenant brand and presents the company sign-in', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(
          Response.json({
            tenantKey: 'acme',
            tenantName: 'Acme Segurança',
            logoReference: null,
            primaryColor: '#123456',
            secondaryColor: '#FFFFFF',
            customDomain: null,
          }),
        )
        .mockResolvedValueOnce(
          Response.json({ title: 'Não autenticado.' }, { status: 401 }),
        ),
    );

    render(<App />);

    expect(await screen.findByRole('heading', { name: 'Entre no seu treinamento' })).toBeVisible();
    expect(screen.getByRole('region', { name: 'Acesso ao portal da empresa' })).toBeVisible();
    expect(screen.queryByText('Pequenos passos. Rotinas mais seguras.')).not.toBeInTheDocument();
    expect(screen.getByText('Acme Segurança')).toBeVisible();
    expect(screen.getByLabelText('Login')).toHaveAttribute('placeholder', 'Digite seu login');
    expect(screen.getByLabelText('Senha')).toHaveAttribute('placeholder', 'Digite sua senha');
  });

  it('toggles password visibility without changing the entered value', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(Response.json({
          tenantKey: 'acme',
          tenantName: 'Acme Segurança',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
          customDomain: null,
        }))
        .mockResolvedValueOnce(Response.json({ title: 'Não autenticado.' }, { status: 401 })),
    );
    const user = userEvent.setup();
    render(<App />);

    const password = await screen.findByLabelText('Senha');
    await user.type(password, 'Segredo123');
    expect(password).toHaveAttribute('type', 'password');

    await user.click(screen.getByRole('button', { name: 'Mostrar senha' }));
    expect(password).toHaveAttribute('type', 'text');
    expect(password).toHaveValue('Segredo123');
    expect(screen.getByRole('button', { name: 'Ocultar senha' })).toHaveAttribute('aria-pressed', 'true');

    await user.click(screen.getByRole('button', { name: 'Ocultar senha' }));
    expect(password).toHaveAttribute('type', 'password');
    expect(password).toHaveValue('Segredo123');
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
          customDomain: null,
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
      '/api/admin/capabilities', '/api/admin/draws', '/api/admin/draws', '/api/admin/learning/certificates', '/api/admin/learning/participation?table=true', '/api/admin/registry', '/api/admin/registry', '/api/admin/sipat-plans',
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
          customDomain: null,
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
      // the participant's home, in one answer, with their place in the ranking and their draws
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
          customDomain: null,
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

  it('routes platform operators to the company list', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(
        Response.json({
          tenantKey: 'platform',
          tenantName: 'SIPAT Online',
          logoReference: null,
          primaryColor: '#123456',
          secondaryColor: '#FFFFFF',
          customDomain: null,
        }),
      )
      .mockResolvedValueOnce(
        Response.json({ title: 'Não autenticado.' }, { status: 401 }),
      )
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-token' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(
        Response.json(sessionOf('Operation', { loginIdentifier: 'operator', displayName: 'Operador' })),
      )
      .mockResolvedValueOnce(Response.json([]))
      .mockResolvedValueOnce(Response.json([]));
    vi.stubGlobal('fetch', fetchMock);
    const user = userEvent.setup();

    render(<App />);

    expect(await screen.findByRole('heading', { name: 'Acesse a plataforma' })).toBeVisible();
    const platformLogin = screen.getByRole('region', { name: 'Acesso à plataforma' });
    expect(platformLogin).toBeVisible();
    expect(platformLogin.querySelector('.login-brand-panel')).toHaveClass('has-banner');
    expect(platformLogin.querySelector('.login-brand-panel')).toHaveStyle({
      '--login-banner': 'url("/platform-login-banner.jpg")',
    });
    expect(screen.getByText('Acesso exclusivo para a equipe de operação.')).toBeVisible();
    await user.type(screen.getByLabelText('Login'), 'operator');
    await user.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('heading', { name: 'Empresas' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Nova empresa' })).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Cadastrar empresa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Painel' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Usuários' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Conteúdos' })).toHaveAttribute('href', '/platform/courses');
    expect(screen.getByRole('link', { name: 'Biblioteca de vídeos' })).toHaveAttribute('href', '/platform/videos');
    expect(screen.getByRole('link', { name: 'Monitor de Desempenho' })).toHaveAttribute('href', '/platform/qualidade');
    await waitFor(() => {
      expect(fetchMock).toHaveBeenCalledWith(
        '/api/platform/dashboard',
        expect.objectContaining({ credentials: 'include' }),
      );
    });
  });
});

describe('portal of a company whose SIPAT is over', () => {
  const branding = { tenantKey: 'aurora', tenantName: 'Aurora', primaryColor: '#123456', secondaryColor: '#FFFFFF', logoReference: null, customDomain: null };
  const refused = () => new Response(JSON.stringify({ code: 'sipat.company_closed', accessUntil: '2027-01-15', company: 'Aurora' }), { status: 403, headers: { 'Content-Type': 'application/problem+json' } });

  it('an old session at the start shows the closed screen, and Sair ends it', async () => {
    window.history.pushState({}, '', '/learning');
    const calls: string[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      calls.push(`${init?.method ?? 'GET'} ${url}`);
      if (url === '/api/tenant/branding') return Response.json(branding);
      if (url === '/api/identity/session') return refused();
      if (url === '/api/identity/antiforgery') return Response.json({ requestToken: 't' });
      if (url === '/api/identity/logout') return new Response(null, { status: 204 });
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    expect(await screen.findByText('A SIPAT da Aurora terminou em 15/01/2027.')).toBeVisible();
    await userEvent.setup().click(screen.getByRole('button', { name: 'Sair' }));
    await waitFor(() => expect(calls).toContain('POST /api/identity/logout'));
  });

  it('a collaborator who signs in after the end gets their certificates, and none of the trainings', async () => {
    window.history.pushState({}, '', '/learning');
    const calls: string[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      calls.push(url);
      if (url === '/api/tenant/branding') return Response.json(branding);
      if (url === '/api/identity/session') return Response.json({ ...sessionOf('Collaborator'), closedUntil: '2027-01-15' });
      if (url === '/api/learning/certificates') return Response.json([{ sipatEventId: 's1', eventTitle: 'SIPAT 2027', totalCourses: 5, completedCourses: 5, isEligible: true, hasCompanyLogo: false,
        certificate: { id: 'c1', participantName: 'Ana Souza', companyName: 'Aurora', issuedAt: '2027-01-10T12:00:00Z', isDemonstration: false } }]);
      return refused();
    }));
    render(<App />);
    expect(await screen.findByText('A SIPAT da Aurora terminou em 15/01/2027.')).toBeVisible();
    expect(await screen.findByRole('link', { name: 'Baixar' })).toHaveAttribute('href', '/api/learning/certificates/c1/pdf');
    expect(calls.filter(url => url.startsWith('/api/learning/') && url !== '/api/learning/certificates')).toEqual([]);
  });

  it('a refused plan read is not read again by its own refusal', async () => {
    window.history.pushState({}, '', '/admin/dashboard');
    let reads = 0;
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json(branding);
      if (url === '/api/identity/session') return Response.json(sessionOf('Administrator'));
      if (url === '/api/admin/capabilities') { reads += 1; return refused(); }
      return Response.json([]);
    }));
    render(<App />);
    await waitFor(() => expect(reads).toBeGreaterThan(0));
    await new Promise(done => setTimeout(done, 300));
    expect(reads).toBeLessThanOrEqual(1);
  });
});
