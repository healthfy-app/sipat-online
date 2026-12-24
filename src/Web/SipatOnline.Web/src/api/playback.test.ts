import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  forgetAntiforgeryToken, saveLearningPosition, primeAntiforgeryToken, sendPlaybackQuality,
  recordLearningPlaybackRange,
} from './index';
import { prepareApiTests } from '@/test/apiScene';

prepareApiTests();

describe('API client', () => {
  it('sends the quality summary with keepalive and the cached token', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-q' }))
      .mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    await primeAntiforgeryToken();
    const summary = { id: 's1' } as never;
    await sendPlaybackQuality('track-1', summary);
    await sendPlaybackQuality('track-1', summary);
    const tokenCalls = fetchMock.mock.calls.filter(c => c[0] === '/api/identity/antiforgery');
    expect(tokenCalls).toHaveLength(1);
    const posts = fetchMock.mock.calls.filter(c => c[0] === '/api/learning/tracks/track-1/playback-quality');
    expect(posts).toHaveLength(2);
    for (const [, init] of posts) {
      expect(init.keepalive).toBe(true);
      expect(init.method).toBe('POST');
      expect(new Headers(init.headers).get('X-CSRF-TOKEN')).toBe('csrf-q');
    }
  });

  it('drops the cached token after a rejected quality send so the next one fetches a fresh token', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'old' }))
      .mockResolvedValueOnce(new Response(null, { status: 400 }))
      .mockResolvedValueOnce(Response.json({ requestToken: 'fresh' }))
      .mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    await primeAntiforgeryToken();
    const summary = { id: 's1' } as never;
    await expect(sendPlaybackQuality('track-1', summary)).resolves.toBeUndefined();
    await sendPlaybackQuality('track-1', summary);
    const posts = fetchMock.mock.calls.filter(c => c[0] === '/api/learning/tracks/track-1/playback-quality');
    expect(posts).toHaveLength(2);
    expect(new Headers(posts[0][1].headers).get('X-CSRF-TOKEN')).toBe('old');
    expect(new Headers(posts[1][1].headers).get('X-CSRF-TOKEN')).toBe('fresh');
  });
});

describe('video progress saves', () => {
  afterEach(() => {
    forgetAntiforgeryToken();
    vi.unstubAllGlobals();
  });

  const progress = { lessonId: 'l1', lastPlaybackPositionMilliseconds: 1000 };

  it('fetch the antiforgery token once and reuse it while the video plays', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn().mockImplementation(async (path: string) =>
      path === '/api/identity/antiforgery' ? Response.json({ requestToken: 'csrf-1' }) : Response.json(progress));
    vi.stubGlobal('fetch', fetchMock);

    await saveLearningPosition('t1', 'l1', 1000);
    await saveLearningPosition('t1', 'l1', 2000);
    await recordLearningPlaybackRange('t1', 'l1', { sessionId: 's1', startMilliseconds: 0, endMilliseconds: 2000, positionMilliseconds: 2000 });

    const paths = fetchMock.mock.calls.map((call) => call[0]);
    expect(paths.filter((path) => path === '/api/identity/antiforgery')).toHaveLength(1);
    expect(paths).toHaveLength(4);
    for (const call of fetchMock.mock.calls.slice(1)) {
      expect(new Headers(call[1].headers).get('X-CSRF-TOKEN')).toBe('csrf-1');
    }
  });

  it('renew a rejected token and send the save once more', async () => {
    forgetAntiforgeryToken();
    let tokens = 0;
    let saves = 0;
    const fetchMock = vi.fn().mockImplementation(async (path: string) => {
      if (path === '/api/identity/antiforgery') return Response.json({ requestToken: `csrf-${++tokens}` });
      saves += 1;
      return saves === 1
        ? Response.json({ title: 'Token antifalsificação inválido.' }, { status: 400 })
        : Response.json(progress);
    });
    vi.stubGlobal('fetch', fetchMock);

    await expect(saveLearningPosition('t1', 'l1', 1000)).resolves.toEqual(progress);

    expect(saves).toBe(2);
    const lastSave = fetchMock.mock.calls.at(-1)!;
    expect(new Headers(lastSave[1].headers).get('X-CSRF-TOKEN')).toBe('csrf-2');
  });

  it('do not retry other rejections', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn().mockImplementation(async (path: string) =>
      path === '/api/identity/antiforgery'
        ? Response.json({ requestToken: 'csrf-1' })
        : Response.json({ title: 'O vídeo não foi encontrado.' }, { status: 400 }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(saveLearningPosition('t1', 'l1', 1000)).rejects.toThrow('O vídeo não foi encontrado.');
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });
});
