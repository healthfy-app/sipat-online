import { getCompanyAdministrationId, getTenantBranding } from '@/api';
import { companyAddress } from './CompanyAddress';

/** A company's address beside the one on screen (the operation's or a partner's): only the first name changes. */
export const addressBeside = (key: string): string => companyAddress(key, window.location.host.replace(/^[^.]+\./, ''));

/**
 * The address the company's people open, whoever looks: its own administrator is already there; the operation and the
 * partner's manager, inside the company, are on their own address, where nobody of the company signs in.
 */
export const insideCompanyAddress = (key: string): string =>
  getCompanyAdministrationId() ? addressBeside(key) : window.location.origin;

/** The same, where the company's key is not at hand. */
export const askCompanyAddress = async (): Promise<string> =>
  getCompanyAdministrationId() ? addressBeside((await getTenantBranding()).tenantKey) : window.location.origin;
