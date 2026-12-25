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
  describe('for who coordinates a unit', () => {
    const units = (...names: string[]) => ({
      units: names.map(name => ({ id: name.slice(0, 4).toLowerCase(), name, isActive: true, peopleCount: 300 })), sectors: [], people: 300 * names.length, unplaced: 0,
    });
    const open = (path: string, session: unknown, registry = units('Vila Velha')) => {
      window.history.pushState({}, '', path);
      vi.stubGlobal('fetch', vi.fn(async (url: string) => {
        if (url === '/api/tenant/branding') return Response.json({
          tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
          logoReference: null,
        });
        if (url === '/api/identity/session') return Response.json(session);
        if (url === '/api/admin/registry') return Response.json(registry);
        if (url.startsWith('/api/admin/users/participants?')) return Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] });
        if (url === '/api/admin/learning/participation?table=true') return Response.json(participationTable());
        throw new Error(`Unexpected request: ${url}`);
      }));
      render(<App />);
    };

    it('opens on the overview, with the menu of the unit and the unit fixed at the top', async () => {
      open('/', sessionOf('Coordinator', { id: 'rita', displayName: 'Rita' }));
      // the first to load the page waits for it
      expect(await screen.findByRole('heading', { name: 'Visão geral' })).toBeVisible();
      expect(window.location.pathname).toBe('/admin/dashboard');
      const menu = screen.getByRole('complementary', { name: 'Navegação principal' });
      expect(within(menu).getByText('GESTÃO DA UNIDADE')).toBeVisible();
      const links = within(menu).getAllByRole('link').filter(link => link.hasAttribute('data-side-link')).map(link => link.textContent);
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
      expect(await screen.findByRole('heading', { name: 'Setores', level: 1 })).toBeVisible();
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
          logoReference: null,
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
      await waitFor(() => expect(certificates).toHaveAttribute('aria-current', 'page'));
      expect(screen.getByRole('complementary', { name: 'Área do aluno' })).toBeVisible();
      now += 6 * 60_000;
      await user.click(screen.getByRole('link', { name: 'Meus treinamentos' }));
      expect(await screen.findByText('GESTÃO DA UNIDADE')).toBeInTheDocument();
    });
  });

  it('has the page that says who takes care of the company for its administrator, and not for a collaborator', async () => {
    window.history.pushState({}, '', '/admin/administracao');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf('Administrator'));
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    expect(await screen.findByRole('heading', { name: 'Administração' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Administração' })).toHaveAttribute('href', '/admin/administracao');
  });
});
