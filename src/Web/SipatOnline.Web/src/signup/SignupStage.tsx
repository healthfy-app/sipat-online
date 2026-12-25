import { useEffect, useRef, type ReactNode } from 'react';
import type { TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { cardBand } from './badge/cardColors';
import { heading, typeface } from './look';
import { guillocheOnColor, plate } from './badge/textures';

/** The checker plate of the floor, barely there on the green, with the light falling on it from above. */
export function Floor() {
  return <span aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
    <span className="absolute inset-0 bg-[radial-gradient(90%_60%_at_50%_-8%,--alpha(var(--color-mint)/17%),transparent_70%)] lg:bg-[radial-gradient(70%_90%_at_24%_-10%,--alpha(var(--color-mint)/20%),transparent_70%)]" />
    <span className="absolute inset-0 opacity-[0.07]" style={plate} />
  </span>;
}

/**
 * The page: a card in the middle of the green, as tall as what it asks, with what it is about in its head. On a computer
 * it is beside the badge that fills in.
 */
export function Stage({ top, title, progress, aside, children }: { top: ReactNode; title: ReactNode; progress?: { step: number; of: number }; aside?: ReactNode; children: ReactNode }) {
  const head = useRef<HTMLHeadingElement>(null);
  const step = progress?.step;
  // a new step is read from its top, by the eyes and by a screen reader
  const first = useRef(true);
  useEffect(() => {
    if (first.current) { first.current = false; return; }
    head.current?.focus({ preventScroll: true });
    window.scrollTo(0, 0);
  }, [step]);
  return (
    <div className={cn('relative isolate z-[21] -mt-1 grid min-h-dvh overflow-clip bg-forest text-ink lg:bg-[radial-gradient(90%_120%_at_22%_0%,var(--color-fern-627)_0%,var(--color-forest)_48%,var(--color-forest-deep)_100%)] lg:px-8', typeface)} id="app-content" tabIndex={-1}>
      <Floor />
      <div className={cn('mx-auto grid w-full min-w-0 max-w-lg items-center p-4 lg:max-w-none lg:justify-center lg:p-0', aside ? 'lg:grid-cols-[22rem_28rem] lg:gap-20' : 'lg:grid-cols-[28rem]')}>
        {aside && <div className="hidden self-stretch lg:block">{aside}</div>}
        <div className="relative isolate flex min-w-0 flex-col overflow-clip rounded-[28px] shadow-[0_40px_90px_-30px_rgb(0_0_0/70%)] ring-1 ring-white/10 motion-safe:animate-sheet-up lg:my-10 lg:min-h-[36rem] lg:rounded-[36px]">
          {/* the form is a card as tall as what it asks, and its head is of the company's colour, as the badge's */}
          <span aria-hidden="true" className={cn('pointer-events-none absolute inset-0 -z-10', cardBand)}><span className="absolute inset-0 opacity-[0.16]" style={guillocheOnColor} /></span>
          <header className="grid gap-4 px-5 pt-[max(1.25rem,env(safe-area-inset-top))] pb-11 text-white sm:px-7">
            <div className="flex min-h-11 items-center">{top}</div>
            {progress && <div className="flex gap-2" role="presentation">
              {Array.from({ length: progress.of }, (_, index) => <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-white/20" key={index}>
                <span className={cn('block size-full origin-left rounded-full bg-signal transition-transform duration-500 ease-out motion-reduce:transition-none', index < progress.step ? 'scale-x-100' : 'scale-x-0')} />
              </span>)}
            </div>}
            <h1 className={cn(heading, 'text-[1.75rem] leading-[1.2] font-bold tracking-[-0.015em] text-balance text-white outline-none!')} ref={head} tabIndex={-1}>
              {progress && <span className="sr-only">Passo {progress.step} de {progress.of}: </span>}
              <span className="block motion-safe:animate-arrive" key={String(title)}>{title}</span>
            </h1>
          </header>
          <div className="-mt-6 flex flex-1 flex-col rounded-t-[28px] bg-white px-5 pt-7 shadow-[0_-14px_30px_-18px_rgb(0_0_0/55%)] sm:px-7">{children}</div>
        </div>
      </div>
    </div>
  );
}

/** What there is to do next, always in sight at the foot of the page: a long list goes by under it. */
export function Actions({ children }: { children: ReactNode }) {
  return <div className="sticky bottom-0 z-10 -mx-5 mt-auto grid gap-2 bg-[linear-gradient(to_top,var(--color-white)_calc(100%-1.25rem),rgb(255_255_255/0))] px-5 pt-5 pb-[max(1.25rem,env(safe-area-inset-bottom))] sm:-mx-7 sm:px-7 lg:pb-7">{children}</div>;
}

/** Whose page it is: the company's logo, or the product's mark, and the company's name. */
export function Company({ tenant }: { tenant: TenantBranding }) {
  return <span className="flex min-w-0 items-center gap-3">
    <span className="flex h-11 min-w-11 shrink-0 items-center justify-center rounded-xl bg-white px-1.5">
      <img alt="" className="block h-8 w-auto max-w-32 object-contain" src={tenant.logoReference ?? '/favicon.svg'} />
    </span>
    <span className="line-clamp-2 min-w-0 text-[1.0625rem] leading-snug font-semibold wrap-anywhere" data-no-translate>{tenant.tenantName}</span>
  </span>;
}
