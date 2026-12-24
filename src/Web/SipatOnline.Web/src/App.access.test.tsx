import { describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import App from './App';
import type { CompanyLevel } from './api';
import { sessionOf } from './test/testSession';
import { closed, prepareAppTests } from '@/test/appScene';

vi.mock('./chat/ChatWidget', async () => (await import('@/test/appDoubles')).chatWidget());
vi.mock('./comments/desk/CommentsBadge', async () => (await import('@/test/appDoubles')).commentsBadge());
vi.mock('./chat/help/SupportBadge', async () => (await import('@/test/appDoubles')).supportBadge());
vi.mock('./signup/desk/SignupBadge', async () => (await import('@/test/appDoubles')).signupBadge());
vi.mock('./entries/EntriesBadge', async () => (await import('@/test/appDoubles')).entriesBadge());
vi.mock('./signup/SignupWay', async () => (await import('@/test/appDoubles')).signupWay());

prepareAppTests();

describe('tenant portal', () => {
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('restricts identity settings for a %s account', async (level) => {
    window.history.pushState({}, '', '/admin/appearance');
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'acme', tenantName: 'Acme', primaryColor: '#123456', secondaryColor: '#FFFFFF',
        logoReference: null,
      });
      if (url === '/api/identity/session') return Response.json(sessionOf(level));
      throw new Error(`Unexpected request: ${url}`);
    }));
    render(<App />);
    if (level === 'Administrator') {
      // the page and the menu both load on demand: the first test of the file waits for them to be built
      expect(await screen.findByRole('heading', { name: 'Identidade visual' })).toBeVisible();
      expect(await screen.findByRole('link', { name: 'Identidade visual' })).toBeVisible();
    } else {
      // a coordinator is told whose page it is, and both have the way back
      expect(await screen.findByRole('heading', { name: level === 'Coordinator' ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado' })).toBeVisible();
      expect(screen.getByRole('link', { name: 'Voltar' })).toHaveAttribute('href', level === 'Coordinator' ? '/admin/dashboard' : '/learning');
      expect(screen.queryByRole('link', { name: 'Identidade visual' })).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Salvar identidade visual' })).not.toBeInTheDocument();
    }
  });
  it.each<CompanyLevel>(['Administrator', 'Coordinator', 'Collaborator'])('keeps the company video quality screen away from a platform %s account', async (level) => {
    window.history.pushState({}, '', '/platform/companies/c1/qualidade');
    const fetch = vi.fn(async (url: string) => {
      if (url === '/api/tenant/branding') return Response.json({
        tenantKey: 'platform', tenantName: 'SIPAT Online', logoReference: null, primaryColor: '#123456', secondaryColor: '#FFFFFF',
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
        tenantKey: 'platform', tenantName: 'SIPAT Online', logoReference: null, primaryColor: '#123456', secondaryColor: '#FFFFFF',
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
        primaryColor: '#123456', secondaryColor: '#FFFFFF',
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
});
