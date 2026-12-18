import { useState } from 'react';
import type { TenantBranding } from '@/api';

/**
 * Whose portal this is, at the top of the side menu and of the sign-in: the logo and the name (or the SIPAT Online logo
 * when there is none). The company's, the operation's and the partner's portals show it the same way.
 */
export default function TenantIdentity({
  tenant,
  compact,
  wideFrom = 2,
  logoAlone = false,
}: {
  tenant: TenantBranding;
  compact: boolean;
  /** How many times wider than tall a logo has to be to stand alone, without the name. */
  wideFrom?: number;
  /**
   * The company's own logo stands alone, whatever its shape. Only the plans with their own identity (Ouro and Diamante)
   * get the logo from the server; the others show SIPAT's, and keep the name beside it.
   */
  logoAlone?: boolean;
}) {
  // a wide logo is already the company name written out, so the compact header shows it alone, centered
  const [isWideLogo, setIsWideLogo] = useState(false);
  const alone = logoAlone && !!tenant.logoReference;
  return (
    <div
      className={`tenant-identity${compact ? ' tenant-identity-compact' : ''}${compact && isWideLogo ? ' has-wide-logo' : ''}`}
    >
      {tenant.logoReference ? (
        <img
          // standing alone, the logo is what says whose portal this is
          alt={alone ? tenant.tenantName : ''}
          className="tenant-logo"
          onLoad={(event) => {
            const image = event.currentTarget;
            setIsWideLogo(image.naturalHeight > 0 && image.naturalWidth / image.naturalHeight >= wideFrom);
          }}
          src={tenant.logoReference}
        />
      ) : (
        <img alt="SIPAT Online" className="sipat-default-logo" height={48} src="/favicon.svg" width={48} />
      )}
      {!alone && <span className="tenant-name" title={compact ? tenant.tenantName : undefined}>{tenant.tenantName}</span>}
    </div>
  );
}
