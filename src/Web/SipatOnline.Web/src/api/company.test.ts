import { describe, expect, it, vi } from 'vitest';
import {
  configureCompanyAdministration, renameUser, getPlatformCompanyEmployees, getTenantBranding, listAllParticipants,
  saveTenantAppearance,
} from './index';
import { prepareApiTests } from '@/test/apiScene';

prepareApiTests();

describe('API client', () => {
  it('sends company and antiforgery context when saving appearance', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-owner' }))
      .mockResolvedValueOnce(Response.json({ tenantKey: 'acme', primaryColor: '#123456' }));
    vi.stubGlobal('fetch', fetchMock);
    configureCompanyAdministration('company-1');
    await saveTenantAppearance({ primaryColor: '#123456', secondaryColor: '#FFFFFF', logoBase64: 'png-data' });
    expect(fetchMock.mock.calls[0][0]).toBe('/api/identity/antiforgery');
    expect(new Headers(fetchMock.mock.calls[0][1].headers).has('X-Sipat-Company')).toBe(false);
    expect(fetchMock.mock.calls[1][0]).toBe('/api/tenant/branding/appearance');
    expect(new Headers(fetchMock.mock.calls[1][1].headers).get('X-Sipat-Company')).toBe('company-1');
    expect(new Headers(fetchMock.mock.calls[1][1].headers).get('X-CSRF-TOKEN')).toBe('csrf-owner');
    expect(JSON.parse(fetchMock.mock.calls[1][1].body)).toEqual({
      primaryColor: '#123456', secondaryColor: '#FFFFFF', logoBase64: 'png-data',
    });
  });
  it('keeps company context on owner mutations without leaking it to antiforgery bootstrap', async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'csrf-owner' }))
      .mockResolvedValueOnce(Response.json({ id: 'p1', displayName: 'Participant', loginIdentifier: 'MAT-1', isActive: true }));
    vi.stubGlobal('fetch', fetchMock);
    configureCompanyAdministration('company-1');
    await renameUser('p1', 'Participant');
    expect(fetchMock.mock.calls[0][0]).toBe('/api/identity/antiforgery');
    expect(new Headers(fetchMock.mock.calls[0][1].headers).has('X-Sipat-Company')).toBe(false);
    expect(new Headers(fetchMock.mock.calls[1][1].headers).get('X-Sipat-Company')).toBe('company-1');
    expect(new Headers(fetchMock.mock.calls[1][1].headers).get('X-CSRF-TOKEN')).toBe('csrf-owner');
  });

  it('scopes only tenant administration requests and clears the selected company on exit', async () => {
    const fetchMock = vi.fn().mockImplementation(async () =>
      Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] }));
    vi.stubGlobal('fetch', fetchMock);
    configureCompanyAdministration('company-1');
    await listAllParticipants();
    await getPlatformCompanyEmployees('company-2');
    configureCompanyAdministration(null);
    await listAllParticipants();
    expect(new Headers(fetchMock.mock.calls[0][1].headers).get('X-Sipat-Company')).toBe('company-1');
    expect(new Headers(fetchMock.mock.calls[1][1].headers).has('X-Sipat-Company')).toBe(false);
    expect(new Headers(fetchMock.mock.calls[2][1].headers).has('X-Sipat-Company')).toBe(false);
  });

  it('says a lost connection in Portuguese, still as the network error it is', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));
    await expect(listAllParticipants()).rejects.toSatisfy((error: unknown) => error instanceof TypeError && /^Sem conexão com o servidor/.test(error.message));
  });

  it('reads every page of the people from the company it began with', async () => {
    const fetchMock = vi.fn().mockImplementation(async () => {
      configureCompanyAdministration('company-2');
      return Response.json({ totalCount: 2, items: [{ id: 'p', loginIdentifier: 'p', displayName: 'P', isActive: true }] });
    });
    vi.stubGlobal('fetch', fetchMock);
    configureCompanyAdministration('company-1');
    await listAllParticipants();
    expect(fetchMock.mock.calls.map(([, init]) => new Headers(init.headers).get('X-Sipat-Company'))).toEqual(['company-1', 'company-1']);
  });

  it('on the operation\'s page of a company, sends that company to its admin routes even when no screen set it', async () => {
    const fetchMock = vi.fn().mockImplementation(async () => Response.json({ offset: 0, limit: 100, totalCount: 0, items: [] }));
    vi.stubGlobal('fetch', fetchMock);
    const companyId = '11111111-1111-1111-1111-111111111111';
    window.history.pushState({}, '', `/platform/companies/${companyId}/treinamentos/abc`);
    try {
      // the screen's company was cleared for a moment (a page loading on demand hides and shows what is on screen)
      configureCompanyAdministration(null);
      await listAllParticipants();
      await getTenantBranding();
      expect(new Headers(fetchMock.mock.calls[0][1].headers).get('X-Sipat-Company')).toBe(companyId);
      // never the branding: the operation's own portal would be painted as the company
      expect(new Headers(fetchMock.mock.calls[1][1].headers).has('X-Sipat-Company')).toBe(false);
    } finally {
      window.history.pushState({}, '', '/');
    }
  });

  it('requests a filtered, paginated company employee list', async () => {
    const fetchMock = vi.fn().mockResolvedValueOnce(Response.json({
      companyId: 'company/1',
      companyKey: 'acme',
      companyName: 'Acme',
      items: [],
      offset: 50,
      limit: 50,
      totalCount: 0,
    }));
    vi.stubGlobal('fetch', fetchMock);

    await getPlatformCompanyEmployees('company/1', {
      offset: 50,
      limit: 50,
      search: ' Mat-01 ',
      includeInactive: true,
    });

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/platform/companies/company%2F1/employees?offset=50&limit=50&search=Mat-01&includeInactive=true',
      expect.objectContaining({ credentials: 'include' }),
    );
  });

  it('loads every company participant page without exceeding the API page limit', async () => {
    const participant = (id: string) => ({
      id, loginIdentifier: `MAT-${id}`, displayName: `Pessoa ${id}`, isActive: true,
    });
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(Response.json({
        offset: 0, limit: 100, totalCount: 101, items: Array.from({ length: 100 }, (_, index) => participant(`${index + 1}`)),
      }))
      .mockResolvedValueOnce(Response.json({
        offset: 100, limit: 100, totalCount: 101, items: [participant('101')],
      }));
    vi.stubGlobal('fetch', fetchMock);

    const result = await listAllParticipants();

    expect(result).toHaveLength(101);
    expect(result.at(-1)?.id).toBe('101');
    expect(fetchMock.mock.calls.map(([url]) => url)).toEqual([
      '/api/admin/users/participants?offset=0&limit=1000',
      '/api/admin/users/participants?offset=100&limit=1000',
    ]);
  });
});
