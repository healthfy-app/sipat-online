import { useMemo } from 'react';
import type { TenantBranding } from '../api';
import { buddyBrand, tenantTheme } from '../branding';

/**
 * The company's colours as the pages use them, and what it puts on the character of each of its people: the same
 * objects until the colours or the logo change, so the pages that read them are not drawn again for nothing.
 */
export function useTenantLook(tenant: TenantBranding | null) {
  const primary = tenant?.primaryColor;
  const secondary = tenant?.secondaryColor;
  const logo = tenant?.logoReference;
  const theme = useMemo(() => (primary && secondary ? tenantTheme(primary, secondary) : undefined), [primary, secondary]);
  const characterBrand = useMemo(() => (primary && secondary ? buddyBrand(primary, secondary, logo ?? null) : undefined), [primary, secondary, logo]);
  return { theme, characterBrand };
}
