import { afterEach, describe, expect, it, vi } from 'vitest';
import { configureCompanyAdministration, partnerActing } from '@/api';
import { restorePartnerCompany, showPicturesOf } from './partnerMode';

afterEach(() => { configureCompanyAdministration(null); sessionStorage.clear(); window.history.replaceState(null, '', '/'); });

describe('the partner manager inside a company', () => {
  it('comes back into the company it left open, on the company pages only', () => {
    sessionStorage.setItem('sipat-partner-company', '0f0f0f0f-0000-0000-0000-000000000001');
    window.history.replaceState(null, '', '/parceiro');
    restorePartnerCompany();
    expect(partnerActing()).toBe(false);

    // an image or a video sends no header: the company goes in a cookie of the api
    const cookie = vi.spyOn(document, 'cookie', 'set');
    window.history.replaceState(null, '', '/admin/dashboard');
    restorePartnerCompany();
    expect(partnerActing()).toBe(true);
    expect(cookie).toHaveBeenLastCalledWith(expect.stringMatching(/^sipat-company=0f0f0f0f-0000-0000-0000-000000000001; path=\/api;/));

    showPicturesOf(null);
    expect(cookie).toHaveBeenLastCalledWith(expect.stringMatching(/^sipat-company=; path=\/api;.*Max-Age=0/));
  });
});
