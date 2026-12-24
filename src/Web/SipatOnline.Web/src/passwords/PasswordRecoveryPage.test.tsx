import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { whole } from '@/test/whole';
import { linkOf } from './NewPasswordForm';
import PasswordRecoveryPage from './PasswordRecoveryPage';

afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

/** The server of these pages: what was sent, and what the new password answers. */
function server(answerNew: () => Response = () => new Response(null, { status: 204 })) {
  const sent: { url: string; body: unknown }[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    if (url === '/api/identity/antiforgery') return Response.json({ requestToken: 't' });
    sent.push({ url, body: init?.body ? JSON.parse(init.body as string) : null });
    if (url === '/api/identity/password/forgot') return new Response(null, { status: 204 });
    if (url === '/api/identity/password/new') return answerNew();
    throw new Error(`Unexpected request: ${url}`);
  }));
  return sent;
}

const open = (entry: string | { pathname: string; state: unknown }) =>
  render(<MemoryRouter initialEntries={[entry]}><PasswordRecoveryPage company="Aurora" /></MemoryRouter>);

describe('forgot password', () => {
  it('asks with the login that came from the login page and says both ways back in', async () => {
    const sent = server();
    open({ pathname: '/esqueci-senha', state: { login: 'Mat-001' } });
    expect(screen.getByLabelText('Login')).toHaveValue('Mat-001');
    await userEvent.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByRole('heading', { name: 'Pedido recebido' })).toBeVisible();
    expect(screen.getByText(/Ele vale por 30 minutos/)).toBeVisible();
    expect(screen.getByText(whole(/Peça a senha nova ao administrador da Aurora/))).toBeVisible();
    expect(sent).toEqual([{ url: '/api/identity/password/forgot', body: { loginIdentifier: 'Mat-001' } }]);
    expect(screen.getByRole('link', { name: 'Voltar para o login' })).toHaveAttribute('href', '/login');
  });

  it('does not ask without a login', () => {
    server();
    open('/esqueci-senha');
    expect(screen.getByRole('button', { name: 'Continuar' })).toBeDisabled();
  });
});

describe('new password', () => {
  it('reads the account and the key after the #', () => {
    expect(linkOf('#u=abc&k=a%2Bb%2F%3D')).toEqual({ user: 'abc', key: 'a+b/=' });
    expect(linkOf('#u=abc')).toBeNull();
    expect(linkOf('')).toBeNull();
  });

  it('saves the password with the key of the link and sends the person to the login', async () => {
    const sent = server();
    open('/nova-senha#u=abc&k=a%2Bb');
    const save = screen.getByRole('button', { name: 'Salvar senha' });
    await userEvent.type(screen.getByLabelText(/Senha nova/), '12345');
    expect(save).toBeDisabled();
    await userEvent.type(screen.getByLabelText(/Senha nova/), '6');
    await userEvent.click(save);
    expect(await screen.findByRole('heading', { name: 'Senha trocada' })).toBeVisible();
    expect(sent).toEqual([{ url: '/api/identity/password/new', body: { userId: 'abc', key: 'a+b', newPassword: '123456' } }]);
    expect(screen.getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login');
  });

  it('a link used already says so and offers another', async () => {
    server(() => new Response(JSON.stringify({ code: 'identity.password.link_spent', detail: 'Este link já foi usado ou venceu. Peça outro.' }), { status: 400, headers: { 'Content-Type': 'application/problem+json' } }));
    open('/nova-senha#u=abc&k=velha');
    await userEvent.type(screen.getByLabelText(/Senha nova/), '123456');
    await userEvent.click(screen.getByRole('button', { name: 'Salvar senha' }));
    expect(await screen.findByRole('heading', { name: 'Este link não vale mais' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Pedir outro link' })).toHaveAttribute('href', '/esqueci-senha');
  });

  it('an address without the key is a link that is not good', () => {
    server();
    open('/nova-senha');
    expect(screen.getByRole('heading', { name: 'Este link não vale mais' })).toBeVisible();
  });
});
