import { useState, type CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { usePortalAhead } from '@/app/portals';
import LanguageSwitch from '@/i18n/LanguageSwitch';
import { cn } from '@/lib/utils';
import { LoginBrandPanel } from './LoginBrandPanel';
import { LoginForm } from './LoginForm';
import { coverStrip, readCoverEdge, type CoverEdge } from './coverEdge';

const quiet = 'rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary-strong hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary-strong';

/**
 * The way in. The company's cover is a finished piece: it shows whole, with nothing over it, and the page takes the
 * colour of its edge, so the white sheet of the form lies on the piece itself. With no cover, and for the operation,
 * the sheet lies on the brand panel.
 */
export default function LoginPage({
  tenant,
  onSignIn,
  landing,
  version,
}: {
  tenant: TenantBranding;
  onSignIn: (loginIdentifier: string, password: string) => Promise<IdentitySession>;
  landing: (session: IdentitySession) => string;
  /** The version of this deploy; empty when run locally. */
  version: string;
}) {
  const platform = tenant.tenantKey === 'platform';
  const art = platform ? null : tenant.bannerReference || null;
  const [edge, setEdge] = useState<CoverEdge | null>(null);
  // a piece wider than tall is shorter than the square it sits in: the phone's strip follows the piece
  const [ratio, setRatio] = useState(1);
  const strip = coverStrip(edge);
  // a partner's managers go to the partner's own pages
  usePortalAhead(platform ? 'management' : tenant.partnerPortal ? null : 'learner');

  return (
    <section
      aria-label={platform ? 'Acesso à plataforma' : 'Acesso ao portal da empresa'}
      className={cn(
        'grid min-h-[calc(100svh-0.25rem)] font-[Plus_Jakarta_Sans,Inter,Arial,sans-serif] max-[760px]:grid-cols-1 max-[760px]:grid-rows-[auto_1fr]',
        art ? 'grid-cols-[min(calc(100svh-0.25rem),56vw)_minmax(0,1fr)]' : 'grid-cols-[minmax(0,1.04fr)_minmax(25rem,0.96fr)]',
      )}
      style={{ background: art ? edge?.color ?? 'var(--surface-soft)' : 'var(--color-forest-deep)' }}
    >
      {art ? (
        <div
          className="relative grid min-h-0 place-items-center overflow-hidden max-[760px]:block max-[760px]:h-[calc(var(--cover-side)*var(--cover-ratio)*var(--cover-keep))] max-[760px]:[--cover-side:min(100vw,32rem)]"
          style={{ '--cover-ratio': ratio, '--cover-keep': strip.keep, '--cover-top': strip.top } as CSSProperties}
        >
          <img
            alt={`Capa de ${tenant.tenantName}`}
            className="block aspect-square max-h-[calc(100svh-0.25rem)] w-full object-contain max-[760px]:absolute max-[760px]:top-[calc(var(--cover-side)*var(--cover-ratio)*var(--cover-top)*-1)] max-[760px]:left-1/2 max-[760px]:aspect-auto max-[760px]:h-[calc(var(--cover-side)*var(--cover-ratio))] max-[760px]:w-(--cover-side) max-[760px]:max-w-none max-[760px]:-translate-x-1/2"
            onLoad={(event) => {
              const image = event.currentTarget;
              setEdge(readCoverEdge(image));
              setRatio(image.naturalWidth > 0 ? Math.min(1, image.naturalHeight / image.naturalWidth) : 1);
            }}
            src={art}
          />
        </div>
      ) : (
        <LoginBrandPanel platform={platform} tenant={tenant} />
      )}
      <div
        className={cn(
          'relative z-10 col-start-2 row-start-1 m-4 ml-0 grid min-w-0 grid-rows-[1fr_auto] justify-items-center gap-4 rounded-[1.75rem] bg-white px-8 pt-6 pb-5 [@media(max-height:680px)]:gap-2 [@media(max-height:680px)]:pt-3.5 [@media(max-height:680px)]:pb-3 shadow-[0_0_0_1px_--alpha(var(--color-forest-deep)/7%),0_1.125rem_3rem_--alpha(var(--color-forest-deep)/13%)] outline-none',
          'max-[760px]:col-start-1 max-[760px]:row-start-2 max-[760px]:m-0 max-[760px]:rounded-b-none max-[760px]:px-5.5 max-[760px]:pb-4',
          !art && 'max-[760px]:-mt-7',
        )}
        id="app-content"
        tabIndex={-1}
      >
        <LoginForm art={art} landing={landing} onSignIn={onSignIn} platform={platform} tenant={tenant} />
        <div className="flex flex-wrap items-center justify-center gap-x-5 gap-y-2 text-xs text-moss-476">
          <LanguageSwitch />
          <Link className={quiet} to="/privacidade">Aviso legal e privacidade (LGPD)</Link>
          {version && <Link className={quiet} title="Ver o que mudou em cada versão" to="/novidades">Versão {version} · o que mudou</Link>}
        </div>
      </div>
    </section>
  );
}
