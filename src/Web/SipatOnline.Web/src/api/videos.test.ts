import { afterEach, describe, expect, it, vi } from 'vitest';
import { forgetAntiforgeryToken, uploadPlatformVideo, ApiError, createExternalPlatformVideo, isExtra, videoProvider } from './index';
import { prepareApiTests } from '@/test/apiScene';

prepareApiTests();

describe('external videos', () => {
  it('posts the provider link and reads an old payload without provider as a house video', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json({ id: 'v1', title: 'Dicas', provider: 'YouTube', externalId: 'dQw4w9WgXcQ' }, { status: 201 }));
    vi.stubGlobal('fetch', fetchMock);
    const data = { provider: 'YouTube' as const, url: 'https://youtu.be/dQw4w9WgXcQ', title: 'Dicas', durationMilliseconds: null };

    const video = await createExternalPlatformVideo(data);

    expect(fetchMock.mock.calls[1][0]).toBe('/api/platform/catalog/videos/external');
    expect(fetchMock.mock.calls[1][1].method).toBe('POST');
    expect(JSON.parse(fetchMock.mock.calls[1][1].body)).toEqual(data);
    expect(video.externalId).toBe('dQw4w9WgXcQ');
    expect(isExtra(video)).toBe(true);
    const old: { provider?: 'Sipat' } = {};
    expect(videoProvider(old)).toBe('Sipat');
    expect(isExtra(old)).toBe(false);
  });
});

describe('video upload', () => {
  const file = new File(['abc'], 'a.mp4', { type: 'video/mp4' });
  const direct = {
    mode: 'direct', videoId: 'vid-1', uploadUrl: 'https://bucket.r2.cloudflarestorage.com/x?sig=1',
    method: 'PUT', headers: { 'Content-Type': 'video/mp4' }, expiresAt: '2026-11-21T10:00:00Z', maxSizeBytes: 1000,
  };
  const video = { id: 'vid-1', title: 'Aula' };

  afterEach(() => {
    forgetAntiforgeryToken();
    vi.unstubAllGlobals();
  });

  it('uploads straight to storage when the API offers a direct upload', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json(direct))
      .mockResolvedValueOnce(new Response(null, { status: 200 }))
      .mockResolvedValueOnce(Response.json(video, { status: 201 }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(uploadPlatformVideo('Aula', 1234, file)).resolves.toEqual(video);

    expect(fetchMock.mock.calls[0][0]).toBe('/api/identity/antiforgery');
    expect(fetchMock.mock.calls[1][0]).toBe('/api/platform/catalog/videos/uploads');
    expect(JSON.parse(fetchMock.mock.calls[1][1].body)).toEqual({ contentType: 'video/mp4', sizeBytes: 3 });
    const [putUrl, putInit] = fetchMock.mock.calls[2];
    expect(putUrl).toBe(direct.uploadUrl);
    expect(putInit.method).toBe('PUT');
    expect(putInit.body).toBe(file);
    expect(putInit.credentials).toBe('omit');
    const putHeaders = new Headers(putInit.headers);
    expect(putHeaders.get('Content-Type')).toBe('video/mp4');
    expect(putHeaders.has('X-CSRF-TOKEN')).toBe(false);
    expect(fetchMock.mock.calls[3][0]).toBe('/api/platform/catalog/videos/uploads/vid-1/complete');
    expect(JSON.parse(fetchMock.mock.calls[3][1].body)).toEqual({ title: 'Aula', durationMilliseconds: 1234, courseId: null });
  });

  it('sends the course id to complete when uploading into a course', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json(direct))
      .mockResolvedValueOnce(new Response(null, { status: 200 }))
      .mockResolvedValueOnce(Response.json(video, { status: 201 }));
    vi.stubGlobal('fetch', fetchMock);

    await uploadPlatformVideo('Aula', 1234, file, 'course-9');

    expect(JSON.parse(fetchMock.mock.calls[3][1].body).courseId).toBe('course-9');
  });

  it('falls back to the multipart form when the API says multipart', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json({ mode: 'multipart', maxSizeBytes: 1000 }))
      .mockResolvedValueOnce(Response.json(video, { status: 201 }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(uploadPlatformVideo('Aula', 1234, file)).resolves.toEqual(video);

    expect(fetchMock.mock.calls[2][0]).toBe('/api/platform/catalog/videos');
    const form = fetchMock.mock.calls[2][1].body as FormData;
    expect(form.get('title')).toBe('Aula');
    expect(form.get('durationMilliseconds')).toBe('1234');
    expect((form.get('video') as File).name).toBe('a.mp4');
  });

  it('falls back to the multipart form on an older API without the uploads route', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(new Response(null, { status: 404 }))
      .mockResolvedValueOnce(Response.json(video, { status: 201 }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(uploadPlatformVideo('Aula', 1234, file, 'course-9')).resolves.toEqual(video);

    expect(fetchMock.mock.calls[2][0]).toBe('/api/platform/catalog/courses/course-9/videos');
  });

  it('reports a failed direct PUT in Portuguese and does not complete', async () => {
    forgetAntiforgeryToken();
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf' }))
      .mockResolvedValueOnce(Response.json(direct))
      .mockResolvedValueOnce(new Response(null, { status: 403 }));
    vi.stubGlobal('fetch', fetchMock);

    const error = await uploadPlatformVideo('Aula', 1234, file).catch(e => e);

    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(403);
    expect(error.message).toBe('Não foi possível enviar o vídeo. Verifique a conexão e tente de novo.');
    expect(fetchMock).toHaveBeenCalledTimes(3);
  });
});
