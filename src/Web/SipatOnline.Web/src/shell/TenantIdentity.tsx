import { useState } from 'react';
import type { TenantBranding } from '@/api';
import { SeasonMark } from '@/season/SeasonMark';
import { identityLook, type IdentityPlace } from './identityLook';

/**
 * Whose portal this is, at the top of the side menu and of the sign-in: the logo and the name (or the SIPAT Online logo
 * when there is none). The company's, the operation's and the partner's portals show it the same way.
 */
export default function TenantIdentity({
  tenant,
  place = 'plain',
  wideFrom = 2,
  logoAlone = false,
}: {
  tenant: TenantBranding;
  /** Where it is shown, which says its measures; the side menus show it compact. */
  place?: IdentityPlace;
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
  const compact = place === 'menu' || place === 'participant';
  const wide = compact && isWideLogo;
  const alone = logoAlone && !!tenant.logoReference;
  const look = identityLook(place, wide);
  const gear = <img alt="SIPAT Online" className={look.gear} height={48} src="/favicon.svg" width={48} />;
  return (
    <div className={look.box} data-wide-logo={wide || undefined}>
      {tenant.logoReference ? (
        <img
          // standing alone, the logo is what says whose portal this is
          alt={alone ? tenant.tenantName : ''}
          className={look.logo}
          data-no-translate
          onLoad={(event) => {
            const image = event.currentTarget;
            setIsWideLogo(image.naturalHeight > 0 && image.naturalWidth / image.naturalHeight >= wideFrom);
          }}
          src={tenant.logoReference}
        />
      ) : tenant.tenantKey === 'platform' ? (
        // the operation's gear is the only one that dresses up: a company's portal stays as it is
        <span className="relative flex-none">{gear}<SeasonMark /></span>
      ) : gear}
      {!alone && <span className={look.name} data-no-translate title={compact ? tenant.tenantName : undefined}>{tenant.tenantName}</span>}
    </div>
  );
}
