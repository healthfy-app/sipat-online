import { motion } from 'motion/react';
import { ArrowLeft } from 'lucide-react';
import { useId, type MouseEventHandler, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { stageColors } from '@/branding';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';

/**
 * A page of its own in the participant's area, without the portal's side bar, on a deep shade of the company's colour:
 * the games ranking and the avatar editor stand on it, so both read as one place.
 */
export function Stage({ tenantName, tenantLogo, brandColor, back, embedded = false, wide = false, pinned = false, children }: {
  tenantName: string; tenantLogo?: string | null; brandColor?: string | null;
  /** Where the page came from; `onClick` may keep the person on it, with something to answer first. */
  back: { to: string; label: string; onClick?: MouseEventHandler<HTMLAnchorElement> };
  /** Inside another page, which has the way back and the main landmark. */
  embedded?: boolean;
  /** Room for three columns on the widest screens. */
  wide?: boolean;
  /** Something on it stays in sight while the page scrolls: what is outside the stage is cut without making it a box that scrolls. */
  pinned?: boolean;
  children: ReactNode;
}) {
  return <div className={cn('relative isolate bg-(--rank-deep) font-rank text-base leading-normal text-white', pinned ? 'overflow-clip' : 'overflow-hidden', !embedded && 'min-h-dvh')}
    id={embedded ? undefined : 'app-content'} style={stageColors(brandColor)} tabIndex={embedded ? undefined : -1}>
    <StageBackdrop />

    <div className={cn('mx-auto w-full max-w-6xl px-4 pt-5 pb-16 sm:px-6 lg:px-8 lg:pt-8', wide && 'xl:max-w-[96rem]', pinned && 'max-lg:pb-0')}>
      {!embedded && <header className="flex items-center justify-between gap-4">
        <Link className="group -ml-2 inline-flex min-h-11 max-sm:shrink-[99] items-center gap-2 rounded-full px-3 font-display text-[0.9375rem] font-medium text-white/80 no-underline transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)" onClick={back.onClick} to={back.to}>
          <ArrowLeft aria-hidden="true" className="size-4 transition-transform duration-200 group-hover:-translate-x-0.5" />
          {back.label}
        </Link>
        {/* whose page this is, and the product it runs on; on a narrow phone the way back wraps first, and only then the company's logo gets smaller */}
        <div className="flex min-w-0 items-center gap-3 text-sm font-semibold text-white/75">
          <img alt="SIPAT Online" className="size-11 shrink-0 rounded-xl bg-white object-contain p-1.5" height={44} src="/favicon.svg" width={44} />
          <span aria-hidden="true" className={cn('h-6 w-px shrink-0 bg-white/20', !tenantLogo && 'max-sm:hidden')} />
          {tenantLogo && <img alt="" className="h-11 w-auto max-w-28 shrink-0 rounded-xl bg-white object-contain p-1.5 max-sm:min-w-0 max-sm:shrink" src={tenantLogo} />}
          <span className="truncate max-sm:hidden" data-no-translate>{tenantName}</span>
        </div>
      </header>}
      {children}
    </div>
  </div>;
}

/** The small label over the title: the company's name (or the training's, both `named`: not words of ours), on its light colour. */
export function Eyebrow({ icon: Icon, named = false, children }: { icon: typeof ArrowLeft; named?: boolean; children: string }) {
  return <p className="m-0 inline-flex max-w-full items-center gap-1.5 rounded-full bg-(--rank-tint) px-3 py-1 text-xs font-bold tracking-[0.06em] text-(--rank-ink) uppercase">
    <Icon aria-hidden="true" className="size-3.5 shrink-0" /><span className="min-w-0 truncate" data-no-translate={named || undefined} title={children}>{children}</span>
  </p>;
}

/** A choice among a few, with the mark sliding to the one chosen. */
export function Segmented<T extends string>({ label, options, value, onChange, size = 'md', fills = false }: {
  label: string; options: { value: T; label: string }[]; value: T; onChange: (value: T) => void; size?: 'md' | 'sm';
  /** On a phone it goes from side to side, all of it in one line. */
  fills?: boolean;
}) {
  const id = useId();
  return <div aria-label={label} className={cn('inline-flex max-w-full flex-wrap gap-1 rounded-[1.375rem] bg-white/10 p-1 ring-1 ring-white/8 ring-inset', fills && 'max-sm:grid max-sm:auto-cols-fr max-sm:grid-flow-col')} role="group">
    {options.map(option => {
      const active = option.value === value;
      return <button aria-pressed={active} key={option.value} onClick={() => onChange(option.value)} type="button"
        className={cn('relative isolate m-0 inline-flex cursor-pointer items-center justify-center rounded-full border-0 bg-transparent font-display transition-colors duration-200',
          'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)',
          size === 'md' ? 'min-h-10 px-4 text-[0.9375rem]' : 'min-h-9 px-3.5 text-sm max-sm:px-2.5 max-sm:text-[0.8125rem]', fills && 'max-sm:px-0',
          active ? 'font-bold text-(--rank-ink)' : 'font-medium text-white/75 hover:text-white')}>
        {active && <motion.span className="absolute inset-0 -z-10 rounded-full bg-white shadow-[0_6px_16px_-8px_rgb(0_0_0/60%)]" layoutId={`${id}-chosen`}
          transition={{ type: 'spring', stiffness: 480, damping: 38 }} />}
        {option.label}
      </button>;
    })}
  </div>;
}

export function ActionButton({ onClick, children, disabled = false, type = 'button' }: { onClick?: () => void; children: ReactNode; disabled?: boolean; type?: 'button' | 'submit' }) {
  return <button className="m-0 inline-flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-full border-0 bg-white px-5 font-display text-[0.9375rem] font-bold text-(--rank-ink) shadow-[0_10px_24px_-12px_rgb(0_0_0/70%)] transition-[transform,opacity] duration-150 active:scale-[0.97] disabled:cursor-default disabled:opacity-55 disabled:active:scale-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
    disabled={disabled} onClick={onClick} type={type}>{children}</button>;
}

/** A few small stars on the background, far from the text. They stay still where movement is not welcome. */
const backdropStars = [
  'top-[7%] left-[6%] size-3 text-signal/70',
  'top-[16%] left-[46%] size-2 text-white/60 [animation-delay:600ms]',
  'top-[11%] right-[9%] size-4 text-(--rank-tint)/60 [animation-delay:1200ms]',
  'top-[38%] right-[3%] size-2.5 text-signal/60 [animation-delay:300ms]',
  'top-[58%] left-[2%] size-2.5 text-(--rank-tint)/50 [animation-delay:1700ms]',
  'top-[74%] right-[7%] size-3 text-white/45 [animation-delay:900ms]',
  'top-[88%] left-[12%] size-2 text-signal/55 [animation-delay:2100ms]',
  'top-[93%] left-[58%] size-3 text-(--rank-tint)/45 [animation-delay:1400ms]',
];
/**
 * What is painted behind a stage: the glow of the company's colour from the top, a thin line of light, and the stars.
 * For a box of its own stacking (`relative isolate`, or fixed) on the stage's deep colour, as the stage itself is.
 */
export function StageBackdrop() {
  return <>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(120%_70%_at_50%_0%,var(--rank-glow)_0%,var(--rank-mid)_46%,var(--rank-deep)_100%)]" />
    <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-0 -z-10 h-px bg-linear-to-r from-transparent via-white/25 to-transparent" />
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
      {backdropStars.map(place => <Sparkle className={cn('absolute motion-safe:animate-twinkle', place)} key={place} />)}
    </div>
  </>;
}
