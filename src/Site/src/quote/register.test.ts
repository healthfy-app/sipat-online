import { afterEach, describe, expect, it, vi } from 'vitest';
import { makeQuote, noClient } from './quote';
import { answerWithin, register } from './register';

afterEach(() => vi.unstubAllGlobals());

const answering = (status: number, body: unknown) => vi.stubGlobal('fetch', async () => new Response(JSON.stringify(body), { status }));
const quote = makeQuote('Ouro', 180, noClient, false)!;

describe('telling SIPAT Online of a quote', () => {
  it('knows the e-mail that did not leave from the one that did', async () => {
    answering(200, { id: '1', emailed: false });
    expect(await register(quote, 'email', 'planos')).toEqual({ ok: true, held: true });

    answering(200, { id: '2', emailed: true });
    expect(await register(quote, 'email', 'planos')).toEqual({ ok: true, held: false });
  });

  it('holds nothing back of a quote downloaded', async () => {
    answering(200, { id: '3', emailed: false });
    expect(await register(quote, 'pdf', 'planos')).toEqual({ ok: true, held: false });
  });
});

describe('a platform that does not answer', () => {
  afterEach(() => vi.useRealTimers());

  it('gives up on the e-mail after a while, so that the buttons come back', async () => {
    vi.useFakeTimers();
    vi.stubGlobal('fetch', (_: string, init: RequestInit) => new Promise((_done, fail) => init.signal?.addEventListener('abort', () => fail(new Error('aborted')))));
    const asked = register(quote, 'email', 'planos');

    await vi.advanceTimersByTimeAsync(answerWithin);

    await expect(asked).resolves.toEqual({ ok: false });
  });
});
