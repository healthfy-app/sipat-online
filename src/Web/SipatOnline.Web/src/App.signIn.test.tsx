import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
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
});
