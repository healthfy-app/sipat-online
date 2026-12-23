import { afterEach, describe, expect, it, vi } from 'vitest';
import { companyClosedCode, readError } from './apiError';
import { companyClosed, request, type ClosedRefusal } from './http';

const problem = (status: number, body: object) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/problem+json' } });
afterEach(() => { vi.unstubAllGlobals(); window.history.pushState({}, '', '/'); });

describe('refusals of an ended SIPAT', () => {
  it('reads the day and the company of a closed company', async () => {
    const error = await readError(problem(403, { code: companyClosedCode, detail: 'x', accessUntil: '2027-01-15', company: 'Aurora' }));
    expect(error).toMatchObject({ code: companyClosedCode, accessUntil: '2027-01-15', company: 'Aurora' });
  });

  it('says it on the window, so the portal can show the closed screen', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(problem(403, { code: companyClosedCode, accessUntil: '2027-01-15', company: 'Aurora' })));
    const heard: ClosedRefusal[] = [];
    const listen = (event: Event) => heard.push((event as CustomEvent<ClosedRefusal>).detail);
    window.addEventListener(companyClosed, listen);
    await expect(request('/api/learning/home')).rejects.toMatchObject({ code: companyClosedCode });
    window.removeEventListener(companyClosed, listen);
    expect(heard).toEqual([{ accessUntil: '2027-01-15', company: 'Aurora' }]);
  });

  it('an ended training says its own words to a participant, and the server\'s to an administrator', async () => {
    const ended = () => problem(403, { code: 'sipat.training_ended', detail: 'Use Duplicar para fazer outro.' });
    window.history.pushState({}, '', '/learning/treinamentos/x');
    expect((await readError(ended())).message).toBe('Este treinamento já terminou.');
    window.history.pushState({}, '', '/admin/treinamentos');
    expect((await readError(ended())).message).toBe('Use Duplicar para fazer outro.');
  });
});
