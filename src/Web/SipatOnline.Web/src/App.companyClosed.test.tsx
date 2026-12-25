import { describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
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

describe('portal of a company whose SIPAT is over', () => {
  const branding = { tenantKey: 'aurora', tenantName: 'Aurora', primaryColor: '#123456', secondaryColor: '#FFFFFF', logoReference: null };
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
