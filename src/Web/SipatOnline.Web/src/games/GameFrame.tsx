import type { ReactNode } from 'react';
import type { GameModule } from '@/api';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { gameLooks } from './gameTypes';
import { SoundButton } from './SoundButton';

/**
 * The games have one look, the forest green and gold of the ranking, whatever the company's colour: the boards drawn
 * with the design system's tokens (primary, accent, muted...) read these values inside the stage.
 */
const stageTokens = '[--brand-primary:var(--color-action)] [--brand-text:var(--color-action)] [--brand-soft:var(--color-moss-48)] [--ink:var(--color-forest)] [--muted:var(--color-ink-quiet)] [--surface:var(--color-white)] [--surface-soft:var(--color-mist-33)] [--line:var(--color-moss-91)] [--line-strong:var(--color-moss-188)]';

/**
 * Text and buttons take the stage's type unless a class says otherwise, and browsers must not gray out disabled buttons
 * (answered options and turned cards stay readable). Zero weight, so the other classes win.
 */
const frameType = '[:where(&)_:where(h3,h4,p,ol,ul,dl,dd,button)]:[font-family:inherit] [:where(&_button)]:text-inherit';

/** Stage shared by every game: the green ground with its light and stars, the game's name, and the way out. */
export function GameFrame({ module, titleId, onSkip, showSkip, children }: {
  module: GameModule; titleId: string; onSkip: () => void; showSkip: boolean; children: ReactNode;
}) {
  const look = gameLooks[module.gameType];
  const Icon = look.icon;
  return <section aria-labelledby={titleId}
    className={cn(frameType, '@container relative isolate flex min-w-0 flex-1 flex-col overflow-hidden rounded-3xl bg-forest-deep font-rank text-base leading-normal text-white shadow-overlay', stageTokens)}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(120%_85%_at_50%_0%,var(--color-fern-594)_0%,var(--color-forest)_52%,var(--color-forest-deep)_100%)]" />
    <Sparkle className="absolute top-5 right-[24%] -z-10 size-2.5 text-signal/60 motion-safe:animate-twinkle" />
    <Sparkle className="absolute top-[44%] left-2.5 -z-10 size-2 text-mint/50 motion-safe:animate-twinkle [animation-delay:900ms]" />
    <Sparkle className="absolute right-3 bottom-[16%] -z-10 size-3 text-white/35 motion-safe:animate-twinkle [animation-delay:1600ms]" />
    <header className="flex items-center gap-3 pt-4 pr-2.5 pb-3 pl-4 @lg:px-6 @lg:pt-5 @lg:pb-4">
      <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-2xl bg-white/10 text-mint ring-1 ring-white/15 ring-inset">
        <Icon className="size-5" />
      </span>
      <div className="min-w-0 flex-1">
        <p className="m-0 truncate text-[0.6875rem] leading-tight font-bold tracking-[0.06em] text-mint uppercase @lg:tracking-[0.08em]">{look.label}</p>
        <h3 className="m-0 line-clamp-2 font-display text-base leading-[1.15] font-bold text-white @lg:line-clamp-1 @lg:text-xl @lg:leading-tight" data-no-translate id={titleId}>{module.title}</h3>
      </div>
      <div className="flex shrink-0 items-center">
        <SoundButton />
        {showSkip && <button className="m-0 inline-flex min-h-10 shrink-0 cursor-pointer items-center rounded-full border-0 bg-transparent px-2.5 font-display text-[0.9375rem] font-medium text-white/75 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal @lg:px-3.5"
          onClick={onSkip} type="button">Pular</button>}
      </div>
    </header>
    {children}
  </section>;
}
