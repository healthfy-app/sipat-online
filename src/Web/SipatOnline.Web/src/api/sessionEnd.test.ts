import { afterEach, describe, expect, it, vi } from 'vitest';
import { sessionEnded } from './http';
import { getTenantBranding, signOut } from './session';

const unauthorized = () => new Response(null, { status: 401 });
const token = () => new Response(JSON.stringify({ token: 't', requestToken: 't' }), { status: 200 });

describe('a session that ran out', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('is said in words and on the window', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => unauthorized()));
    const ended = vi.fn();
    window.addEventListener(sessionEnded, ended);
    await expect(getTenantBranding()).rejects.toThrow('Sua sessão expirou. Entre de novo.');
    expect(ended).toHaveBeenCalled();
    window.removeEventListener(sessionEnded, ended);
  });

  it('lets "Sair" leave', async () => {
    vi.stubGlobal('fetch', vi.fn(async (path: string) => (path.includes('logout') ? unauthorized() : token())));
    await expect(signOut()).resolves.toBeUndefined();
  });
});
