import { describe, expect, it, vi } from 'vitest';
import { getSession, signIn, saveLearningPosition } from './index';
import { prepareApiTests } from '@/test/apiScene';

prepareApiTests();

describe('API client', () => {
  it('acquires antiforgery token and sends it with credentialed login', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-value' }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);

    await signIn('matricula-123', 'SenhaSegura123');

    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(fetchMock.mock.calls[0][0]).toBe('/api/identity/antiforgery');
    expect(fetchMock.mock.calls[0][1]).toMatchObject({ credentials: 'include' });
    expect(fetchMock.mock.calls[1][0]).toBe('/api/identity/login');
    const requestOptions = fetchMock.mock.calls[1][1] as RequestInit;
    expect(requestOptions.credentials).toBe('include');
    expect(new Headers(requestOptions.headers).get('X-CSRF-TOKEN')).toBe('csrf-value');
    expect(requestOptions.body).toBe(
      JSON.stringify({ loginIdentifier: 'matricula-123', password: 'SenhaSegura123' }),
    );
  });

  it('reuses one antiforgery token across the participant saves', async () => {
    const progress = { lessonId: 'l1' };
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-1' }))
      .mockImplementation(async () => Response.json(progress));
    vi.stubGlobal('fetch', fetchMock);

    await saveLearningPosition('t1', 'l1', 1000);
    await saveLearningPosition('t1', 'l1', 11000);
    await saveLearningPosition('t1', 'l1', 21000);

    expect(fetchMock.mock.calls.filter(([url]) => url === '/api/identity/antiforgery')).toHaveLength(1);
    const saves = fetchMock.mock.calls.filter(([url]) => url === '/api/learning/tracks/t1/lessons/l1/position');
    expect(saves).toHaveLength(3);
    for (const [, init] of saves) expect(new Headers(init.headers).get('X-CSRF-TOKEN')).toBe('csrf-1');
  });

  it('fetches a fresh token and sends once more when the server rejects the cached one', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'stale' }))
      .mockResolvedValueOnce(Response.json({ title: 'Token antifalsificação inválido.' }, { status: 400 }))
      .mockResolvedValueOnce(Response.json({ requestToken: 'fresh' }))
      .mockResolvedValueOnce(Response.json({ lessonId: 'l1' }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(saveLearningPosition('t1', 'l1', 1000)).resolves.toEqual({ lessonId: 'l1' });

    const saves = fetchMock.mock.calls.filter(([url]) => url === '/api/learning/tracks/t1/lessons/l1/position');
    expect(saves).toHaveLength(2);
    expect(new Headers(saves[0][1].headers).get('X-CSRF-TOKEN')).toBe('stale');
    expect(new Headers(saves[1][1].headers).get('X-CSRF-TOKEN')).toBe('fresh');
  });

  it('does not retry an ordinary validation error', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json({ title: 'learning.invalid_position' }, { status: 400 }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(saveLearningPosition('t1', 'l1', -1)).rejects.toBeTruthy();
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it('treats an unauthenticated session as an empty session', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValueOnce(
        Response.json({ title: 'Não autenticado.' }, { status: 401 }),
      ),
    );

    await expect(getSession()).resolves.toBeNull();
  });
});
