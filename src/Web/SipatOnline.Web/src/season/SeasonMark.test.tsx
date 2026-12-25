import { render } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import TenantIdentity from '@/shell/TenantIdentity';

vi.mock('./useSeason', () => ({ useSeason: () => 'natal' }));

/** How many drawings go over the gear of this portal at Christmas. */
function worn(tenantKey: string): number {
  const tenant = { tenantKey, tenantName: 'SIPAT Online', logoReference: null, primaryColor: '#14694b', secondaryColor: '#ffffff' };
  return render(<TenantIdentity tenant={tenant} />).container.querySelectorAll('svg').length;
}

describe('the gear at Christmas', () => {
  it('wears its hat on the screens of the operation', () => {
    expect(worn('platform')).toBe(1);
  });

  it('stays as it is on the portal of a company, also one with no logo of its own', () => {
    expect(worn('acme')).toBe(0);
  });
});
