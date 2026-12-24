import { useMemo } from 'react';
import type { TenantBranding } from '../api';
import { buddyBrand, sipatPrimary, tenantTheme } from '../branding';

/**
 * The company's colours as the pages use them, and what it puts on the character of each of its people: the same
 * objects until the colours or the logo change, so the pages that read them are not drawn again for nothing. Before
 * the company is known they are those of SIPAT Online.
 */
export function useTenantLook(tenant: TenantBranding | null) {
  const primary = tenant?.primaryColor ?? sipat.primary;
  const secondary = tenant?.secondaryColor ?? sipat.secondary;
  const logo = tenant?.logoReference ?? null;
  const theme = useMemo(() => tenantTheme(primary, secondary), [primary, secondary]);
  const characterBrand = useMemo(() => buddyBrand(primary, secondary, logo), [primary, secondary, logo]);
  return { theme, characterBrand };
}

const sipat = { primary: sipatPrimary, secondary: '#FFFFFF' };
