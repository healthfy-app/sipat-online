import { describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from './App';
import { participationTable } from './test/participationTable';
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
  it('opens the selected company for the owner while preserving the platform session and explicit exit', async () => {
    window.history.pushState({}, '', '/admin/dashboard?companyId=company-1');
    const requests: { url: string; company: string | null }[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      const company = new Headers(init?.headers).get('X-Sipat-Company');
      requests.push({ url, company });
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: company ? 'acme' : 'platform', tenantName: company ? 'Acme' : 'SIPAT Online',
        primaryColor: '#123456', secondaryColor: '#FFFFFF', logoReference: null,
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

  it('routes platform operators to the company list', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(
        Response.json({
          tenantKey: 'platform',
          tenantName: 'SIPAT Online',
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
    expect(platformLogin.querySelector('[data-banner]')).toBeInTheDocument();
    expect(platformLogin.querySelector('[data-banner]')).toHaveStyle({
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
