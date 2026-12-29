import type { CSSProperties } from 'react';
import type { TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { SeasonLights } from '@/season/SeasonLights';
import { YearBoard } from '@/season/YearBoard';
import TenantIdentity from '@/shell/TenantIdentity';

// without a cover: the brand's own panel, with the soft light and the rings in its corner
const plain = cn(
  '[background:radial-gradient(ellipse_at_82%_28%,--alpha(var(--color-mint)/18%),transparent_37%),linear-gradient(145deg,color-mix(in_srgb,var(--brand-primary)_22%,var(--color-forest-deep)),var(--color-forest-deep))]',
  'before:inset-0 before:[background:radial-gradient(circle_at_15%_92%,rgb(255_255_255/8%),transparent_29%),linear-gradient(120deg,transparent_53%,rgb(255_255_255/3%)_53.1%,transparent_53.3%)]',
  'after:absolute after:-z-1 after:top-[12%] after:-right-52 after:block after:size-124 after:rounded-[50%] after:border after:border-white/14 after:content-[\'\']',
  'after:shadow-[0_0_0_2.5rem_rgb(255_255_255/3%),0_0_0_5.5rem_rgb(255_255_255/2%)]',
);
// the operation's way in: its picture, blurred under a dark veil, is the background of the panel
const banner = cn(
  '[background:var(--color-forest-deep)]',
  'before:-inset-8 before:[background:linear-gradient(180deg,--alpha(var(--color-scrim)/55%),--alpha(var(--color-scrim)/82%)),var(--login-banner)_center/cover_no-repeat] before:[filter:blur(18px)_saturate(1.05)]',
);

/**
 * The brand's side of the sign-in, with the company's (or the operation's) name and what the portal is. On the
 * operation's, the gear, the name and the text come in one after the other; the form is never held back.
 */
export function LoginBrandPanel({ tenant, platform }: { tenant: TenantBranding; platform: boolean }) {
  const eyebrow = cn('m-0 text-[0.72rem] font-bold tracking-[0.16em] text-white', platform && 'motion-safe:animate-login-rise');
  const title = cn(
    'mt-[1.15rem] mb-5 max-w-[13ch] text-[clamp(2.75rem,5.1vw,4.65rem)] leading-[1.04] font-bold tracking-[-0.04em] text-balance text-white',
    'min-[761px]:max-[901px]:text-[clamp(2.5rem,5.5vw,3.75rem)]',
    'max-[761px]:mt-[0.8rem] max-[761px]:mb-[0.7rem] max-[761px]:max-w-[16ch] max-[761px]:text-[clamp(2.2rem,8vw,3.3rem)] max-[421px]:text-[clamp(2rem,9.5vw,2.6rem)]',
    platform && 'motion-safe:animate-login-rise motion-safe:[animation-delay:870ms]',
  );
  const lead = cn(
    'm-0 max-w-[28rem] text-[1.02rem] leading-[1.7] text-white max-[761px]:max-w-[34rem] max-[761px]:text-[0.9rem]',
    platform && 'motion-safe:animate-login-rise motion-safe:[animation-delay:940ms]',
  );

  return (
    // the panel runs under the sheet, to the far side of the page: the sheet lies on it
    <div
      className={cn(
        'group/panel relative isolate col-span-full row-start-1 flex min-h-[calc(100svh-0.25rem)] min-w-0 flex-col items-start justify-between gap-6 overflow-hidden text-white',
        'p-[clamp(2rem,5.2vw,5rem)] min-[761px]:max-[901px]:p-8',
        'max-[761px]:gap-0 max-[761px]:px-[clamp(1.25rem,6vw,2.5rem)] max-[761px]:pt-[1.65rem] max-[761px]:pb-[1.8rem] max-[421px]:pt-5',
        'max-[760px]:min-h-0 max-[760px]:pb-14 [@media(max-height:680px)]:py-8',
        'before:absolute before:-z-1 before:content-[\'\']',
        platform ? banner : plain,
      )}
      data-banner={platform || undefined}
      style={platform ? ({ '--login-banner': 'url("/platform-login-banner.jpg")' } as CSSProperties) : undefined}
    >
      {platform && <><SeasonLights place="panel" /><YearBoard place="panel" /></>}
      <TenantIdentity tenant={tenant} place="login" logoAlone />
      {/* a soft shadow behind the words only: it darkens where the letters are and leaves the rest of the picture light */}
      <div className={cn(
        'relative z-1 mt-[clamp(2rem,5vh,4rem)] max-w-[35rem] max-[761px]:mt-8 max-[421px]:mt-6',
        platform && '[text-shadow:0_0.15rem_1rem_rgb(0_0_0/35%)] before:pointer-events-none before:absolute before:-inset-x-32 before:-inset-y-24 before:-z-1 before:[background:radial-gradient(closest-side,rgb(0_0_0/55%),rgb(0_0_0/25%)_60%,transparent)] before:content-[\'\']',
      )}>
        {platform ? (
          <>
            <p className={eyebrow}>OPERAÇÃO DA PLATAFORMA</p>
            <h1 className={title}>Gestão segura dos clientes.</h1>
            <p className={lead}>Acesse a área de operação do SIPAT Online.</p>
          </>
        ) : (
          <>
            <p className={eyebrow}>CONTEÚDOS DO SEU TREINAMENTO</p>
            <h1 className={title}>Aprender também faz parte de cuidar.</h1>
            <p className={lead}>
              Acesse os vídeos e demais conteúdos que sua empresa preparou para
              o treinamento.
            </p>
          </>
        )}
      </div>
      <span className={cn('relative z-1 text-[0.78rem] text-white max-[761px]:hidden', platform && 'motion-safe:animate-login-rise motion-safe:[animation-delay:1050ms]')}>
        {platform ? 'Acesso exclusivo para operadores' : 'Ambiente de aprendizagem da empresa'}
      </span>
    </div>
  );
}
